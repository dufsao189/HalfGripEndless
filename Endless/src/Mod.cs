using BepInEx.Configuration;
using BepInEx.Logging;
using HalfGripTools;

namespace Endless
{
	// Endless runs: clearing the last race of the map (the boss) no longer wins the run.
	// A new map is dealt, the drivers keep levelling, and every loop makes enemies tougher.
	// The run ends the normal way, when the last life is lost.
	public class Mod : HalfGripMod
	{
		internal static ManualLogSource Log;

		internal static ConfigEntry<bool> Enabled;
		internal static ConfigEntry<int> LoopUpgradeMin;
		internal static ConfigEntry<int> LoopUpgradeMax;
		internal static ConfigEntry<int> UpgradeEveryLoops;
		internal static ConfigEntry<int> EarlyLoops;
		internal static ConfigEntry<float> EarlyStep;
		internal static ConfigEntry<float> LateStep;
		internal static ConfigEntry<int> LivesPerLoop;
		internal static ConfigEntry<int> MoneyPerLoop;
		internal static ConfigEntry<int> StartingBonus;
		internal static ConfigEntry<int> HardcoreStartingBonus;
		internal static ConfigEntry<int> HardcoreLoopUpgradeMin;
		internal static ConfigEntry<int> HardcoreLoopUpgradeMax;
		internal static ConfigEntry<float> HardcoreEarlyStep;
		internal static ConfigEntry<float> HardcoreLateStep;
		internal static ConfigEntry<float> SwitchGap;
		internal static ConfigEntry<float> ExtraWidth;
		internal static ConfigEntry<float> OffsetX;
		internal static ConfigEntry<float> OffsetY;

		public override void Load(ModContext ctx)
		{
			Log = ctx.Log;

			Enabled = ctx.Config.Bind("General", "Enabled", false,
				"New runs are endless. The CLASSIC / ENDLESS switch on the New Run screen sets this. A run already going keeps the mode it started with.");
			StartingBonus = ctx.Config.Bind("General", "StartingBonus", 15,
				"Money added to the starting path's own money when an endless run starts: Rookie $25 -> $40, Nitro Head $10 -> $25, Gunslinger $0 -> $15. Hardcore runs use Hardcore.StartingBonus instead.");

			LoopUpgradeMin = ctx.Config.Bind("Difficulty", "LoopUpgradeMin", 2,
				"Fewest extra stat points every enemy driver gets every UpgradeEveryLoops loops (on top of the game's own levelling).");
			LoopUpgradeMax = ctx.Config.Bind("Difficulty", "LoopUpgradeMax", 5,
				"Most extra stat points every enemy driver gets every UpgradeEveryLoops loops. Drivers top out at 44 points.");
			UpgradeEveryLoops = ctx.Config.Bind("Difficulty", "UpgradeEveryLoops", 5,
				"Enemy drivers get the extra stat points above only at the end of every this many loops (after loop 5, 10, 15, ...).");
			EarlyLoops = ctx.Config.Bind("Difficulty", "EarlyLoops", 3,
				"How many loops after the first raise enemy health and damage taken by EarlyStep. Later loops raise them by LateStep.");
			EarlyStep = ctx.Config.Bind("Difficulty", "EarlyStep", 0.05f,
				"Added to enemy health and to the damage you take on each of the early loops. 0.05 = +5%: loop 2 +5%, loop 3 +10%, loop 4 +15%.");
			LateStep = ctx.Config.Bind("Difficulty", "LateStep", 0.10f,
				"Added on every loop after the early ones. 0.10 = +10%: loop 5 +25%, loop 6 +35%, ... Loop 1 is never changed.");

			HardcoreLoopUpgradeMin = ctx.Config.Bind("Hardcore", "LoopUpgradeMin", 3,
				"As Difficulty.LoopUpgradeMin, for an endless run with HARDCORE on.");
			HardcoreLoopUpgradeMax = ctx.Config.Bind("Hardcore", "LoopUpgradeMax", 7,
				"As Difficulty.LoopUpgradeMax, for an endless run with HARDCORE on.");
			HardcoreStartingBonus = ctx.Config.Bind("Hardcore", "StartingBonus", 0,
				"As General.StartingBonus, for an endless run with HARDCORE on. 0 = the path's own money, as in a normal hardcore run.");
			HardcoreEarlyStep = ctx.Config.Bind("Hardcore", "EarlyStep", 0.075f,
				"As Difficulty.EarlyStep, for an endless run with HARDCORE on. 0.075 = +7.5% per early loop.");
			HardcoreLateStep = ctx.Config.Bind("Hardcore", "LateStep", 0.15f,
				"As Difficulty.LateStep, for an endless run with HARDCORE on. 0.15 = +15% per later loop.");

			LivesPerLoop = ctx.Config.Bind("Rewards", "LivesPerLoop", 0,
				"Lives given for clearing a loop's finale.");
			MoneyPerLoop = ctx.Config.Bind("Rewards", "MoneyPerLoop", 0,
				"Money given for clearing a loop's finale.");

			SwitchGap = ctx.Config.Bind("Display", "SwitchGap", 12f,
				"Space between the game's NORMAL / HARDCORE switch and the CLASSIC / ENDLESS switch under it.");
			ExtraWidth = ctx.Config.Bind("Display", "ExtraWidth", 25f,
				"How much wider than the game's objective box the loop box is, added on its left side (in the art's pixels).");
			OffsetX = ctx.Config.Bind("Display", "OffsetX", 0f,
				"Moves the loop box right (or left, if negative) from its mirrored spot opposite the objective box.");
			OffsetY = ctx.Config.Bind("Display", "OffsetY", 0f,
				"Moves the loop box down (or up, if negative) from its mirrored spot opposite the objective box.");

			// Up to 1.5.2 new runs were endless by default, and BepInEx keeps that old "true" in existing .cfg files.
			// Put the switch back to CLASSIC once; runs already started as endless are marked in the save and stay endless.
			ConfigEntry<int> settingsVersion = ctx.Config.Bind("Internal", "SettingsVersion", 0,
				"Used by the mod to update old settings. Leave it alone.");
			if (settingsVersion.Value < 2)
			{
				if (Enabled.Value)
				{
					Enabled.Value = false;
					Log.LogInfo("New runs are classic by default now: the New Run switch was put back to CLASSIC once.");
				}
				settingsVersion.Value = 2;
			}

			ctx.PatchAll();
			ctx.OnSceneLoaded(_ => Overlay.Ensure());
			Log.LogInfo("Endless " + (Enabled.Value ? "on" : "off") + " for new runs.");
		}

		public override void Unload()
		{
			Overlay.Remove();
		}
	}
}
