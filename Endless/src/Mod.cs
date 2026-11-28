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
		internal static ConfigEntry<float> EnemyHealthPerLoop;
		internal static ConfigEntry<float> DamageTakenPerLoop;
		internal static ConfigEntry<int> LivesPerLoop;
		internal static ConfigEntry<int> MoneyPerLoop;
		internal static ConfigEntry<int> StartingMoney;
		internal static ConfigEntry<int> HardcoreLoopUpgradeMin;
		internal static ConfigEntry<int> HardcoreLoopUpgradeMax;
		internal static ConfigEntry<float> HardcoreEnemyHealthPerLoop;
		internal static ConfigEntry<float> HardcoreDamageTakenPerLoop;
		internal static ConfigEntry<float> SwitchGap;
		internal static ConfigEntry<float> ExtraWidth;
		internal static ConfigEntry<float> OffsetX;
		internal static ConfigEntry<float> OffsetY;

		public override void Load(ModContext ctx)
		{
			Log = ctx.Log;

			Enabled = ctx.Config.Bind("General", "Enabled", false,
				"New runs are endless. The CLASSIC / ENDLESS switch on the New Run screen sets this. A run already going keeps the mode it started with.");
			StartingMoney = ctx.Config.Bind("General", "StartingMoney", 40,
				"Money an endless run starts with. A loadout that gives more keeps its own amount.");

			LoopUpgradeMin = ctx.Config.Bind("Difficulty", "LoopUpgradeMin", 2,
				"Fewest extra stat points every enemy driver gets when a new loop starts (on top of the game's own levelling).");
			LoopUpgradeMax = ctx.Config.Bind("Difficulty", "LoopUpgradeMax", 5,
				"Most extra stat points every enemy driver gets when a new loop starts. Drivers top out at 44 points.");
			EnemyHealthPerLoop = ctx.Config.Bind("Difficulty", "EnemyHealthPerLoop", 0.15f,
				"Enemy health added per loop after the first. 0.15 = +15% on loop 2, +30% on loop 3, ...");
			DamageTakenPerLoop = ctx.Config.Bind("Difficulty", "DamageTakenPerLoop", 0.15f,
				"Extra damage you take from crashes, explosions and enemy guns per loop after the first. Item self-damage is not scaled.");

			HardcoreLoopUpgradeMin = ctx.Config.Bind("Hardcore", "LoopUpgradeMin", 3,
				"As Difficulty.LoopUpgradeMin, for an endless run with HARDCORE on.");
			HardcoreLoopUpgradeMax = ctx.Config.Bind("Hardcore", "LoopUpgradeMax", 7,
				"As Difficulty.LoopUpgradeMax, for an endless run with HARDCORE on.");
			HardcoreEnemyHealthPerLoop = ctx.Config.Bind("Hardcore", "EnemyHealthPerLoop", 0.2f,
				"As Difficulty.EnemyHealthPerLoop, for an endless run with HARDCORE on.");
			HardcoreDamageTakenPerLoop = ctx.Config.Bind("Hardcore", "DamageTakenPerLoop", 0.2f,
				"As Difficulty.DamageTakenPerLoop, for an endless run with HARDCORE on.");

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
