# Carrier Mishaps for Sea Power

Flying from ships can go wrong: wave-offs, missed wires, the barrier, ramp strikes, weak catapults, engine failures, helicopters on moving decks. The odds come from the figures of the aircraft, the pilots, the ship and the sea.

- **Steam Workshop:** https://steamcommunity.com/sharedfiles/filedetails/?id=3863204387
- **Version:** 1.0.0
- **Requires:** Anchor Chain
- **Manual:** [docs/MANUAL.md](docs/MANUAL.md)

This repository holds the source code of `CarrierMishaps.dll`. To play, subscribe on the Workshop: you do not need anything from here.

## Building

You need the .NET SDK 8 (see `global.json`), Sea Power with BepInEx 5, and Anchor Chain from the Workshop.

```
dotnet build src/CarrierMishaps/CarrierMishaps.csproj -c Release
```

If the game is not in the default Steam folder:

```
dotnet build src/CarrierMishaps/CarrierMishaps.csproj -c Release /p:GameDir="D:\SteamLibrary\steamapps\common\Sea Power"
```

The result is in `src/<project>/bin/Release/netstandard2.1/`. The build is deterministic: the same source, the same game and Anchor Chain versions and the same SDK give the same file. No game, BepInEx or Anchor Chain files are included here; they are read from your own installation.

## Bench

`tests/ModelBench` runs the landing model without the game and compares it with the program it was calibrated with.

## Published builds

The DLL on the Workshop is the one this source gives. Its SHA-256:

| Version | File | SHA-256 |
|---|---|---|
| 1.0.0 | `CarrierMishaps.dll` | `55c5e33113879026fc1e0f86ee91533a80534a9cd12e677bcbc81ce05a055848` |

## License

[MIT](LICENSE). Sea Power is by Triassic Games and published by MicroProse; this is an unofficial mod.
