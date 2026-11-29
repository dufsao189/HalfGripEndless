# CLAUDE.md

Endless: a HalfGripTools source mod for Half Grip Demo. The game compiles `Endless/src/*.cs` at startup (C# 10, no DLL shipped). `Endless/` is the folder players install into `BepInEx/HalfGripMods/`.

- Compile check: `dotnet build tools/Check.csproj` (`-p:GameDir=...` if the game isn't at the Linux Steam default).
- Test: copy `Endless/` into the game, play, read `BepInEx/LogOutput.log`.
- Never add values to the game's run save: keep state in the `endless.*` SaveData keys. Anything that levels enemies live must also be replayed in `EndlessRun.RestoreLevels`.
- Do nothing while `Net.InRoom` (Multiplayer).
- Difficulty: `EndlessRun.Bonus(loop)` (health and damage curve) and `PointsAfter` (driver points every 5 loops). If you change either, update [docs/DIFFICULTY.md](docs/DIFFICULTY.md) and the READMEs.
- Release: bump `version` in `Endless/mod.json`, push `main`, `gh release create v<ver> Endless-<ver>.zip`.

Read [docs/NOTES.md](docs/NOTES.md) before touching UI code, game hooks or releases.
