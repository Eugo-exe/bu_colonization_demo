# Game feel, UI and onboarding polish

Presentation-only pass on top of the Manual's systems. Turn order, movement costs, yields, prices,
combat, diplomacy, Europe trade, recruitment and every event dialog work exactly as the Manual
describes. The new code reads game state and calls the same public methods as the keyboard keys.

## What a new player now sees on the map

| Element | What it does |
| --- | --- |
| Top bar | Nation and flag, year and turn, animated treasury, turn status, Europe (E) and sound toggle |
| Next step panel | Five-step guide that follows the Manual's opening: sail west, go ashore, found a colony, put colonists to work, trade with Europe. Each step ticks off by itself and shows a live hint for the current situation. Collapsible. |
| World pointer | Animated arrow: "Sail west" from the ship, "Press Tab, then land here" on the nearest shore, "Click to open colony" on the first colony |
| Unit card | Portrait, status, move pips, strength, tools, hold space, terrain, a one-line hint, and buttons for Next unit (Tab), Clear forest (P), Build colony (B), Open colony (Enter) |
| End turn button | Backspace equivalent; glows when every unit has used its moves |
| Hex tooltip | Terrain, forest, move cost, owner, foreign units, and whether a right-click will move, attack or why it can't |
| Rejected orders | Floating reason at the hex, such as "Needs 3 moves" or "Ships stay at sea" |
| Colony and Europe | One-line instructions for drag-and-drop work, buying, selling and sailing |

## Juice

- Synthesized sound effects (no audio files): clicks, hover, selection, sailing, steps, chopping,
  coins, turn bell, colony fanfare, discovery, dialog paper, combat drum. SOUND ON/OFF is remembered.
- Camera glides to on-screen targets, follows the moving unit, eases zoom and shakes for combat and
  new colonies. Off-screen jumps still cut instantly.
- Ships sway, walkers hop while moving, units squash on arrival, the selected unit's border breathes,
  legal-move highlights pulse gently.
- Buttons lift on hover and squash on press; dialogs and story panels pop in; scenes fade in.
- Turn banner, toasts for founded colonies and cleared forest, floating "-20 tools" and treasury changes.

## Copy fixes

- Story panels lead with the Manual's event lines (new land found, first landfall) and its button words
  LAND HO! and HURRAH!, and the two panels no longer share one text.
- Clearer dialog wording for tools, cleared land, landfall, building, immigrants and AI turns;
  typo fixes ("As you wish, Sire", missing spaces and full stops).
- Nation selection keeps the ticked card in step with the chosen nation after returning from the map.

## Code

New scripts are in `Assets/Scripts/UI/Polish/` (`GameFeel`, `MapHud`, `MenuPolish`, `UnitFeedback`,
`ButtonFeel`, `PanelPop`, `PolishUI`). `GameFeel` installs itself at startup like
`AssignmentPresentation`; no scene or prefab was edited. Small accessors were added:
`GameManager.SelectNextPlayerUnit` is public, `Hex.Discovered`, `Unit.BorderSprite`, and
`CameraController.SnapCamera` / `Shake`. The editor smoke check now snaps the camera before its
raycast because `MoveCamera` glides.

## Verification

All runtime scripts compile with C# 9 against stand-in Unity API stubs (cloud check, no Unity licence).
This pass was not play-tested in the Unity editor; open Map01, enter Play Mode and run
**Colonization > Verify assignment integration** to repeat the real-scene checks.
