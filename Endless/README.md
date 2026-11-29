# Endless

Beat the finale and the run keeps going. A fresh map is dealt and you carry on with the same car, items, money and lives. The run ends only when your last life is lost.

## Starting an endless run

On the New Run screen there's a **CLASSIC / ENDLESS** switch under the game's NORMAL / HARDCORE one. The game remembers your choice. Endless runs start with **$15 on top of the path's own money**: Rookie $40, Nitro Head $25, Gunslinger $15. Hardcore endless runs get no bonus: Rookie $25, Nitro Head $10, Gunslinger $0, as in the normal game.

HARDCORE works with Endless too. On top of the game's own hardcore rules, there's no starting-money bonus and the loop bonuses for enemies are 1.5× as big (see the Hardcore settings below).

## Each new loop

- The new map starts at its first race, like a new run.
- Enemy drivers keep the levels they have earned and keep levelling as the game normally does. **Every 5 loops** (after loop 5, 10, 15, …) they also get 2–5 extra stat points each. They top out at 44 points ("FULLY KITTED").
- **Enemy health and the damage you take** go up together. Loop 1 is normal, then each loop adds +5% for the first three (loop 2 +5%, loop 3 +10%, loop 4 +15%), then +10% (loop 5 +25%, loop 6 +35%, …). Hardcore: +7.5% steps, then +15%. Damage covers crashes, explosions and enemy guns, not damage your own items do to you.
- The full tables are in [docs/DIFFICULTY.md](../docs/DIFFICULTY.md).
- The run map shows a copy of the objective box at the same height as the real one, just left of the START panel. It takes turns showing the loop and the race you're on, then the current modifiers and your best loop. Every race from loop 2 on calls out the loop number.

## Settings

`BepInEx/config/halfgrip.endless.cfg`:

| Key | Default | |
|---|---|---|
| General.Enabled | false | New runs are endless. The New Run switch sets this. A run in progress keeps the mode it started with, and a run saved before the mod was installed stays classic. |
| General.StartingBonus | 15 | Money added to the path's own starting money |
| Difficulty.UpgradeEveryLoops | 5 | Enemy drivers get extra stat points after every this many loops |
| Difficulty.LoopUpgradeMin / Max | 2 / 5 | How many extra stat points each driver gets then |
| Difficulty.EarlyLoops | 3 | How many loops after loop 1 use the early step |
| Difficulty.EarlyStep | 0.05 | Enemy health and damage taken added per early loop (+5%) |
| Difficulty.LateStep | 0.10 | Added per loop after that (+10%) |
| Hardcore.StartingBonus | 0 | The same, hardcore (0 = the path's own money) |
| Hardcore.LoopUpgradeMin / Max | 3 / 7 | Extra stat points every 5 loops, hardcore |
| Hardcore.EarlyStep | 0.075 | Early step, hardcore (+7.5%) |
| Hardcore.LateStep | 0.15 | Late step, hardcore (+15%) |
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

With cheats on, press **Shift+Y** on the map (or type `winnode` in the console) to clear each node of your current run, up to and including the finale. You land on loop 2's map with your items, money and lives. Avoid `stage N` for this: it throws your run away for a brand-new one on the Default loadout, which has no items.
