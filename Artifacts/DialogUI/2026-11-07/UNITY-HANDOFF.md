# Unity artwork handoff

This package contains artwork and placement references. It does not add a Unity scene or functional menu.

## Canvas

Use a Screen Space Canvas with a Canvas Scaler set to **Scale With Screen Size**, reference resolution **1920 × 1080**, Match approximately **0.5**. Maintain the 16:9 composition. Keep decisions within the safe area on different displays.

Import transparent artwork as **Sprite (2D and UI)**, Single, alpha from input and Alpha Is Transparency. Use sRGB, Full Rect mesh, and a max texture size that preserves the exported dimensions. Disable Raycast Target on decorative Images. Keep text and interactive hit areas as live Unity UI elements.

## Dialogues 03–09: separate layers

Create this hierarchy in the indicated draw order:

1. `Background` — Image, full screen, one of the three background paintings.
2. `Dim` — full-screen Image with a dark translucent color; the preview uses alpha 152/255.
3. `DialogBoard` — Image using `panels/dialog-board-blank.png`.
4. `Character` — **a separate Image object** using the matching file in `characters/`.
5. `Title`, `Subtitle`, `Body`, `Note` — live TextMeshPro UI text.
6. `PrimaryChoice`, `SecondaryChoice` — live Buttons using the supplied blank button surfaces, with text children and game-specific actions.

The board is drawn before the character so the character can overlap its left edge. Text starts far enough right to avoid the character's gesture and silhouette. Do not put a populated overlay on top of duplicate live text.

### Rectangles at the reference resolution

Coordinates below use a **top-left origin**. For top-left Unity anchors and pivot, set `anchoredPosition = (x, -y)` and `sizeDelta = (width, height)`.

| Object | x | y | Width | Height |
| --- | ---: | ---: | ---: | ---: |
| DialogBoard | 470 | 420 | 1390 | 560 |
| Character | 38 | 48 | 720 | 960 |
| Title | 800 | 451 | 1010 | 52 |
| Subtitle | 802 | 500 | 995 | 25 |
| Body | 800 | 577 | 980 | 158 |
| Note | 820 | 762 | 970 | 41 |
| PrimaryChoice | 800 | 851 | 450 | 80 |
| SecondaryChoice | 1280 | 851 | 450 | 80 |

Use Preserve Aspect for character Images. Character source canvases are 768 × 1024; their transparent margins are intentional. At the reference size, the preview uses 36 px serif titles, 31 px serif body text and 27 px button labels. Supply fonts that support the final localization; the artwork contains no mandatory embedded typeface.

### Single-image artwork alternative

Each file in `combined-blank/` combines only the matching character and blank board on a transparent 1920 × 1080 canvas. This can replace `DialogBoard` and `Character` with one full-screen Image; keep live text and Buttons on top. The `screens/` files contain baked demonstration copy and backgrounds, and are for review.

## Harbor 01

The six cargo spaces are layout placeholders. Use the 16 copied icons in `goods-256/` in the original order listed in `ui-layout.json`. Add actual stock, buy/sell prices, ship states and cargo contents as live elements. The illustration does not invent market prices or implement transaction logic. Recruit, Purchase, Train and Close each need a real Button object if the panel becomes functional.

## Splash 02 and Main Menu 10

Both use the same departure background. Use the blank menu board at top-left rectangle (1180, 135, 650, 820) and blank buttons with live labels when integrating the menu. Keep the actual game title as editable text. The supplied populated overlays allow direct visual comparison with the intended composition.

## Historical routing

The royal character is specifically **Philip IV of Spain in 1644**. Choose the correct faction/year before showing this art; the JSON contains this rule as metadata only. It is not implemented in the current project. Use the source-painting variant when a source-faithful historical portrait is needed.

## Integration status

Exports are checked as image files. No Unity import, scene layout, pointer interaction, font substitution, scaling on other aspect ratios or Play Mode checks have been performed as part of this artwork-only delivery.
