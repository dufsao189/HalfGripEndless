using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Endless
{
	// A CLASSIC / ENDLESS switch on the New Run screen, right under the game's NORMAL / HARDCORE one.
	// It is a copy of that switch (track, knob, labels, font and colours), with the track's right half
	// recoloured and the skull swapped for an infinity sign. The choice is the mod's "Enabled" setting,
	// so it is remembered and read by RunState.StartRun as before.
	[HarmonyPatch(typeof(LoadoutCarousel), MethodType.Constructor, typeof(ProgressionMenu))]
	internal static class CarouselPatch
	{
		private static void Postfix(LoadoutCarousel __instance, ProgressionMenu owner)
		{
			try
			{
				EndlessSwitch.Build(__instance, owner);
			}
			catch (System.Exception e)
			{
				Mod.Log.LogWarning("No Endless switch on the New Run screen: " + e);
			}
		}
	}

	internal class EndlessSwitch : MonoBehaviour
	{
		private const float KNOB_X = 58f; // the game's own knob rest positions are +/-58

		private LoadoutCarousel carousel;
		private ProgressionMenu owner;
		private RectTransform rect;
		private RectTransform knob;
		private TMP_Text left;
		private TMP_Text right;

		public static void Build(LoadoutCarousel carousel, ProgressionMenu owner)
		{
			Traverse t = Traverse.Create(carousel);
			RectTransform difficulty = t.Field("difficulty").GetValue<RectTransform>();
			if (difficulty == null || difficulty.parent == null)
			{
				Mod.Log.LogWarning("No Endless switch: the New Run screen has no difficulty switch to copy.");
				return;
			}
			Transform knobT = t.Field("knob").GetValue<RectTransform>();
			Transform lockT = t.Field("hardcoreLock").GetValue<Image>()?.transform;
			Transform normalT = t.Field("normalLabel").GetValue<TMP_Text>()?.transform;
			Transform hardT = t.Field("hardcoreLabel").GetValue<TMP_Text>()?.transform;

			// Under an inactive holder, so no copied game script wakes up before it is stripped.
			GameObject holder = new GameObject("Endless.Holder");
			holder.SetActive(false);
			GameObject copy = Instantiate(difficulty.gameObject, holder.transform, false);
			copy.name = "Endless.Switch";
			foreach (MonoBehaviour b in copy.GetComponentsInChildren<MonoBehaviour>(true))
			{
				if (!(b is Graphic)) DestroyImmediate(b);
			}

			EndlessSwitch s = copy.AddComponent<EndlessSwitch>();
			s.carousel = carousel;
			s.owner = owner;
			s.rect = (RectTransform)copy.transform;
			s.knob = Find(copy.transform, difficulty, knobT) as RectTransform;
			s.left = Find(copy.transform, difficulty, normalT)?.GetComponent<TMP_Text>();
			s.right = Find(copy.transform, difficulty, hardT)?.GetComponent<TMP_Text>();
			Transform lockCopy = Find(copy.transform, difficulty, lockT);
			if (lockCopy != null) lockCopy.gameObject.SetActive(false);
			if (s.left != null) s.left.text = "CLASSIC";
			if (s.right != null) s.right.text = "ENDLESS";

			foreach (Image img in copy.GetComponentsInChildren<Image>(true))
			{
				img.raycastTarget = img.transform == copy.transform; // only the track takes the click
				if (img.sprite == null) continue;
				if (img.sprite.name == "DifficultyTrack") img.sprite = Art.Track(img.sprite);
				else if (img.sprite.name == "HardcoreIcon") img.sprite = Art.Infinity(img.sprite);
			}

			// One row below the game's switch: its own height plus its labels underneath.
			RectTransform r = s.rect;
			r.SetParent(difficulty.parent, false);
			r.SetSiblingIndex(difficulty.GetSiblingIndex() + 1);
			r.anchoredPosition = difficulty.anchoredPosition - new Vector2(0f, RowHeight(difficulty) + Mod.SwitchGap.Value);
			copy.SetActive(true);
			Destroy(holder);
			s.Paint();
			Mod.Log.LogInfo($"Endless switch added under '{difficulty.name}' in '{difficulty.parent.name}' at {r.anchoredPosition}.");
		}

		// The switch's height plus whatever hangs below it (its labels).
		private static float RowHeight(RectTransform difficulty)
		{
			float bottom = difficulty.rect.yMin;
			foreach (RectTransform c in difficulty.GetComponentsInChildren<RectTransform>(true))
			{
				if (c == difficulty) continue;
				Vector3[] w = new Vector3[4];
				c.GetWorldCorners(w);
				bottom = Mathf.Min(bottom, difficulty.InverseTransformPoint(w[0]).y);
			}
			return difficulty.rect.yMax - bottom;
		}

		// The copy of `original` (a child of `root`) inside `copyRoot`.
		private static Transform Find(Transform copyRoot, Transform root, Transform original)
		{
			if (original == null) return null;
			List<string> path = new List<string>();
			for (Transform t = original; t != null && t != root; t = t.parent) path.Insert(0, t.name);
			return path.Count == 0 ? copyRoot : copyRoot.Find(string.Join("/", path));
		}

		private bool Open => Traverse.Create(carousel).Field("open").GetValue<bool>();

		private void Update()
		{
			if (!Open || !GameInput.GetMouseButtonDown(0)) return;
			if (!RectTransformUtility.RectangleContainsScreenPoint(rect, GameInput.mousePosition, null)) return;
			if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, GameInput.mousePosition, null, out Vector2 p)) return;
			bool endless = p.x > 0f;
			if (endless != Mod.Enabled.Value)
			{
				Mod.Enabled.Value = endless; // saved to the config, so the choice sticks
				owner.PlayClick();
				Paint();
			}
		}

		private void Paint()
		{
			ProgressionMenuSkin skin = owner.Skin;
			bool endless = Mod.Enabled.Value;
			if (knob != null) knob.anchoredPosition = new Vector2(endless ? KNOB_X : -KNOB_X, 0f);
			if (skin == null) return;
			if (left != null) left.color = endless ? skin.dimTextColor : skin.textColor;
			if (right != null) right.color = endless ? skin.goldColor : skin.textColor;
		}

		// Pictures made from the game's own, so they keep its pixel size and style.
		private static class Art
		{
			private static Sprite track;
			private static Sprite infinity;

			// The NORMAL / HARDCORE track with its red (right) half turned blue.
			public static Sprite Track(Sprite like)
			{
				if (track != null) return track;
				Texture2D src = Readable(like);
				if (src == null) return like;
				Color32[] px = src.GetPixels32();
				for (int i = 0; i < px.Length; i++)
				{
					Color32 c = px[i];
					if (c.a > 0 && c.r > c.g + 20 && c.r > c.b + 10) // the red half
					{
						px[i] = new Color32((byte)(c.b * 0.65f), (byte)(c.g * 0.95f), (byte)Mathf.Min(255, c.r * 1.15f), c.a);
					}
				}
				src.SetPixels32(px);
				src.Apply();
				track = Make(src, like);
				return track;
			}

			// A 12x12 infinity sign in the skull icon's grey.
			public static Sprite Infinity(Sprite like)
			{
				if (infinity != null) return infinity;
				string[] rows =
				{
					"............",
					"............",
					"............",
					".###....###.",
					"##.##..##.##",
					"#...####...#",
					"#...####...#",
					"##.##..##.##",
					".###....###.",
					"............",
					"............",
					"............",
				};
				Texture2D tex = new Texture2D(12, 12, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
				Color32 ink = new Color32(73, 73, 73, 255);
				Color32 clear = new Color32(73, 73, 73, 0);
				for (int y = 0; y < 12; y++)
					for (int x = 0; x < 12; x++)
						tex.SetPixel(x, 11 - y, rows[y][x] == '#' ? ink : clear);
				tex.Apply();
				infinity = Make(tex, like);
				return infinity;
			}

			private static Sprite Make(Texture2D tex, Sprite like)
			{
				tex.filterMode = FilterMode.Point;
				tex.wrapMode = TextureWrapMode.Clamp;
				Vector2 pivot = new Vector2(like.pivot.x / like.rect.width, like.pivot.y / like.rect.height);
				Sprite s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, like.pixelsPerUnit, 0, SpriteMeshType.FullRect, like.border);
				s.name = "Endless." + like.name;
				return s;
			}

			// The sprite's pixels, copied through the GPU so it works even if its texture is not readable.
			private static Texture2D Readable(Sprite s)
			{
				try
				{
					Texture2D tex = s.texture;
					Rect tr = s.textureRect;
					RenderTexture rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);
					RenderTexture before = RenderTexture.active;
					Graphics.Blit(tex, rt);
					RenderTexture.active = rt;
					Texture2D read = new Texture2D(Mathf.RoundToInt(tr.width), Mathf.RoundToInt(tr.height), TextureFormat.RGBA32, false);
					read.ReadPixels(new Rect(tr.x, tr.y, read.width, read.height), 0, 0);
					read.Apply();
					RenderTexture.active = before;
					RenderTexture.ReleaseTemporary(rt);
					return read;
				}
				catch (System.Exception e)
				{
					Mod.Log.LogWarning("Could not recolour the switch track: " + e.Message);
					return null;
				}
			}
		}
	}
}
