<p align="center">
  <a href="https://piestyx.dev/game-mods/caves-of-qud/"><img src="assets/caves-of-qud.png" width="96" height="96" alt="Qud State Extractor on piestyx.dev"></a>
</p>

![Qud State Extractor](assets/readme_banner.jpg)

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)](https://learn.microsoft.com/en-us/dotnet/) [![language](https://img.shields.io/badge/language-C%23-239120)](https://learn.microsoft.com/en-us/dotnet/csharp/tour-of-csharp/overview) [![OS](https://img.shields.io/badge/OS-Linux-0078D4)](https://kernel.org) [![CPU](https://img.shields.io/badge/CPU-x86__64-FF8C00)](#getting-it-running-on-linux) [![Licence](https://img.shields.io/badge/licence-0BSD-207164)](LICENSE)

# Qud State Extractor

I made this while working on Orielle. Knowing what's in my inventory is handy. To select something I also need to know which screen is open and which key to press.

The mod writes that information to local files as I play Caves of Qud. It also exports player and world state, quests, journal entries, dialogue and messages. You can read the files with whatever you like.

## Getting it running on Linux

1. Enable scripting mods in Qud. Put `mod.json` and the `core`, `exporters`, `patches` and `scrapers` folders together under `Mods/QudStateExtractor/`. Qud compiles the source.
2. Copy [the example settings](.env.template) to `.env` beside `mod.json`. If you already have one, check it against the example, especially `BASE_FILE_PATH` and `AGENT_FILE_PATH`.
3. Enable the mod and restart Qud. At the main menu, press Esc to open the quit prompt, then Esc again to cancel. Watch `current_view.json` change and check `ui_popup.json` for the choices and keys.

In a game, open your equipment screen. The details stay in `equipment_screen.json` after you leave the screen.

The example writes to `~/.config/unity3d/Freehold Games/CavesOfQud/StateLogs/`. To change it, set `BASE_FILE_PATH` to an absolute directory with or without a trailing `/`. You can override each file separately. Spaces are fine without quotes. Use `${HOME}` for your home directory. Other variables must be defined in the file.

You can symlink the mod folder. Use regular writable files for exports. The mod replaces each snapshot in one go and skips read-only files and file symlinks.

If a file is missing, check the relevant setting and directory permissions. Unresolved or cyclic paths are skipped. Set `ENABLE_VERBOSE_LOGS=true` and restart to see which folder supplied the settings.

`message_log.txt` appends messages until the exact message `You died.` resets it. The old `LOG_FILE_MAX_SIZE` setting has no effect.

## Checking the build

I can compile the DLL separately with Mono (`mono-csc` or `mcs`) or the .NET SDK. Pass the directory containing `CoQ_Data` or set `CAVES_OF_QUD_DIR`.

```bash
./build.sh "/path/to/Caves of Qud"
```

This writes `ModAssemblies/QudStateExtractor.dll` in the checkout. I use the source installation above for play. The offline tests use the .NET 10 SDK, temporary files and stand-ins for game objects.

```bash
./tests/config.sh
./tests/outputs.sh
```

## Licence and credits

I first released Qud State Extractor on 24 June 2025. My code, documentation and [water flask icon](assets/caves-of-qud.svg) are under [0BSD](LICENSE). You can use, change and share them, including commercially, without crediting me.

[MiniJSON](core/MiniJSON.cs) is by Calvin Rien, based on work by Patrick van Bergen. Keep its MIT notice when redistributing it, including in a compiled mod.

This is an unofficial mod for [Caves of Qud](https://www.cavesofqud.com/) by Freehold Games. The licence excludes the game, text from the game in exports, and the [game art and logo](https://www.cavesofqud.com/press-kit/) in the banner.
