# Assignment integration and gameplay polish

## Implemented

- The 11 terrain sprites, seven forest types, 13 faction emblems, six ships and 20 original occupation paintings are connected to the current data assets. European nation-selection cards use the assignment flags too.
- The lecture's 27 occupation IDs stay in their existing order. All 27 have registered LandUnitData assets and sprites. Four later specialist paintings supply Sugar Planter, Tobacco Planter, Rum Distiller and Tobacconist. Silver Miner, Rancher and Firebrand Preacher reuse matching retained illustrations; they do not have distinct new commissioned paintings.
- 79 exported PNGs are imported under `Assets/Resources/Assignment`. The integration manifest records their source paths and SHA-256 hashes. Original exports in `Artifacts` are retained. A generated transparent atlas additionally supplies 13 individual faction representative sprites.
- All 16 market goods use assignment icons, including the retained silver, horse and trade-goods exports. Food and fish remain two visual variants of resource 0.
- Main menu and Europe use blank assignment paintings with live controls. Dialogs use individual character paintings, blank boards and live decision buttons. The Philip IV study is used for royal dialogue only for Spain in 1644, and is available with its attribution context in the guide.
- The town's previously empty building panel displays the 16 assignment buildings. Clicking one opens the building-role guide. This does not implement building construction or grant unimplemented production, defense, storage or education bonuses.
- F1 or the Field Guide button opens goods, buildings, all eight production chains, expedition controls, occupations and terrain studies. Current market prices and colony stock are read from live game state. Processing diagrams do not add numerical conversion rates.
- Restored the full hex polygon hit area, overlapping-unit click routing, sprite-based unit hit targets, legal adjacent movement and cost overlay, G toggle, rejected-passenger-landing guard, Escape panel exit, and repeat-open town cleanup.
- Movement execution and the overlay share terrain/budget validation; friendly ports remain valid ship destinations. Map controls and camera input are blocked under game dialogs and management panels. Tab skips off-map ships, hidden recruits and workers, while retaining passenger selection.
- Fixed cargo-stack capacity and partial transfers, charging only accepted goods, affordability checks, shared passenger/cargo capacity, a delivered cargo drag's end callback, stale terrain-slot decorations, repeated profession yield accumulation, clearing-forest movement cost, and an incorrect passenger reparenting target.
- Removed a UnityEditor import from runtime GameManager code so Player compilation is possible.
- Changed menu, guide and dialog button labels to light parchment text for contrast against the dark button artwork. Removed the unsupported serialization attribute from the runtime two-dimensional hex array.
- The 8 December follow-up replaces the saved lecture presentation in all three scenes and UI prefabs. It fixes the scene-background/card-background name collision, separates characters from combined lecture dialog boards, stretches the small dialog container, keeps nation selection bound to a separate preview image, and moves market prices fully inside the visible area. See [the artwork replacement record](ARTWORK_REPLACEMENT.md).

## Manual and scope

Behavior follows `(V.2) Colonization-Game Production Manual (1).docx`, including the existing lecture systems for turns, pioneers, field specialists, Europe, cargo, immigration, combat, diplomacy and event dialogs. No change is made to the manual's terrain yields, market starting prices, starting faction composition or turn rules. The older 20-entry artwork enum is not copied over the newer 27-entry lecture enum.

## Verification

- Offline Roslyn compilation against the installed Unity 6000.5.6f1 assemblies: Editor and Player runtime configurations pass. The opt-in Editor smoke-check code also compiles.
- All 79 imported export files match their original bytes; the generated atlas hash also matches. Data-asset GUIDs resolve, asset GUIDs are unique, 13 faction portrait references are distinct, all 27 occupations are registered in Map01, and the hex collider is a polygon.
- Coplay MCP for Unity v10.0.0 is pinned in `Packages/manifest.json`; the connected Unity 6000.5.6f1 editor was reached through the Unity connector during this follow-up.
- Latest live Play Mode verification on 8 December 2026 at 14:13 Bangkok time: **33 passed, zero failed**. The runner exercised the real Map01, MainMenu and SelectNation scenes, including the actual nation-card callback and commission portrait routing, and returned to the saved MainMenu scene with Play Mode stopped. The retained [JSON report](verification/assignment-playmode-report.json) lists every check.
- Passing scenarios include assignment catalogs, rejected and completed passenger landing through the scene EventSystem, settlement tool spending and creation, repeated town opening without duplicated icons or food yield, town/Europe/guide input blocking, cargo stack limits, shared passenger capacity, and the New Voyage button loading faction selection.
- Game-view captures at **1106 x 581** were inspected for the main menu, five nation cards, commission, map, goods guide, town and Europe. Separate live captures were reviewed for the naval question, royal task and Maya diplomacy dialog. The original lecture illustrations are no longer referenced by the three saved scenes or UI prefabs in the audited legacy image folders; the [audit](verification/assignment-artwork-audit.json) records zero remaining references. Current captures are retained beside the report.
- Native mouse and keyboard verification remains pending. The Windows input helper could not initialize in this session, and the fallback UI connector reported that the Unity window was minimized. Callback tests do not establish native-input behavior. The earlier batch-editor licensing failure does not affect the completed connected-editor checks.

Run `python tools/verify_assignment_integration.py` for the offline checks. In the open Unity editor, save the scene and choose **Colonization > Verify assignment integration** to run real-scene Play Mode checks. The runner restores the previous saved scene and writes its results to `Temp/AssignmentVerification/playmode-report.json`. It exercises EventSystem callbacks, not native mouse hardware. No test run is triggered automatically without a request file or this menu action.

Native input, other guide tabs and dialog states, multiple aspect ratios, and a standalone Player build still need checking before calling the build submission-ready.
