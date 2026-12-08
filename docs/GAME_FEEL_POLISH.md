# Game feel, UI and onboarding polish

Presentation-only pass on top of the Manual's systems. Turn order, movement costs, yields, prices,
combat, diplomacy, Europe trade, recruitment and every event dialog work exactly as the Manual
describes. The new code reads game state and calls the same public methods as the keyboard keys.

## What a new player now sees on the map

| Element | What it does |
| --- | --- |
| Top bar | Nation and flag, year and turn, animated treasury, turn status, Europe (E) and sound toggle |
| Next step panel | Five-step guide that follows the Manual's opening: sail west, go ashore, found a colony, put colonists to work, trade with Europe. Each step ticks off by itself and shows a live hint for the current situation. Collapsible. |
| World pointer | Animated arrow with a labelled pill: "Sail west" at the hex west of the ship, "Press Tab, then land here" on the nearest shore, "Click to open colony" on the first colony |
| Unit card | Portrait, status, move pips, strength, tools, hold space, terrain, a one-line hint, and buttons for Next unit (Tab), Clear forest (P), Build colony (B), Open colony (Enter). Hidden while the selected colonist is working in a colony. |
| End turn button | Backspace equivalent; glows when every unit has used its moves (passengers count once their ship is beside land) |
| Hex tooltip | Terrain, forest, move cost, owner, foreign units, and whether a right-click will move, attack or why it can't |
| Rejected orders | Floating reason at the hex, such as "Needs 3 moves" or "Ships stay at sea" |
| Colony and Europe | Colony: a short how-to in the empty column under the colony map. Europe: one line above the goods row for buying, selling and sailing. |

The move grid and highlights are drawn with IMGUI, which always renders above uGUI, so
`UIManager.MovementOverlay` clips its lines and fills around the HUD panels, toasts, floating text
and the FIELD GUIDE button, and shows no hover outline while the pointer is on the HUD.

## Juice

- Synthesized sound effects (no audio files): clicks, hover, selection, sailing, steps, chopping,
  coins, turn bell, colony fanfare, discovery, dialog paper, combat drum. SOUND ON/OFF is remembered.
- Camera glides to on-screen targets, follows the moving unit, eases zoom and shakes for combat and
  new colonies. Off-screen jumps still cut instantly.
- Ships sway, walkers hop while moving, units squash on arrival, the selected unit's border breathes,
  legal-move highlights pulse gently.
- Buttons lift on hover and squash on press; dialogs and story panels pop in; scenes fade in.
- Turn banner, toasts for founded colonies and cleared forest, floating "-20 tools" and treasury changes.
  A finished Next Step is announced once the map is back in view, and trades made in Europe roll the
  treasury and show one net change after the Europe screen closes.

## Copy fixes

- Story panels lead with the Manual's event lines ("Sir, we have found a new land!", "Land on the New
  World for the first time!") and its button words LAND HO! and HURRAH!, and the two panels no longer
  share one text. The commission panels read CONTINUE, CONTINUE and SET SAIL.
- Clearer dialog wording for tools, cleared land, landfall, building, immigrants and AI turns;
  typo fixes ("As you wish, Sire", missing spaces and full stops).
- Nation selection shows exactly one ticked card, the nation in `Settings.playerNationId`, also after
  returning from the menu. BACK returns to the title screen (the lecture scene left it without a handler).

## Code

New scripts are in `Assets/Scripts/UI/Polish/` (`GameFeel`, `MapHud`, `MenuPolish`, `UnitFeedback`,
`ButtonFeel`, `PanelPop`, `PolishUI`). `GameFeel` installs itself at startup like
`AssignmentPresentation`; no scene or prefab was edited. Small accessors were added:
`GameManager.SelectNextPlayerUnit` is public, `Hex.Discovered`, `Unit.BorderSprite`, and
`CameraController.SnapCamera` / `Shake`. The editor smoke check now snaps the camera before its
raycast because `MoveCamera` glides. `MapHud.CollectOverlayOccluders` hands the HUD's screen areas to
the movement overlay.

## Verification

Run on 2026-12-08 in Unity 6000.5.6f1, driven through MCP for Unity (no screen control).

- **Compile.** Forced clean rebuild of `Assembly-CSharp` and `Assembly-CSharp-Editor`: `csc` exit 0, no
  errors or warnings from `Assets/Scripts`. None of the suspected API mismatches (`Sprite.Create` with a
  border, `GetRenderedValues`, `TextWrappingModes`, `FindObjectsByType`) failed. TMP's `<mark>` tag
  did render, but over the glyphs, which dimmed the text; see the fixes below.
- **Smoke check.** **Colonization > Verify assignment integration**: 33/33 passed and `failed` empty,
  before the fixes and again after the last change (report `2026-12-08T12:00:24Z`).
- **Play-test.** Full run from MainMenu with mouse and keyboard input queued through the Input System,
  Game view fixed at 1920x1080 plus 1920x1200 (16:10), screenshots with `ScreenCapture`:
  - Menus: scene fade-in, new subtitle and footer, hover lift and press squash with sounds, hint pill
    between the header and the cards, one ticked card with a gold glow that follows the click, BACK to
    the title and NEW VOYAGE again keeps France, story panels read CONTINUE, CONTINUE, SET SAIL.
  - Map start: the King dialog pops in over the HUD and its blocker takes clicks aimed at END TURN
    (turn unchanged). After it closes: top bar, Next Step 1/5, SAIL WEST pointer, unit card, END TURN
    and controls strip, with nothing over the FIELD GUIDE button. Layout also checked at 16:10.
  - Sailing: right-click moves one hex, the camera glides after the ship, Sail sound, move pips drop.
    A right-click two hexes away floats "One hex at a time" in red with the error sound. A 0.35 s
    hover shows the tooltip ("Ocean, Move cost 1, Right-click to move here").
  - Turns: out of moves, END TURN glows; with passengers able to land it does not. Ending the turn
    shows OTHER NATIONS MOVING and PLEASE WAIT, the AI moves (about 13 s), then the YEAR banner
    ("Your turn - 3 units ready").
  - Landfall: LAND HO! panel with the Manual line and its LAND HO! button, then the Scout dialog, then
    "Done: Find the New World". The step 2 pointer lands on a shore hex; Tab picks a passenger; a
    right-click on land opens the first-landfall panel (Manual line, HURRAH!) and then the Colony dialog.
  - Pioneers: BUILD COLONY on forest and the B key show the same dialog; CLEAR FOREST spends 20 tools
    with a "-20 tools" float and the forest is cleared after the turn; BUILD COLONY spends 20 tools and
    the colony is founded at the end of the turn with the fanfare and toast; Next Step moves to 4/5.
  - Colony: opens by left-click on the colony and by OPEN COLONY; the HUD hides; the hint covers
    nothing; dragging a colonist onto a tile opens the produce chooser and step 4 completes.
  - Europe (E): the hint fits above the goods row. With the ship moved to port through the game's own
    `AllowToGoToEurope` and arrival methods, buying 100 tools (1,000 to 700) plays the spend sound and
    the Manual's price-change notice, selling plays the coin sound, and after closing the treasury
    rolls from 1,000 to 700 with a "-300" float.
  - F1 opens the Field Guide and hides the HUD, Esc closes it, G toggles the grid. SOUND ON/OFF flips,
    is saved in `colonization.sfxMuted` and was still off in the next Play session.
  - Console: no errors or warnings from the project in any run. The only entries were MCP for Unity
    bridge messages during domain reloads.
- **Not covered.** Real hardware input; sound was checked by which effects fired, not by ear; the
  sea voyage to Europe (the game's transit methods were called instead); combat, the warning before
  attacking a faction at peace and AI diplomacy were not reached in the three-turn run.

### Fixed after the play-test

| Problem seen | Fix |
| --- | --- |
| Story panel buttons had no label (CONTINUE, SET SAIL, LAND HO!, HURRAH!) | `AssignmentPresentation.Artwork`: the caption cleanup looked for a parent Button without including inactive objects, so it hid the button's own label on the still-hidden panels |
| Floating reasons, "-20 tools" and the pointer label looked dim | TMP's `<mark>` draws over the text; replaced by a dark pill behind it (`PolishUI.PillText`) |
| Grid lines, hover outlines and move highlights drew on top of the HUD, tooltip and banner | Overlay clips lines and fills around HUD areas and skips the hover outline over the HUD |
| SAIL WEST label sat on the ship | Label rides above the arrow, which now points at the west hex itself |
| Cards looked brown and the tooltip murky | Card edge is a 2 px outline instead of a gold sheet under the fill |
| Unit card hint overlapped the portrait | Smaller portrait disc |
| Unit card kept showing a colonist put to work, with "Right-click a green hex" | Card hides for units that are not on the map |
| Clear forest / Build colony shown, disabled, inside a colony | Hidden there |
| END TURN said "All units have moved" while passengers could land | Passengers count once their ship is beside land; colonists waiting in Europe never count |
| "Done" toasts fired behind panels, dialogs and the colony screen | Step changes wait until map orders are possible |
| Treasury had already settled when Europe closed | Counter waits while a screen covers the HUD, then rolls and floats the net change |
| Colony hint covered the food readout (and the ship's hold row) | Moved to the empty column under the colony map |
| Two nation cards ticked and glowing after a click | The cards' ToggleGroup sits on the hidden Scroll View; `MenuPolish` keeps only the `Settings` nation ticked |
| BACK did nothing | Loads MainMenu when the scene gives it no handler |
| Nation glow faint, scene fade lost in the load hitch | Stronger glow; fade advances at most 1/30 s per frame |
| Year banner covered the selected unit; status pill nearly touched the treasury at 16:10 | Banner moved up; calendar and status pill moved left |
