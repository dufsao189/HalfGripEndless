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

		private static float HealthPerLoop => Hardcore ? Mod.HardcoreEnemyHealthPerLoop.Value : Mod.EnemyHealthPerLoop.Value;

		private static float DamagePerLoop => Hardcore ? Mod.HardcoreDamageTakenPerLoop.Value : Mod.DamageTakenPerLoop.Value;

		public static float EnemyHealthScale => On ? 1f + Mathf.Max(0f, HealthPerLoop) * (Loop - 1) : 1f;

		public static float DamageScale => On ? 1f + Mathf.Max(0f, DamagePerLoop) * (Loop - 1) : 1f;

		public static void Begin()
		{
			SaveData.SetInt(KEY_ON, Mod.Enabled.Value ? 1 : 0);
			SaveData.SetInt(KEY_LOOP, 1);
			SaveData.SetInt(KEY_CARRIED, 0);
			if (Mod.Enabled.Value)
			{
				// The loadout's money is already in the wallet; the ledger began from it, so begin it again.
				float money = Mathf.Max(ShopManager.totalMoney, Mod.StartingMoney.Value);
				if (money != ShopManager.totalMoney)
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
			int start = map.columns[0][0];
			// Skip the new map's warm-up race (no objective): the run goes straight on to column 1,
			// as if the first race had just been cleared. That counts as one more column cleared,
			// so the drivers level for it now, exactly as RestoreEnemies will count it after a reload.
			map.nodes[start].state = NodeState.Cleared;
			UpgradeForColumn(config);

			int loop = Loop + 1;
			UpgradeForLoop();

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
				$"enemy health x{EnemyHealthScale:0.00}, damage taken x{DamageScale:0.00}.");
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
			for (int i = 1; i < Loop; i++)
			{
				UpgradeForLoop();
			}
			if (carried > 0 || Loop > 1)
			{
				Mod.Log.LogInfo($"Restored endless run: loop {Loop}, {carried} earlier node(s) re-applied to the drivers.");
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
