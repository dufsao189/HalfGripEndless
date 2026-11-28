# Half Grip: Endless

<img src="Endless/icon.png" width="96" align="right" alt="Endless icon">

A mod for **Half Grip Demo**. Beat the finale and the run keeps going: a new map is dealt and you carry on with the same car, items, money and lives. Each loop the drivers get tougher. The run ends only when your last life is gone.

- **CLASSIC / ENDLESS switch** on the New Run screen, under the game's NORMAL / HARDCORE switch.
- **$40 starting money** for endless runs (a loadout that gives more keeps its own).
- **Every loop:** enemy drivers gain extra stat points, and from loop 2 enemies get +15% health and you take +15% damage per loop (crashes, explosions, enemy guns).
- **Endless + Hardcore:** the game's hardcore rules, plus bigger loop bonuses for enemies (+20% per loop, more stat points).
- **Loop box on the map** next to the START panel, in the game's own art: the loop, the race you're on, the current modifiers and your best loop.

Made for game version 0.419 with HalfGripTools 1.0.6. All the numbers can be changed. See [Endless/README.md](Endless/README.md) for the settings and details.

## Install

You need [BepInEx 5](https://github.com/BepInEx/BepInEx) and [HalfGripTools](https://github.com/4l3x4nd3r0/HalfGripTools) 1.0.6 or newer in the game. The [HalfGripMods installer](https://github.com/4l3x4nd3r0/HalfGripMods) sets both up for you.

**With the HalfGripMods installer (Windows):** press **+ ADD** and paste

```
https://github.com/dufsao189/HalfGripEndless
```

**By hand (Windows or Linux):** download the latest `Endless-<version>.zip` from the **[Releases page](https://github.com/dufsao189/HalfGripEndless/releases/latest)** and unzip it into `BepInEx/HalfGripMods/` in the game folder. You should end up with `BepInEx/HalfGripMods/Endless/mod.json`. HalfGripTools compiles the mod the next time the game starts; there is no DLL to download.

To update, download the newest zip from the [Releases page](https://github.com/dufsao189/HalfGripEndless/releases/latest) and replace the `Endless` folder with the one inside it. To remove it, delete the folder, or switch it off in the game's mod manager.

## Good to know

- **It writes to your save:** a few `endless.*` keys next to the game's own run, so an endless run survives a restart. `endless.best` (your highest loop) is kept across runs.
- Endless runs never count as won, so they don't give win unlocks or achievements.
- It does nothing in Multiplayer rooms.
- Turning the mod off mid-run makes the run a normal one again: the next finale wins it.

## The code

Everything is plain C# in [`Endless/src`](Endless/src), compiled by HalfGripTools when the game starts:

- `EndlessRun.cs`: dealing the next loop, difficulty scaling, starting money, save keys.
- `Patches.cs`: the Harmony hooks into the game (finale, enemy health, damage taken).
- `Overlay.cs`: the loop box on the map and the "LOOP n" call-out in races.
- `MenuSwitch.cs`: the CLASSIC / ENDLESS switch on the New Run screen.

The icon is drawn by [`art/make_icon.py`](art/make_icon.py) (needs Pillow).

To compile-check changes without starting the game: `dotnet build tools/Check.csproj` (see the comment at its top). Notes for contributors are in [docs/NOTES.md](docs/NOTES.md) (short version for Claude Code: [CLAUDE.md](CLAUDE.md)).

## License

MIT, see [LICENSE](LICENSE).
