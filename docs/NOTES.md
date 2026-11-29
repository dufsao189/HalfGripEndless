# Developer notes

The long version of [CLAUDE.md](../CLAUDE.md): layout, testing, game internals, pitfalls and releasing.

## What this is

**Endless**, a mod for Half Grip Demo (Unity 6, Mono). Beating a run's finale deals a new map instead of winning, and every loop makes enemies tougher, until the player's lives run out. It's a HalfGripTools *source mod*: the game compiles `Endless/src/*.cs` at startup (C# 10, netstandard 2.1). There's no DLL to build or ship.

- `Endless/`: the mod itself. This folder is what players install, into `<game>/BepInEx/HalfGripMods/Endless/`.
  - `mod.json`: id, version, required game and HalfGripTools versions. Bump `version` on every release.
  - `src/Mod.cs`: entry point and every config entry (`BepInEx/config/halfgrip.endless.cfg`).
  - `src/EndlessRun.cs`: run state, dealing the next loop, difficulty scaling, starting money.
  - `src/Patches.cs`: Harmony hooks into the game (run start, finale, save restore, enemy health, damage taken).
  - `src/Overlay.cs`: loop box on the run map, the "LOOP n" call-out in races.
  - `src/MenuSwitch.cs`: CLASSIC / ENDLESS switch on the New Run screen.
  - `README.md`: player-facing settings table. Keep it in sync with the config entries in `Mod.cs`.
- `tools/Check.csproj`: compile check against the game's DLLs.
- `art/make_icon.py`: draws `Endless/icon.png` (Pillow).

## Build, test, install

- **Compile check:** `dotnet build tools/Check.csproj`. Add `-p:GameDir=...` if the game isn't at the Linux Steam default. Needs the .NET SDK and BepInEx + HalfGripTools 1.0.6 in the game. It should build with no warnings.
- **Install locally:** copy `Endless/` over `<game>/BepInEx/HalfGripMods/Endless/`, start the game, read `<game>/BepInEx/LogOutput.log`. Lines from the mod are tagged `[Info   :   Endless]`.
- **Quick test of the loop:** enable cheats (open Settings, type `pirgflah`, Cheats tab, turn cheats on), press backtick for the console, then Shift+Y (`winnode`) on each node up to and including the finale. Don't use `stage N`: it starts a *new* run on the Default loadout (no items) and replaces the saved one.
- There are no automated tests. Behaviour is checked in the game and in the log.

## Reading the game's code

Decompile with ILSpy: `ilspycmd -p -o <out> "<game>/HalfGrip_Data/Managed/Assembly-CSharp.dll"`. Don't commit decompiled game code. The HalfGripTools docs (`docs/WRITING_MODS.md`, `docs/GAME_NOTES.md` in 4l3x4nd3r0/HalfGripTools) cover the mod API and known game internals. The key game classes here are `RunState`, `RunMap`, `RunConfig`, `CarSkinController`, `EnemyController`, `CarLink`, `RunMapView`, `SelectedObjectiveText` and `LoadoutCarousel`.

## Things that bite

- **Never invent enum values in the run save.** `RunState.Valid` deletes a saved run with an unknown `ObjectiveKind`/`NodeState`/etc. Endless keeps its own state in separate `SaveData` keys (`endless.on`, `endless.loop`, `endless.carried`, `endless.best`). Any new state goes there too.
- **Enemy levels after a reload.** `RunState.RestoreEnemies` only replays nodes cleared on the *current* map. `EndlessRun.RestoreLevels` replays earlier maps (`endless.carried`) and loop bonuses. Anything that levels enemies live must also be replayed there, or a reload makes the run easier.
- **Multiplayer.** Everything is off while `HalfGripTools.Net.InRoom`. The Multiplayer mod runs its own races and sandboxes the save.
- **Scenes load on top of the map without unloading it.** UI the mod builds must survive `OnSceneLoaded` without being rebuilt, or it duplicates. See `Overlay.Ensure`.
- **UI positions:** work in the parent's local space (e.g. `MapTab`), not screen space. Tabs slide in, so world positions measured early are wrong.
- **Copying game UI:** instantiate under an inactive holder and strip non-`Graphic` scripts before activating, so game scripts never run `OnEnable` on the copy.
- **Pixel art:** the map strip's units equal art pixels. Don't stretch the art: widen boxes by stretching a 1-pixel slice of a plain area (see `Overlay.Piece`). Sprites may not be CPU-readable; `Sampler`/`Readable` copy them through the GPU.
- **Config defaults:** BepInEx keeps an existing `.cfg` value when a default changes. After retuning a default, say so in the release notes.
- Speedrun mode switches all mods off. That's HalfGripTools' job; don't touch the speedrun setting.

## Style

Plain, commented C#, in the same style as the official HalfGripMods. Players read mods before installing them. Comments say *why*. Log what the mod did (`Loop box: ...`, `Finale cleared: loop n begins ...`), and wrap risky UI work in try/catch with a warning, so one broken feature doesn't take the run logic down with it. No network or file access beyond the game's own `SaveData` and the BepInEx config.

## Releasing

1. Bump `version` in `Endless/mod.json`. Update `Endless/README.md` if settings changed.
2. Compile check, then test in the game.
3. Commit and push to `main`. Pushing alone ships nothing: the HalfGripMods installer (**+ ADD**) downloads the tag of the repo's *latest release*, so step 4 is what reaches players.
4. Zip the `Endless/` folder as `Endless-<version>.zip` (the folder at the zip's top level) and run `gh release create v<version> Endless-<version>.zip --title "Endless <version>" --notes "..."`, and make sure it is marked Latest (no `--prerelease`). Manual installs are pointed at the Releases page.
