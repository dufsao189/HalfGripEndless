using System;
using HalfGripTools;
using HarmonyLib;
using UnityEngine;

namespace Endless
{
	[HarmonyPatch(typeof(RunState), nameof(RunState.StartRun))]
	internal static class StartRunPatch
	{
		private static void Postfix()
		{
			if (!Net.InRoom && RunState.Active)
			{
				EndlessRun.Begin();
			}
		}
	}

	[HarmonyPatch(typeof(RunState), nameof(RunState.ClearSave))]
	internal static class ClearSavePatch
	{
		private static void Postfix()
		{
			if (!Net.InRoom)
			{
				EndlessRun.Forget();
			}
		}
	}

	// RunState.Advance(node) ends the run as won when the node has nothing after it. Take over just that case.
	[HarmonyPatch(typeof(RunState), "Advance")]
	internal static class AdvancePatch
	{
		private static bool Prefix(RunNode node)
		{
			if (node == null || node.next.Count != 0 || !EndlessRun.On)
			{
				return true;
			}
			try
			{
				EndlessRun.NextLoop(node);
				return false;
			}
			catch (Exception e)
			{
				Mod.Log.LogError("Could not deal the next loop, the run ends as won instead: " + e);
				return true;
			}
		}
	}

	[HarmonyPatch(typeof(RunState), "RestoreEnemies")]
	internal static class RestoreEnemiesPatch
	{
		private static void Postfix()
		{
			if (EndlessRun.On)
			{
				EndlessRun.RestoreLevels();
			}
		}
	}

	// Enemy health is set from its stats (or the boss's override) in Start.
	[HarmonyPatch(typeof(EnemyController), "Start")]
	internal static class EnemyHealthPatch
	{
		private static readonly AccessTools.FieldRef<EnemyController, float> health =
			AccessTools.FieldRefAccess<EnemyController, float>("health");

		private static void Postfix(EnemyController __instance)
		{
			float scale = EndlessRun.EnemyHealthScale;
			if (scale != 1f)
			{
				health(__instance) *= scale;
			}
		}
	}

	// Marks the length of an enemy bullet's hit, so the damage below can tell it apart from item self-damage,
	// which reaches the player through the same TakeCrashDamage call with DamageKind.Other.
	[HarmonyPatch(typeof(EnemyGun), "HandleHit")]
	internal static class EnemyGunHitPatch
	{
		internal static bool active;

		private static void Prefix() => active = true;

		private static void Finalizer() => active = false;
	}

	[HarmonyPatch(typeof(CarLink), nameof(CarLink.TakeCrashDamage))]
	internal static class DamageTakenPatch
	{
		private static void Prefix(ref float damage, DamageKind kind)
		{
			if (kind != DamageKind.Crash && !EnemyGunHitPatch.active)
			{
				return;
			}
			float scale = EndlessRun.DamageScale;
			if (scale != 1f)
			{
				damage *= scale;
			}
		}
	}
}
