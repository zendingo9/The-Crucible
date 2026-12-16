# Sources and permissions

Psycast Studio is an independent production. OpenAI Codex developed the runtime, effects, tools and procedural audio, ran native tests and prepared the presentation and development materials. ChatGPT assisted with research, creative development, concepts and publication work. The human director set the creative direction, provided and selected artwork, reviewed sound and visuals, ran colony playtests and controls release decisions.

## What is in this tree

| Material | Origin and scope |
|---|---|
| [C#](Source/) and [definitions](Mod/Defs/) | Project implementation for the installed RimWorld 1.7, VEF, VPE and Harmony contracts. Uses native and framework types, inherited Defs and identifiers including VPE_PsycastBase, VPE_ConstructBase and VPE_MetalBody. The dependencies supply those definitions at runtime. No game, decompiler output, framework binary or copied framework source is bundled. |
| [GLSL](Mod/Shaders/) | The world-space interface and vertex conventions incorporate work from **More Shader Visuals**, copyright 2026 afbqwer, MIT. See [the upstream shield source](https://github.com/afbqwer/Rimworld-VisualTweaks-mod/tree/63b0e018666ce6662603dcf170c3ca7929fc7a23/Source/Base/Shield) and [its licence](https://github.com/afbqwer/Rimworld-VisualTweaks-mod/blob/63b0e018666ce6662603dcf170c3ca7929fc7a23/LICENSE). Keep the full [MIT notice](Mod/About/ShaderNotice.txt) with copies or substantial portions. The ability-specific materials, colour, motion and procedural effects were developed for this work. No separate shader mod is required. |
| [Path artwork](Mod/Textures/Crucible/) | Ten icons and the background are exact regions of the [concept sheet](Art/Sheet.png) generated through ChatGPT and supplied by the director. [Crop geometry](Art/import_sheet.py) identifies the inputs. These are supplied art, not procedural recreations. The board records an early arrangement. [The release tree](Art/Tree.svg) and XML define the final layout. Private exchanges are excluded. |
| [Other textures](Mod/Textures/) and [artwork tools](Art/) | Project-generated utility glyphs, articulated Core graphic and packed texture fields. The Lance uses the studio's earlier two-dye collision study as [an offline texture generator](Art/flow.py). The final beam is independent. Caldera uses two successive procedural ground passes. The tree and cover layouts are editable SVGs without embedded game imagery. The playable mod separately carries a static cover derived from the director's titled native gameplay capture. |
| [Audio](Audio/) and [game WAVs](Mod/Sounds/) | 58 original procedural cues. Each has a pre-dither mono 48 kHz float master and a PCM16 delivery file, documented in the [inventory](Audio/Inventory.csv). Four earlier project-generated dry fracture tails are inputs to Blackglass. There are no legacy beam-duel voices, downloaded samples, sampled game sounds, external impulse responses or model weights. |
| [Notes and measurements](Docs/) | Original explanations, tests and aggregate native measurements. The launch environment, save files, videos, proprietary assemblies, local logs and private production history are excluded. |

## References that informed the design

The [task index](Docs/Open-methods.md) links to method-level readings. These pins document inspected examples. Runtime evidence and its version limits are in [native trials](Docs/Native-trials.md).

- Thanks to the Vanilla Expanded team for [VEF and VPE](Docs/First-psycast.md) and to Andreas Pardeike for [Harmony](https://github.com/pardeike/Harmony). [Skipdoor](Docs/Persistence.md#three-different-costs) helped establish the minimum-heat contract. Existing channelled abilities informed the decision to make the live job own channel costs. The path uses the standard VPE tab and extension fields.
- [Shunter](https://github.com/sam-hunt) made project workflows inspectable. His [repository guidance](https://github.com/sam-hunt/rimworld-l10n/blob/82ac4893f02ba4fd62ae9ad107fa28cf1c712f38/CLAUDE.md) and [smoke testing](https://github.com/sam-hunt/rimworld-l10n/blob/82ac4893f02ba4fd62ae9ad107fa28cf1c712f38/smoke/startup_smoke.py) influenced the short agent instructions and isolated verification process.
- Merthsoft's Designator Shapes, Scherub's Planning Extended and rabiosus's Draw From Center informed interaction research. [Pathfinding Avoidance](Docs/Runtime.md#route-planning), [the Path Avoid listing](https://steamcommunity.com/sharedfiles/filedetails/?id=3779284077) and [Zombieland's patch audit](Docs/Native-trials.md#harmony-compatibility-check) informed the routing investigation. No third-party drawing tools or pathfinder are included.
- [ColonyScale and Free Performance](Docs/Measurements.md#repeating-a-useful-comparison), [Rimgate](Docs/First-psycast.md) and [YetAnotherOptimizer](Docs/Native-trials.md#observed-release-checks) informed paired testing and lifetime checks. Their infrastructure, patches and results are not distributed here.
- Visual motion studies included CosmicGalaxyEnt.Studio's [Project CIR, 21–29 seconds](https://www.youtube.com/watch?v=EYAnvlyYbPs&t=21s) and a supplied Mana Odyssey beam study. Promotional layout references included Vanilla Expanded's own path pages. No frames, sound, logos or page artwork from those references were incorporated.

## Tools and use

The studio’s [metadata inspector](Tools/Inspect/), [frame diagnostic](Tools/frames.py), [trial checks](trial.py) and [tests](Tests/) are original tools under the [MIT notice](Mod/About/MIT.txt). They read local inputs. No extracted IL or private observer is included.

Production used .NET 10, Python, NumPy, Pillow and SciPy. Local FFmpeg was used for promotional exports. None of these tools is redistributed. See [the build](README.md) and [asset recipes](Docs/Production.md). All marks remain with their respective owners. The [RimWorld EULA](https://rimworldgame.com/eula/) applies to the game and mods.

The [licence map](LICENSE.md) covers original code and tools under MIT and original documentation and audiovisual work under CC BY 4.0, including the ChatGPT concept artwork and crops, to the extent Psycast Studio has applicable rights. The third-party shader notice remains in force.

Portions of the materials used to create this content / mod are trademarks and / or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content / mod is not official and is not endorsed by Ludeon.
