using System;
using System.Reflection;
using HalfGripTools;
using HarmonyLib;
using UnityEngine;

namespace Endless
{
	// The endless state of the current run. It is kept in the game's save next to the run itself,
	// under keys of its own ("endless.*"), because the run save has no spare field and a mod must not
	// invent values in it (RunState.Valid throws away a run it does not understand).
	internal static class EndlessRun
	{
		private const string KEY_ON = "endless.on";         // 1 if the run in the save is endless
		private const string KEY_LOOP = "endless.loop";     // 1 on the first map, 2 after the first finale, ...
		private const string KEY_CARRIED = "endless.carried"; // nodes cleared on maps that were replaced
		private const string KEY_BEST = "endless.best";     // highest loop reached, kept across runs

		private static readonly Action<RunMap> setMap = Setter<RunMap>("Map");
		private static readonly Action<int> setCurrent = Setter<int>("CurrentIndex");
		private static readonly Action<int> setSelected = Setter<int>("SelectedIndex");
		private static readonly Action<int> setLives = Setter<int>("Lives");
		private static readonly MethodInfo grant = AccessTools.Method(typeof(RunState), "Grant");
		private static readonly MethodInfo selectOnlyChoice = AccessTools.Method(typeof(RunState), "SelectOnlyChoice");

		/// <summary>The run being played is endless. Never inside a Multiplayer room, which runs its own races.</summary>
		public static bool On
		{
			get
			{
				if (!RunState.Active || Net.InRoom)
				{
					return false;
				}
				// Only a run started as endless is endless. A run saved before the mod was installed
				// (or by an older version that had no marker) stays a classic run.
				return SaveData.GetInt(KEY_ON) != 0;
			}
		}

		public static int Loop => Mathf.Max(1, SaveData.GetInt(KEY_LOOP, 1));

		public static int Best => Mathf.Max(Loop, SaveData.GetInt(KEY_BEST, 1));

		private static int Carried => Mathf.Max(0, SaveData.GetInt(KEY_CARRIED));

		/// <summary>The game's HARDCORE is on for this run (set from the New Run screen when the run starts).</summary>
		public static bool Hardcore => RunDifficulty.Hardcore;

		/// <summary>
		/// How much tougher this loop is than loop 1, as a fraction (0.25 = +25%). Loop 1 is the game's own map, never changed.
		/// The first EarlyLoops loops after it each add EarlyStep, every loop after that adds LateStep:
		/// with the defaults 0, +5%, +10%, +15%, then +25%, +35%, ... (Hardcore: steps of 7.5% and 15%).
		/// The same number raises enemy health and the damage the player takes.
		/// </summary>
		public static float Bonus(int loop)
		{
			int steps = Mathf.Max(0, loop - 1);
			int early = Mathf.Min(steps, Mathf.Max(0, Mod.EarlyLoops.Value));
			float earlyStep = Mathf.Max(0f, (Hardcore ? Mod.HardcoreEarlyStep : Mod.EarlyStep).Value);
			float lateStep = Mathf.Max(0f, (Hardcore ? Mod.HardcoreLateStep : Mod.LateStep).Value);
			return early * earlyStep + (steps - early) * lateStep;
		}

		public static float EnemyHealthScale => On ? 1f + Bonus(Loop) : 1f;

		public static float DamageScale => On ? 1f + Bonus(Loop) : 1f;

		/// <summary>Enemy drivers get the loop's extra stat points after loop 5, 10, 15, ... (every UpgradeEveryLoops).</summary>
		public static bool PointsAfter(int finishedLoop)
		{
			int every = Mathf.Max(1, Mod.UpgradeEveryLoops.Value);
			return finishedLoop > 0 && finishedLoop % every == 0;
		}

		/// <summary>How many times the drivers have had loop points by the time `loop` is being played.</summary>
		private static int PointsGiven(int loop) => Mathf.Max(0, loop - 1) / Mathf.Max(1, Mod.UpgradeEveryLoops.Value);

		public static void Begin()
		{
			SaveData.SetInt(KEY_ON, Mod.Enabled.Value ? 1 : 0);
			SaveData.SetInt(KEY_LOOP, 1);
			SaveData.SetInt(KEY_CARRIED, 0);
			if (Mod.Enabled.Value)
			{
				// The loadout's money is already in the wallet; the ledger began from it, so begin it again.
				// A flat bonus on top of the path's own money, so the paths keep their differences. Hardcore: none by default.
				int bonus = Mathf.Max(0, (Hardcore ? Mod.HardcoreStartingBonus : Mod.StartingBonus).Value);
				float money = ShopManager.totalMoney + bonus;
				if (bonus > 0)
				{
					ShopManager.totalMoney = money;
					MoneyLedger.Begin(money);
				}
				Mod.Log.LogInfo($"Endless run started{(Hardcore ? " (hardcore)" : "")} with ${money:0}.");
			}
		}

		public static void Forget()
		{
			SaveData.DeleteKey(KEY_ON);
			SaveData.DeleteKey(KEY_LOOP);
			SaveData.DeleteKey(KEY_CARRIED);
		}

		/// <summary>
		/// Called instead of the game's Advance for the finale node. Does what Advance would have done up to
		/// "this was the last node", then deals the next map instead of ending the run.
		/// </summary>
		public static void NextLoop(RunNode finale)
		{
			RunConfig config = RunState.Config;
			RunMap old = RunState.Map;

			// What the game's Advance does for every cleared node.
			grant?.Invoke(null, new object[] { finale.bonus });
			UpgradeForColumn(config);

			int cleared = old.nodes.FindAll(n => n.state == NodeState.Cleared).Count;

			RunMap map = RunMap.Generate(config);
			// The new map starts like a fresh run: standing on its first race, which is selected and still to drive.
			// Clearing it levels the drivers through the game's own Advance, and RestoreEnemies counts it after a reload.
			// (Up to 1.5.3 this race was skipped; maps saved that way have it cleared and still restore correctly.)
			int start = map.columns[0][0];

			int loop = Loop + 1;
			bool points = PointsAfter(Loop);
			if (points)
			{
				UpgradeForLoop();
			}

			setMap(map);
			setCurrent(start);
			setSelected(-1);

			if (Mod.LivesPerLoop.Value > 0)
			{
				setLives(RunState.Lives + Mod.LivesPerLoop.Value);
			}
			if (Mod.MoneyPerLoop.Value > 0)
			{
				ShopManager.totalMoney += Mod.MoneyPerLoop.Value;
				MoneyLedger.Add("Endless loop", Mod.MoneyPerLoop.Value);
			}

			SaveData.SetInt(KEY_CARRIED, Carried + cleared);
			SaveData.SetInt(KEY_LOOP, loop);
			if (loop > SaveData.GetInt(KEY_BEST, 1))
			{
				SaveData.SetInt(KEY_BEST, loop);
			}

			selectOnlyChoice?.Invoke(null, null);
			Overlay.LoopStarted();
			// FinishRace saves the run (Notify) right after this returns.
			Mod.Log.LogInfo($"Finale cleared: loop {loop} begins. {cleared} node(s) cleared on the last map, lives {RunState.Lives}, " +
				$"enemy health x{EnemyHealthScale:0.000}, damage taken x{DamageScale:0.000}" +
				(points ? ", drivers got their loop points." : "."));
		}

		/// <summary>
		/// After a reload the game re-levels the drivers from the nodes cleared on the current map only.
		/// Put back what earlier maps and loop starts gave them.
		/// </summary>
		public static void RestoreLevels()
		{
			RunConfig config = RunState.Config;
			int carried = Carried;
			for (int i = 0; i < carried; i++)
			{
				UpgradeForColumn(config);
			}
			int given = PointsGiven(Loop);
			for (int i = 0; i < given; i++)
			{
				UpgradeForLoop();
			}
			if (carried > 0 || Loop > 1)
			{
				Mod.Log.LogInfo($"Restored endless run: loop {Loop}, {carried} earlier node(s) and {given} loop point grant(s) re-applied to the drivers.");
			}
		}

		private static void UpgradeForColumn(RunConfig config)
		{
			Upgrade(config.enemyUpgradePerColumn);
			if (RunDifficulty.Hardcore)
			{
				Upgrade(config.hardcoreEnemyUpgradeBonusPerColumn);
			}
		}

		private static void UpgradeForLoop()
		{
			int min = Mathf.Max(0, (Hardcore ? Mod.HardcoreLoopUpgradeMin : Mod.LoopUpgradeMin).Value);
			int max = (Hardcore ? Mod.HardcoreLoopUpgradeMax : Mod.LoopUpgradeMax).Value;
			Upgrade(new Vector2Int(min, Mathf.Max(min, max)));
		}

		// Same as RunState.UpgradeEnemies: an inclusive range.
		private static void Upgrade(Vector2Int points)
		{
			CarSkinController.UpgradeAllEnemies(points.x, points.y + 1);
		}

		private static Action<T> Setter<T>(string property)
		{
			MethodInfo method = AccessTools.PropertySetter(typeof(RunState), property);
			if (method == null)
			{
				return _ => Mod.Log.LogError("RunState." + property + " has no setter any more; endless mode cannot continue the run.");
			}
			return (Action<T>)Delegate.CreateDelegate(typeof(Action<T>), method);
		}
	}
}
