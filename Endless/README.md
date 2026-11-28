# Endless

Beat the finale and the run keeps going. A fresh map is dealt and you carry on with the same car, items, money and lives. The run ends only when your last life is lost.

## Starting an endless run

On the New Run screen there's a **CLASSIC / ENDLESS** switch under the game's NORMAL / HARDCORE one. The game remembers your choice. Endless runs start with **$40**, or with the loadout's own money if that's higher.

HARDCORE works with Endless too. On top of the game's own hardcore rules, each loop's bonuses for enemies are bigger (see the Hardcore settings below).

## Each new loop

- The new map starts at column 1. Its free warm-up race is skipped.
- Enemy drivers keep the levels they have earned, plus 2–5 extra stat points each. They top out at 44 points ("FULLY KITTED").
- Past loop 1, enemies get +15% health per loop and you take +15% damage per loop. This covers crashes, explosions and enemy guns, not damage your own items do to you.
- The run map shows a copy of the objective box at the same height as the real one, just left of the START panel. It takes turns showing the loop and the race you're on, then the current modifiers and your best loop. Every race from loop 2 on calls out the loop number.

## Settings

`BepInEx/config/halfgrip.endless.cfg`:

| Key | Default | |
|---|---|---|
| General.Enabled | false | New runs are endless. The New Run switch sets this. A run in progress keeps the mode it started with, and a run saved before the mod was installed stays classic. |
| General.StartingMoney | 40 | Money an endless run starts with (a richer loadout keeps its own) |
| Difficulty.LoopUpgradeMin / Max | 2 / 5 | Extra enemy stat points per new loop |
| Difficulty.EnemyHealthPerLoop | 0.15 | +15% enemy health per loop after the first |
| Difficulty.DamageTakenPerLoop | 0.15 | +15% damage taken per loop after the first |
| Hardcore.LoopUpgradeMin / Max | 3 / 7 | Extra enemy stat points per new loop, hardcore |
| Hardcore.EnemyHealthPerLoop | 0.2 | +20% enemy health per loop, hardcore |
| Hardcore.DamageTakenPerLoop | 0.2 | +20% damage taken per loop, hardcore |
| Rewards.LivesPerLoop | 0 | Lives for clearing a finale |
| Rewards.MoneyPerLoop | 0 | Money for clearing a finale |
| Display.SwitchGap | 12 | Space between the two New Run switches |
| Display.ExtraWidth | 25 | Loop box width added on its left, in art pixels |
| Display.OffsetX / OffsetY | 0 / 0 | Nudge the loop box from its mirrored spot |

## Notes

- **It writes to the save.** It adds `endless.on`, `endless.loop`, `endless.carried` and `endless.best` next to the game's own run. `endless.best` (your highest loop) is kept across runs. The others are removed when the run is cleared.
- An endless run never counts as a won run, so wins, win unlocks and achievements are not awarded.
- It does nothing in a Multiplayer room.
- If you turn the mod off mid-run, the run becomes normal again: the next finale wins it.

## Testing quickly

Open the dev console, type `stage 7`, then `winnode`. You should land on loop 2's map. `stage` starts a **new** run, so it replaces any run you have saved.
