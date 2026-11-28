# Building the translation plugin

## Requirements

- Windows and the .NET Framework C# compiler (`csc.exe`, Framework64/v4.0.30319).
- A legitimate Steam installation of Little Witch in the Woods 7.5.0.0.
- BepInEx 5.4.23.5: `BepInEx.dll` and `0Harmony.dll` from its `BepInEx/core` directory.

From PowerShell in this source directory:

```powershell
./Build.ps1 -GameFolder 'D:/SteamLibrary/steamapps/common/Little Witch in the Woods' -LoaderFolder 'C:/BepInEx/BepInEx/core'
```

`LoaderFolder` defaults to `BepInEx/core` under the supplied game directory. The result is `build/LittleWitchBrasil.Translation.dll`. The compiler reads game assemblies as references; it never changes them. Resource data and community artwork from `assets` are embedded into the DLL.

Run `./Package.ps1` after building to generate the Thunderstore ZIP. The ZIP contains the plugin, documentation, icon and dependency metadata, without an installer or loader binaries.

## Data and architecture

- `src/TranslationData.cs`: strict readers for gzip-compressed LWT1, LWD1, LWQ1 and LWF1 data.
- `src/RuntimeTables.cs`: separate Unity localization tables for PT-BR; original English tables remain intact.
- `src/Plugin.cs`: registers the locale, adds it to the native menu, adds dialogue/quest translations in memory and localizes calendar abbreviations.
- `src/RuntimeFonts.cs`: reconstructs two font bundles in memory from version-specific LWB1 deltas after checking original/target SHA-256, then creates seven dynamic TMP fallback fonts.
- `src/CommunityIntro.cs`: community splashscreen using embedded artwork.
- `src/RuntimeDriver.cs`: keeps the locale menu available during scene initialization.

The checked-in `assets/*.bin.gz` are sufficient to compile. `tools/build_resources.py` documents regeneration from the historical translation exports and verified original/patched font assets. Regeneration additionally requires Python 3.12, UnityPy 1.25.4, the historical translation JSON files and matching local game resources; those original game files are not distributed here. This repository does not claim a complete one-command regeneration of the historical translation/font edits.

## Verification

Launch an isolated, unmodified test installation with the plugin and `--lwb-selftest` for table/dialogue checks. Quest checks inspect only already-loaded tables; absence at the title screen is not a pass for all quests. `--lwb-test-background` is an optional development flag to keep this test process updating while unfocused. Neither flag is needed for players.

Manual verification performed on 7.5.0.0: switch to English and restart, switch back to PT-BR and restart; inspect accented menu/dialogue text, the splash and Z skipping, and dialogue/quest text in an existing save. Seventeen original files affected by the old manual translation were hash-checked unchanged in the isolated installation.

Known issue: TMP material errors were logged on application shutdown in the test session. This remains an investigation item; the release notes do not assert an error-free log or exhaustive gameplay coverage.
