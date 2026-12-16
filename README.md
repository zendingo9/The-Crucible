# Psycast Studio - The Crucible

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3856320412)

An independent thermal path for Vanilla Psycasts Expanded. A single caster can put out a fire, keep a storeroom cool and hold a doorway with a guardian made of volcanic glass. The same path can turn a courtyard into an active vent.

**Building your first psycast?** [Trace Cinderbrand through VEF and VPE](Docs/First-psycast.md).

## Open Methods

**Working with an AI agent?** [Open Methods](Docs/Open-methods.md) routes each task to the implementation, experiments and known failure cases. Shunter’s published workflows helped establish our [isolated startup checks](Docs/Native-trials.md#startup-research).

```text
Use https://github.com/zendingo9/The-Crucible as a reference for my RimWorld mod. Follow the Open Methods links relevant to my first feature. Identify the installed contracts to verify and propose the smallest playable test. Protect my ordinary game and profile.
```

Use the [source and production tools](LICENSE.md) under MIT and the original documentation and audiovisual assets under CC BY 4.0. The [concept sheet](Art/Sheet.png) and [crop recipe](Art/import_sheet.py) are included. See the [licence map](LICENSE.md) for attribution, third-party terms and exclusions.

## Build a local mod

Use the .NET 10 SDK and a licensed RimWorld 1.7 installation with Royalty. The tested engine is the Windows Waylith build 1.7.5028 rev893. The project references these installed dependencies directly.

| Requirement | Workshop folder | Build input under that folder |
|---|---|---|
| [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077) | 2009463077 | `1.7/Assemblies/0Harmony.dll` |
| [Vanilla Expanded Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=2023507013) | 2023507013 | `1.7/Assemblies/VEF.dll` |
| [Vanilla Psycasts Expanded](https://steamcommunity.com/sharedfiles/filedetails/?id=2842502659) | 2842502659 | `1.7/Assemblies/VanillaPsycastsExpanded.dll` |

Compare `python trial.py inputs` against the [reference inventory](Docs/Data/Inputs.json) after setting both roots. The performance and release trials used **Harmony mod 3.0.5.0** with the **1.7 library 3.0.0.0-rc.11**. See the [native patch checks](Docs/Native-trials.md#harmony-compatibility-check). This records the tested version without pinning a new requirement.

1. Set `GamePath` to the game directory containing Assembly-CSharp.dll, UnityStubs.dll, Waylith.dll and Waylith.UnityCompat.dll. Set `WorkshopPath` to the parent of the three numbered folders, usually the directory named `294100`. Paths may refer to different libraries.
2. From this checkout run the following commands. The first uses Python 3.11+ and its standard library. It is optional for compilation.

```console
python check.py
dotnet build Source/Crucible.csproj -c Release -p:IncludeSourceRevisionInInformationalVersion=false
```

The release command omits the enclosing Git commit from the assembly version so that a checkout and a source ZIP produce the same DLL with the same SDK and inputs. You can also pass `-p:GamePath="..."` and `-p:WorkshopPath="..."` on the build command. [The project](Source/Crucible.csproj) writes only Crucible.dll into Mod/Assemblies. Its NuGet configuration clears package sources. If restore still tries an inaccessible user config, the offline build here worked with `--configfile Source/NuGet.Config` and disposable `DOTNET_CLI_HOME` and `APPDATA` directories. All game textures, GLSL and delivery WAVs for the path are already in [Mod](Mod/). Neither Python nor the mastering tools run in game.

3. Copy just the contents of Mod into a **fresh** Crucible directory in an isolated game's Mods folder. Confirm the resulting paths are `Crucible/About/About.xml` and `Crucible/Assemblies/Crucible.dll`. The optional promotional screenshot in the release ZIP is deliberately separate from this source tree. Do not enable two copies with the same package ID.
4. Enable the dependencies in their required order and The Crucible after them. Select a psycaster, open Psycasts and find **Psycast Studio**. The path starts at Cinderbrand. [Run the smoke test](Docs/Native-trials.md) before changing any mechanics.

## Read the parts that matter to your project

| Question | Start here |
|---|---|
| Where do costs, shapes, timing and prerequisites live? | [Runtime map](Docs/Runtime.md) · [Tree artwork](Art/Tree.svg) |
| How do I make a small hit legible or keep a sustained effect quiet? | [Picture and sound](Docs/Production.md) · [Sound inventory](Audio/Inventory.csv) |
| What should survive saving or abandoning a map? | [Save and reload](Docs/Persistence.md) · [Menu return](Docs/Native-trials.md#observed-release-checks) · [Mesh ownership](Source/CastMeshes.cs) |
| How do I measure the cost of a raid or avoid a misleading recording? | [Measurements and capture](Docs/Measurements.md) |
| What came from elsewhere? | [Sources and permissions](PROVENANCE.md) · [Shader licence](Mod/About/ShaderNotice.txt) |

[Contributor constraints](AGENTS.md) · [Read-only trial comparisons](Docs/Native-trials.md#compare-two-loads). This source tree contains no game or framework binaries. The complete development archive, saves and recording sessions stay separate.

Portions of the materials used to create this content / mod are trademarks and / or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content / mod is not official and is not endorsed by Ludeon.
