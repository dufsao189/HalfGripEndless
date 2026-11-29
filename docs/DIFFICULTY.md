# How Endless scales difficulty

Since 1.6.0 (starting money: 1.6.1). Code: `Endless/src/EndlessRun.cs` (`Bonus`, `PointsAfter`, `RestoreLevels`) and `Endless/src/Patches.cs` (where the numbers are applied).

Loop 1 is the game's own map and plays exactly like a classic run. From loop 2 on, enemies get tougher in three layers.

## 1. The game's own driver levelling (not changed by the mod)

Every AI driver has upgrade points spread over grip, top speed, acceleration, brakes, air drag, downforce, health, weather handling and nitro. Drivers top out at **44 points** ("FULLY KITTED"). The game hands points out as usual, and in Endless this simply carries on into every new map:

| When | Points per driver | With HARDCORE |
|---|---|---|
| Run starts | 0–2 | 2–5 |
| Each race, won or lost | 0–1 | 0–1 |
| Each race you clear | 1–4 | 1–4, plus 1–2 |

## 2. Extra driver points every 5 loops

At the end of loop 5, 10, 15, 20, … every driver gets **2–5** extra points (Hardcore: **3–7**), on top of the game's own levelling.

| Setting | Default | Hardcore |
|---|---|---|
| `Difficulty.UpgradeEveryLoops` | 5 | (shared) |
| `Difficulty.LoopUpgradeMin` / `Max` | 2 / 5 | `Hardcore.LoopUpgradeMin` / `Max`: 3 / 7 |

## 3. Enemy health and damage taken

One number per loop raises both **enemy health** (every AI car, the boss too, set when the race starts) and the **damage you take** from crashes, explosions and enemy guns. Damage your own items do to you is not scaled.

Each of the first 3 loops after loop 1 adds a small early step. Every loop after that adds a bigger late step:

```
bonus(loop) = EarlyStep × min(loop − 1, EarlyLoops) + LateStep × max(0, loop − 1 − EarlyLoops)
```

| Loop | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Endless | 0% | +5% | +10% | +15% | +25% | +35% | +45% | +55% | +65% | +75% | +85% | +95% |
| Endless + Hardcore | 0% | +7.5% | +15% | +22.5% | +37.5% | +52.5% | +67.5% | +82.5% | +97.5% | +112.5% | +127.5% | +142.5% |
| Extra driver points so far | 0 | 0 | 0 | 0 | 0 | 1× | 1× | 1× | 1× | 1× | 2× | 2× |

| Setting | Default | Hardcore |
|---|---|---|
| `Difficulty.EarlyLoops` | 3 | (shared) |
| `Difficulty.EarlyStep` | 0.05 (+5%) | `Hardcore.EarlyStep`: 0.075 (+7.5%) |
| `Difficulty.LateStep` | 0.10 (+10%) | `Hardcore.LateStep`: 0.15 (+15%) |

The bonus keeps growing for as long as the run lasts, so a run always ends eventually.

## Starting money

Each starting path has its own money, set by the game: Rookie $25, Nitro Head $10 (starts with NO2, −20% max HP), Gunslinger $0 (starts with the Slug Shotgun). Endless adds a flat bonus so the paths keep their trade-offs:

| Path | Classic | Endless (+$15) | Endless + Hardcore (+$0) |
|---|---|---|---|
| Rookie | $25 | $40 | $25 |
| Nitro Head | $10 | $25 | $10 |
| Gunslinger | $0 | $15 | $0 |

Settings: `General.StartingBonus` (15), `Hardcore.StartingBonus` (0). 1.6.0 used a $40 minimum for normal endless runs instead (`General.StartingMoney`, ignored since 1.6.1).

## After a reload

The game re-levels drivers only from the races cleared on the current map. `EndlessRun.RestoreLevels` replays the rest: the clears on earlier maps (`endless.carried` in the save) and every 5-loop point grant so far. Quitting and continuing doesn't make a run easier. The health and damage bonus is worked out from the loop number, so it needs no replay.

## Changes from 1.5.x

| | 1.5.x | 1.6.1 |
|---|---|---|
| Extra driver points | every loop | after loop 5, 10, 15, … |
| Health / damage per loop | +15% every loop (Hardcore +20%) | +5% for 3 loops, then +10% (Hardcore +7.5%, then +15%) |
| Loop 5 | +60% | +25% |
| Loop 10 | +135% | +75% |
| Starting money | at least $40 (hardcore too) | the path's own + $15 (`General.StartingBonus`); hardcore + $0 (`Hardcore.StartingBonus`) |

The old settings `EnemyHealthPerLoop` and `DamageTakenPerLoop` no longer do anything. They may stay in an existing `.cfg` file, but the mod ignores them. A run already in progress uses the new curve from the next time the game starts. On that reload its drivers are re-levelled with the new 5-loop timing, so a run on loop 2 or later loses the loop points it already had and gets a little easier.
