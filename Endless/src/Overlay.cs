using System.Text;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Endless
{
	// The loop box on the run map, and the "LOOP n" call-out at the start of each race from loop 2 on.
	//
	// The map's objective text ("Just drive") sits on StartButtonContainer, a strip across the top of MapTab whose
	// pictures (one per layer, each the size of the whole strip) draw the Start button's backing in the middle and
	// the objective box on the right. To copy just the objective box, the mod reads the pictures' transparency
	// around the objective text to find the box's edges, then shows the strip's art through a mask cut to that box,
	// at the same height as the real box, just left of the strip's START panel so the button stays clear.
	// If it ever overlaps the map's nodes, the map is pushed down just enough to clear it.
	internal class Overlay : MonoBehaviour
	{
		private const string BOX_NAME = "Endless.LoopBox";
		private const float TITLE_SECONDS = 5f;
		private const float INFO_SECONDS = 4f;
		private const float ROW_GAP = 3f;

		private static Overlay instance;
		private static bool loopJustStarted;

		private TrackManager track;
		private SelectedObjectiveText source;
		private float nextLookup;
		private bool calledOut;
		private bool failed;

		private RectTransform original;
		private GameObject box;
		private TMP_Text label;
		private string shown;
		private bool newLoopNote;
		private float cycleStart;

		private RunMapView mapView;
		private RectTransform mapRect;
		private Vector2 mapRest;
		private bool mapShifted;
		private float nextFit;
		private RunMap fittedFor;

		public static void Ensure()
		{
			if (instance == null)
			{
				GameObject go = new GameObject("Endless.Overlay");
				DontDestroyOnLoad(go);
				instance = go.AddComponent<Overlay>();
			}
			// Scenes load on top of the map without unloading it, so only start over if the box is really gone.
			if (instance.box == null)
			{
				instance.source = null;
				instance.original = null;
				instance.failed = false;
			}
			instance.track = null;
			instance.calledOut = false;
			instance.nextLookup = 0f;
		}

		public static void Remove()
		{
			if (instance != null)
			{
				if (instance.box != null) Destroy(instance.box);
				instance.PutMapBack();
				Destroy(instance.gameObject);
				instance = null;
			}
		}

		/// <summary>The next time the map is on screen, the box says this loop is new.</summary>
		public static void LoopStarted() => loopJustStarted = true;

		private void Update()
		{
			if (Time.unscaledTime >= nextLookup)
			{
				nextLookup = Time.unscaledTime + 1f;
				if (track == null) track = FindAnyObjectByType<TrackManager>();
				if (source == null && !failed) source = FindAnyObjectByType<SelectedObjectiveText>(FindObjectsInactive.Include);
			}

			if (!calledOut && track != null && track.raceStarted && track.TimeSinceRaceStart > 6f
				&& EndlessRun.On && EndlessRun.Loop > 1)
			{
				calledOut = true;
				TextController.EnqueueRandomText(2f, "LOOP " + EndlessRun.Loop);
			}

			UpdateBox();
		}

		private void UpdateBox()
		{
			if (source == null || source.text == null)
			{
				return;
			}
			if (box == null && !Build())
			{
				return;
			}

			// Shown whenever the game shows its own strip (closing the map tab hides both).
			bool wanted = EndlessRun.On && !RunState.Over && original != null && original.gameObject.activeSelf;
			if (box.activeSelf != wanted)
			{
				box.SetActive(wanted);
				cycleStart = Time.unscaledTime;
				if (!wanted) newLoopNote = false;
			}
			if (!wanted)
			{
				PutMapBack();
				return;
			}
			if (Time.unscaledTime >= nextFit)
			{
				nextFit = Time.unscaledTime + 0.5f;
				// Once per map: the nodes bob a little, so measuring all the time would make the map jitter.
				if (fittedFor != RunState.Map && MakeRoomOnMap()) fittedFor = RunState.Map;
			}
			if (loopJustStarted)
			{
				loopJustStarted = false;
				newLoopNote = true;
				cycleStart = Time.unscaledTime;
			}

			// One line fits: the loop line and the details take turns.
			float t = (Time.unscaledTime - cycleStart) % (TITLE_SECONDS + INFO_SECONDS);
			string text = t < TITLE_SECONDS ? Title() : "<color=#B0B0B0>" + Info() + "</color>";
			if (text != shown)
			{
				shown = text;
				label.text = text;
			}
		}

		private static string Title()
		{
			string s = "LOOP " + EndlessRun.Loop;
			if (RunState.Map != null && RunState.Map.columns.Count > 0)
			{
				RunNode at = RunState.Selected ?? RunState.Current;
				s += "  ·  Race " + (at.column + 1) + "/" + RunState.Map.columns.Count;
			}
			return s;
		}

		private string Info()
		{
			int loop = EndlessRun.Loop;
			string s;
			if (newLoopNote) s = "New map, tougher enemies";
			else if (loop > 1) s = $"Enemy HP +{(EndlessRun.EnemyHealthScale - 1f) * 100f:0.#}%  ·  Dmg taken +{(EndlessRun.DamageScale - 1f) * 100f:0.#}%";
			else s = "Beat the finale for loop 2";
			if (EndlessRun.Best > loop) s += "  ·  Best " + EndlessRun.Best;
			if (EndlessRun.Hardcore) s = "Hardcore  ·  " + s;
			return s;
		}

		// --- building the box -----------------------------------------------------------------

		private bool Build()
		{
			try
			{
				RectTransform text = source.text.rectTransform;
				original = StripOf(text);
				RectTransform parent = original != null ? original.parent as RectTransform : null;
				if (parent == null)
				{
					Fail("the objective text has no strip with a background around it");
					return false;
				}

				// Copies left behind by an earlier version, or by a scene that loaded on top.
				for (int i = parent.childCount - 1; i >= 0; i--)
				{
					Transform c = parent.GetChild(i);
					if (c.name.StartsWith("Endless.")) Destroy(c.gameObject);
				}

				// Where the objective box is inside the strip, in the strip's own units around its pivot.
				Rect inStrip = FindBox(original, text, out bool measured);

				// Same height as the real box; its right edge a small gap left of the strip (and so of the START panel).
				Vector2 scale = original.localScale;
				Vector2 at = original.localPosition;
				Rect inParent = new Rect(at + Vector2.Scale(inStrip.position, scale), Vector2.Scale(inStrip.size, scale));
				Rect area = parent.rect;
				Vector3[] c4 = new Vector3[4];
				original.GetWorldCorners(c4);
				float stripLeft = parent.InverseTransformPoint(c4[0]).x;
				float extra = Mathf.Max(0f, Mod.ExtraWidth.Value);
				float fromLeft = stripLeft - area.xMin - ROW_GAP - inParent.width - extra;
				float fromTop = area.yMax - inParent.yMax;
				WarnIfClipped(parent, fromLeft);

				// The box, pinned to the top-left, `extra` wider than the real one.
				box = new GameObject(BOX_NAME, typeof(RectTransform));
				RectTransform r = (RectTransform)box.transform;
				r.SetParent(parent, false);
				r.SetSiblingIndex(original.GetSiblingIndex() + 1);
				r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
				r.sizeDelta = inParent.size + new Vector2(extra, 0f);
				r.anchoredPosition = new Vector2(fromLeft + Mod.OffsetX.Value, -fromTop - Mod.OffsetY.Value);

				// Its art in three masked pieces: the box's left half, a 1-unit slice of its plain middle stretched
				// over the extra width, and its right half. The corners and border are never stretched.
				float w = inParent.width;
				float half = Mathf.Round(w * 0.5f);
				Piece(r, original, text, inStrip, scale, 0f, half, 0f, half);
				Piece(r, original, text, inStrip, scale, half, w, half + extra, w - half);
				if (extra > 0f)
				{
					// Drawn last and half a unit wider on each side, so no seam shows at the joins.
					Piece(r, original, text, inStrip, scale, half - 1f, half, half - 0.5f, extra + 1f);
				}

				// The text, centred in the box with the real text's font, size and colour.
				GameObject textGo = Instantiate(text.gameObject, r, false);
				textGo.name = "Text";
				foreach (MonoBehaviour b in textGo.GetComponents<MonoBehaviour>())
				{
					if (!(b is Graphic)) DestroyImmediate(b);
				}
				label = textGo.GetComponent<TMP_Text>();
				RectTransform lr = label.rectTransform;
				lr.anchorMin = Vector2.zero;
				lr.anchorMax = Vector2.one;
				lr.pivot = new Vector2(0.5f, 0.5f);
				lr.localScale = Vector3.one;
				lr.offsetMin = new Vector2(3f, 0f);
				lr.offsetMax = new Vector2(-3f, 0f);
				label.alignment = TextAlignmentOptions.Center;
				label.textWrappingMode = TextWrappingModes.NoWrap;
				label.overflowMode = TextOverflowModes.Overflow;
				label.enableAutoSizing = true;
				label.fontSizeMax = label.fontSize;
				label.fontSizeMin = label.fontSize * 0.5f;
				label.raycastTarget = false;
				shown = null;

				box.SetActive(false);
				nextFit = 0f;
				Mod.Log.LogInfo($"Loop box: objective box {(measured ? "measured" : "guessed")} at {inStrip} in '{original.name}', " +
					$"placed {fromLeft:0},{fromTop:0} from the top-left of '{parent.name}'.");
				return true;
			}
			catch (System.Exception e)
			{
				Fail(e.ToString());
				return false;
			}
		}

		// Shows the box's art from srcX to srcEnd (box units from its left edge) at dstX, dstWidth wide,
		// through a mask; stretched sideways if the widths differ.
		private static void Piece(RectTransform box, RectTransform strip, RectTransform text, Rect inStrip, Vector2 scale,
			float srcX, float srcEnd, float dstX, float dstWidth)
		{
			float srcWidth = srcEnd - srcX;
			if (srcWidth <= 0f || dstWidth <= 0f) return;
			float stretch = dstWidth / srcWidth;

			GameObject mask = new GameObject("Piece", typeof(RectTransform), typeof(RectMask2D));
			RectTransform m = (RectTransform)mask.transform;
			m.SetParent(box, false);
			m.anchorMin = m.anchorMax = m.pivot = new Vector2(0f, 1f);
			m.sizeDelta = new Vector2(dstWidth, box.sizeDelta.y);
			m.anchoredPosition = new Vector2(dstX, 0f);

			// The strip's art, placed so the box's srcX lands on the mask's left edge.
			GameObject art = Art(strip, text);
			RectTransform ar = (RectTransform)art.transform;
			ar.SetParent(m, false);
			ar.anchorMin = ar.anchorMax = new Vector2(0f, 1f);
			ar.pivot = strip.pivot;
			ar.sizeDelta = strip.rect.size;
			ar.localScale = new Vector3(scale.x * stretch, scale.y, 1f);
			ar.anchoredPosition = new Vector2(-(inStrip.xMin * scale.x + srcX) * stretch, -inStrip.yMax * scale.y);
			art.SetActive(true);
		}

		// A box that starts left of MapTab is cut off if MapTab or anything above it masks its children.
		private static void WarnIfClipped(RectTransform parent, float fromLeft)
		{
			if (fromLeft >= 0f) return;
			for (Transform t = parent; t != null; t = t.parent)
			{
				if (t.GetComponent<RectMask2D>() != null || t.GetComponent<Mask>() != null)
				{
					Mod.Log.LogWarning($"The loop box starts {-fromLeft:0} left of '{parent.name}', and '{t.name}' masks its children: it may be cut off.");
					return;
				}
			}
		}

		// --- making room on the map ---------------------------------------------------------------

		// Moves the map down until its highest node clears the loop box, measured in the box's parent (MapTab).
		private bool MakeRoomOnMap()
		{
			if (mapView == null)
			{
				mapView = FindAnyObjectByType<RunMapView>();
				if (mapView == null) return false;
				mapRect = (RectTransform)mapView.transform;
				mapRest = mapRect.anchoredPosition;
				mapShifted = false;
			}
			RectTransform parent = box.transform.parent as RectTransform;
			RectTransform r = (RectTransform)box.transform;
			if (parent == null) return false;

			// The box's bottom edge, in MapTab units (y up).
			Vector3[] c = new Vector3[4];
			r.GetWorldCorners(c);
			float boxBottom = parent.InverseTransformPoint(c[0]).y;

			// The map's highest picture, as if the map were at rest.
			float shiftNow = mapShifted ? (mapRest.y - mapRect.anchoredPosition.y) * Ratio(parent) : 0f;
			float top = float.MinValue;
			Transform lives = Traverse.Create(mapView).Field("livesRoot").GetValue<RectTransform>();
			foreach (Image img in mapRect.GetComponentsInChildren<Image>(false))
			{
				if (!img.enabled || img.sprite == null) continue;
				if (lives != null && img.transform.IsChildOf(lives)) continue;
				img.rectTransform.GetWorldCorners(c);
				top = Mathf.Max(top, parent.InverseTransformPoint(c[1]).y + shiftNow);
			}
			if (top == float.MinValue) return false;

			float need = Mathf.Max(0f, top + ROW_GAP - boxBottom);
			float want = need / Ratio(parent);
			Vector2 target = mapRest - new Vector2(0f, want);
			if ((mapRect.anchoredPosition - target).sqrMagnitude > 0.01f)
			{
				mapRect.anchoredPosition = target;
				mapShifted = want > 0f;
				Mod.Log.LogInfo($"Map moved down {need:0.#} to clear the loop box.");
			}
			return true;
		}

		// MapTab units per unit of the map's own parent.
		private float Ratio(RectTransform tab)
		{
			Transform p = mapRect.parent;
			if (p == null) return 1f;
			return p.lossyScale.y / Mathf.Max(0.0001f, tab.lossyScale.y);
		}

		private void PutMapBack()
		{
			if (mapShifted && mapRect != null)
			{
				mapRect.anchoredPosition = mapRest;
			}
			mapShifted = false;
			fittedFor = null;
		}

		// A copy of the strip with only its pictures: no Start button, progress icons, text or game scripts.
		private static GameObject Art(RectTransform strip, RectTransform text)
		{
			// Copied under an inactive holder, so the game's scripts on it never wake up (OnEnable) before they go.
			GameObject holder = new GameObject("Endless.Holder");
			holder.SetActive(false);
			GameObject copy = Instantiate(strip.gameObject, holder.transform, false);
			copy.name = "Art";
			for (int i = copy.transform.childCount - 1; i >= 0; i--)
			{
				RectTransform child = (RectTransform)copy.transform.GetChild(i);
				if (!IsLayer(child, strip)) DestroyImmediate(child.gameObject);
			}
			foreach (MonoBehaviour b in copy.GetComponentsInChildren<MonoBehaviour>(true))
			{
				if (!(b is Graphic)) DestroyImmediate(b);
			}
			foreach (Graphic g in copy.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
			copy.SetActive(false);
			copy.transform.SetParent(null, false);
			Destroy(holder);
			return copy;
		}

		// A background layer: a plain picture as big as the strip.
		private static bool IsLayer(RectTransform child, RectTransform strip)
		{
			return child.GetComponent<Image>() != null && child.childCount == 0
				&& child.GetComponent<Selectable>() == null && child.GetComponent<Mask>() == null
				&& Mathf.Abs(child.rect.width - strip.rect.width) < 1f && Mathf.Abs(child.rect.height - strip.rect.height) < 1f;
		}

		// The nearest ancestor of the text with a background picture.
		private static RectTransform StripOf(RectTransform text)
		{
			for (Transform t = text.parent; t != null && t.GetComponent<Canvas>() == null; t = t.parent)
			{
				Image img = t.GetComponent<Image>();
				if (img != null && img.sprite != null) return (RectTransform)t;
			}
			return null;
		}

		// --- finding the objective box in the strip's pictures ----------------------------------

		private const float STEP = 0.5f;      // strip units per sample
		private const float SOLID = 0.1f;     // alpha that counts as part of the box

		// The box's rectangle in the strip's local space (around its pivot). Walks out from the text's centre
		// along the strip's art until it turns transparent. If the art cannot be read, the text's rect plus a margin.
		private static Rect FindBox(RectTransform strip, RectTransform text, out bool measured)
		{
			Vector2 centre = strip.InverseTransformPoint(text.TransformPoint(text.rect.center));
			Rect fallback = new Rect(centre - text.rect.size * 0.5f - new Vector2(6f, 4f), text.rect.size + new Vector2(12f, 8f));
			measured = false;

			Sampler art = new Sampler(strip);
			try
			{
				if (!art.Ready || !art.Solid(centre)) return fallback;
				Rect limits = strip.rect;
				float left = Walk(art, centre, Vector2.left, centre.x - limits.xMin);
				float right = Walk(art, centre, Vector2.right, limits.xMax - centre.x);
				float down = Walk(art, centre, Vector2.down, centre.y - limits.yMin);
				float up = Walk(art, centre, Vector2.up, limits.yMax - centre.y);
				Rect found = Rect.MinMaxRect(centre.x - left, centre.y - down, centre.x + right, centre.y + up);
				// Ran into the strip's ends: not a box of its own, so do not trust it.
				if (found.width < text.rect.width || found.width > limits.width * 0.9f) return fallback;
				measured = true;
				return found;
			}
			finally
			{
				art.Dispose();
			}
		}

		private static float Walk(Sampler art, Vector2 from, Vector2 dir, float max)
		{
			float d = 0f;
			while (d + STEP <= max && art.Solid(from + dir * (d + STEP))) d += STEP;
			return d;
		}

		// Reads the alpha of every picture on the strip (the strip and its full-size layers) at a point in the strip.
		private sealed class Sampler
		{
			private readonly RectTransform strip;
			private readonly System.Collections.Generic.List<(Image img, Color32[] px, int w, Rect tr, Texture tex)> layers =
				new System.Collections.Generic.List<(Image, Color32[], int, Rect, Texture)>();
			private readonly System.Collections.Generic.List<Texture2D> made = new System.Collections.Generic.List<Texture2D>();

			public bool Ready => layers.Count > 0;

			public Sampler(RectTransform strip)
			{
				this.strip = strip;
				Add(strip.GetComponent<Image>());
				foreach (Transform c in strip)
				{
					if (IsLayer((RectTransform)c, strip)) Add(c.GetComponent<Image>());
				}
			}

			private void Add(Image img)
			{
				if (img == null || img.sprite == null || !img.enabled) return;
				try
				{
					Sprite s = img.sprite;
					Rect tr = s.textureRect;
					Texture2D readable = Readable(s.texture, tr);
					layers.Add((img, readable.GetPixels32(), readable.width, tr, s.texture));
				}
				catch (System.Exception e)
				{
					Mod.Log.LogWarning("Could not read the picture '" + img.sprite.name + "': " + e.Message);
				}
			}

			// The sprite's part of its texture, copied through the GPU so it can be read even if the texture is not.
			private Texture2D Readable(Texture2D tex, Rect tr)
			{
				RenderTexture rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);
				RenderTexture before = RenderTexture.active;
				try
				{
					Graphics.Blit(tex, rt);
					RenderTexture.active = rt;
					Texture2D read = new Texture2D(Mathf.CeilToInt(tr.width), Mathf.CeilToInt(tr.height), TextureFormat.RGBA32, false);
					read.ReadPixels(new Rect(tr.x, tr.y, read.width, read.height), 0, 0);
					read.Apply();
					made.Add(read);
					return read;
				}
				finally
				{
					RenderTexture.active = before;
					RenderTexture.ReleaseTemporary(rt);
				}
			}

			public bool Solid(Vector2 p)
			{
				foreach (var l in layers)
				{
					Rect r = l.img.rectTransform.rect;
					// The layer's rect in strip space (layers are full-size children, so offset is their local position).
					Vector2 local = l.img.rectTransform == strip ? p : p - (Vector2)l.img.rectTransform.localPosition;
					float u = (local.x - r.xMin) / r.width;
					float v = (local.y - r.yMin) / r.height;
					if (u < 0f || u >= 1f || v < 0f || v >= 1f) continue;
					int x = Mathf.Clamp(Mathf.FloorToInt(u * l.tr.width), 0, l.w - 1);
					int y = Mathf.Clamp(Mathf.FloorToInt(v * l.tr.height), 0, l.px.Length / l.w - 1);
					if (l.px[y * l.w + x].a / 255f * l.img.color.a > SOLID) return true;
				}
				return false;
			}

			public void Dispose()
			{
				foreach (Texture2D t in made) Destroy(t);
			}
		}

		private void Fail(string why)
		{
			Mod.Log.LogWarning("No loop box on the map: " + why);
			if (box != null) Destroy(box);
			box = null;
			source = null;
			failed = true; // do not retry every second in this scene
		}
	}
}
