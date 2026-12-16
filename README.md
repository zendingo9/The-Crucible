# Psycast Studio - The Crucible

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3856320412)

An independent thermal path for Vanilla Psycasts Expanded. A single caster can put out a fire, keep a storeroom cool and hold a doorway with a guardian made of volcanic glass. The same path can turn a courtyard into an active vent.

## Open Methods

**[Open Methods for independent projects](Docs/Open-methods.md)** · [By task](Docs/Open-methods.md#by-task) · [First psycast](Docs/First-psycast.md) · [Isolated startup and Shunter’s influence](Docs/Native-trials.md#startup-research)

Compare [Royalty and VPE casting](Docs/First-psycast.md#two-casting-systems) or use the [offline DLL inspector](Docs/First-psycast.md#offline-inspection), [log comparison](Docs/Native-trials.md#compare-two-loads) and [production recipes](Docs/Production.md) separately. The build below and `check.py` target The Crucible.

Use the [source and production tools](LICENSE.md) under MIT and the original documentation and audiovisual assets under CC BY 4.0. The [concept sheet](Art/Sheet.png) and [crop recipe](Art/import_sheet.py) are included. See the [licence map](LICENSE.md) for attribution, third-party terms and exclusions.

## Build a local mod

Use the .NET 10 SDK and a licensed RimWorld 1.7 installation with Royalty. The tested engine is the Windows Waylith build 1.7.5028 rev893. The project references these installed dependencies directly.

| Requirement | Workshop folder | Build input under that folder |
|---|---|---|
| [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077) | 2009463077 | `1.7/Assemblies/0Harmony.dll` |
| [Vanilla Expanded Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=2023507013) | 2023507013 | `1.7/Assemblies/VEF.dll` |
| [Vanilla Psycasts Expanded](https://steamcommunity.com/sharedfiles/filedetails/?id=2842502659) | 2842502659 | `1.7/Assemblies/VanillaPsycastsExpanded.dll` |

After setting both roots compare `python trial.py inputs` with the [reference inventory](Docs/Data/Inputs.json). [Harmony package and library versions](Docs/Native-trials.md#harmony-compatibility-check) identify a tested combination only.

1. Set `GamePath` to the game directory containing Assembly-CSharp.dll, UnityStubs.dll, Waylith.dll and Waylith.UnityCompat.dll. Set `WorkshopPath` to the parent of the three numbered folders, usually the directory named `294100`. Paths may refer to different libraries.
2. From this checkout run the following commands. The first uses Python 3.11+ and its standard library. It is optional for compilation.

```console
python check.py
dotnet build Source/Crucible.csproj -c Release -p:IncludeSourceRevisionInInformationalVersion=false
```

The release command omits the enclosing Git commit from the assembly version so that a checkout and a source ZIP produce the same DLL with the same SDK and inputs. You can also pass `-p:GamePath="..."` and `-p:WorkshopPath="..."` on the build command. [The project](Source/Crucible.csproj) writes only Crucible.dll into Mod/Assemblies. Its NuGet configuration clears package sources. If restore still tries an inaccessible user config, the offline build here worked with `--configfile Source/NuGet.Config` and disposable `DOTNET_CLI_HOME` and `APPDATA` directories. All game textures, GLSL and delivery WAVs for the path are already in [Mod](Mod/). Neither Python nor the mastering tools run in game.

3. [Verify isolation](Docs/Native-trials.md#before-launching). Copy just the contents of Mod into a **fresh** Crucible directory in an isolated game's Mods folder. Confirm the resulting paths are `Crucible/About/About.xml` and `Crucible/Assemblies/Crucible.dll`. The optional promotional screenshot in the release ZIP is deliberately separate from this source tree. Do not enable two copies with the same package ID.
4. Enable dependencies in the verified order, then The Crucible. Select a psycaster, open Psycasts and find **Psycast Studio**. The path starts at Cinderbrand. [Run the smoke test](Docs/Native-trials.md#smoke-test) before changing any mechanics.

## Verify a playable ZIP

`python trial.py package Mod Crucible.zip Crucible.dll` compares an existing **files-only** ZIP (one enclosing folder) to the reviewed mod directory, including every relative name and file digest. If shipping a cleared preview, compare against the exact stage containing it. An earlier archive had identical paths and a different DLL.

The [checker’s file policy](trial.py) accepts About, Defs, Shaders, Sounds, Textures and one named DLL. A different layout can be valid for RimWorld. Exclude Workshop IDs, dependencies, saves, private artefacts and build tools. No extraction or upload. Review rights and file contents separately.

[Contributor constraints](AGENTS.md) · [Runtime map](Docs/Runtime.md) · [Tree artwork](Art/Tree.svg) · [Sound inventory](Audio/Inventory.csv) · [Evidence](Docs/Measurements.md) · [Sources and permissions](PROVENANCE.md)

Portions of the materials used to create this content / mod are trademarks and / or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content / mod is not official and is not endorsed by Ludeon.
