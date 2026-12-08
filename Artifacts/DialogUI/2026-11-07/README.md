# CHARTERED HORIZONS — dialogue and harbor artwork

Ten English interface concepts for the existing colony strategy SeriousGame project. Canvas: **1920 × 1080**. Visual direction: the project's painted Town Panel, walnut framing, parchment, brass, muted green and teal. The proposed game title is **CHARTERED HORIZONS**.

## The ten designs

1. **European Harbor** — expected arrivals, outbound ships, loading ship, six cargo spaces, Recruit / Purchase / Train and the original sixteen goods icons in their original order.
2. **Departure Splash** — an edited version of the same harbor painting with a sailing vessel added.
3. **Scout Report** — the existing Scout identity adapted into a dialogue portrait, with a woodland/river frontier backdrop.
4. **Naval Report** — a new seaman character in period-inspired civilian sea-going dress, with chart and dividers.
5. **The Spanish Crown** — Philip IV of Spain, specifically in 1644, based on the contemporary Velázquez portrait. Includes a second screen using the original painting directly.
6. **Colony News** — a new female colonist with a linen coif, apron, town notice and keys.
7. **Military Council** — the existing Soldier identity adapted into a dialogue portrait.
8. **Mission Report** — the existing Missionary identity adapted into a dialogue portrait.
9. **Trade Report** — the existing Fur Trader adapted into a merchant with ledger and purse.
10. **Main Menu** — New Game / Load Game / Options / Exit over the shared departure scene.

## Files to use

| Folder/file | Contents | Purpose |
| --- | --- | --- |
| `screens/` | Ten 1920 × 1080 primary previews and one royal source-painting variant | Review finished composition; sample text is baked in |
| `backgrounds/` | Three exact 1920 × 1080 paintings | Background Image |
| `characters/` | Seven 768 × 1024 RGBA PNGs | Independent character Image; no text or card |
| `panels/dialog-board-blank.png` | 1390 × 560 RGBA board | Shared blank dialogue panel |
| `panels/menu-board-blank.png` | 650 × 820 RGBA board | Shared blank menu panel |
| `panels/button-*.png` | Two blank 450 × 80 RGBA button surfaces | Button Image, with live text on top |
| `combined-blank/` | Seven 1920 × 1080 RGBA character + board compositions | Alternative single-image artwork with live text/buttons |
| `overlays/` | Ten 1920 × 1080 populated RGBA interface previews | Placement/reference layer; labels are baked in |
| `goods-256/` | Sixteen original 256 × 256 transparent goods | Byte-for-byte copies of the prior assignment |
| `ui-layout.json` | Pixel rectangles, English copy, order and era rules | Placement reference |
| `HISTORICAL-REFERENCES.md` | Sources, decisions and verification limits | Historical review |
| `UNITY-HANDOFF.md` | Layer order and import guidance | Integration reference |
| `imagegen-prompts.json` | Complete generation prompts and reference paths | Art provenance |
| `native/` | Unresized generated artwork | Preserved master sources |
| `sources/philip-iv-1644.jpg` | Contemporary portrait reproduction | Historical visual reference |

`dialog-ui-overview.png` shows all ten designs. `manifest.json` and `verification.json` record dimensions, transparency, original-goods hashes and archive validation.

## Historical scope

The common visual target is approximately **1600–1650**; the previews use **1644**. The Spanish royal portrait is tied to a named person, country and painting date. It must not be substituted for another faction's ruler or used as a timeless King.

New character and landscape illustrations are researched artistic interpretations. They are **not certified 100% historically exact reconstructions**. The source-painting royal variant preserves the actual contemporary portrait rather than relying on a newly generated likeness. See the historical notes for the distinction between documented facts, design choices and unresolved detail.

All notification text, dispatches and choices are illustrative game copy, not historical quotations, decrees, events or final game rules. Figures such as gold and storage status in previews are mock data. No invented market prices are included.

## Project scope

Artwork is delivered separately under `Artifacts/DialogUI/2026-11-07`. No Unity scenes, scripts, data, prefabs, imports or gameplay logic were changed. The Unity layout has not been tested in the running game.
