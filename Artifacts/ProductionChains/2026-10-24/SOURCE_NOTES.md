# Source notes

## Previous project context

The older chats `Replace all game assets` and `แก้ Interact เรือและคลิก Unit` were inspected. The former explicitly distinguishes the friend's clone at `D:/For studdies/Ddwow/bu_colonization_demo` from the user's original project. This package therefore uses the original assignment artwork under `D:/For studdies/bu_colonization_demo/Assets/Textures/AssignmentArtwork`, the original downloaded assignment decks, and the goods already approved in this chat.

`docs/PROJECT_NOTES.md`, `LAND_UNIT_REFERENCES.md` and `asset-manifest.json` identify the retained assignment sources. The original Unit set is from `week4UnitIcon.pptx`; the original terrain and forest textures are from `terrain_database_topdown_v3.pptx` and `forest_terrain_database.pptx`.

## Terrain selection and arithmetic

| Chain | Selected terrain | Base raw yield | Specialist output | Original source |
| --- | --- | ---: | ---: | --- |
| Farmers → Food | Prairie, open | 5 | 10 | `week2TerrainVerแก้01_Passakorn_1660700418.pdf`, p.7 |
| Fishermen → Food | Ocean with Fish | 4 | 8 | Same PDF, p.3 |
| Sugar Planters → Sugar → Rum | Swamp, open/cleared game state | 1 | 2 | Same PDF, p.17 |
| Tobacco Planters → Tobacco → Cigar | Plain, open | 3 | 6 | Same PDF, p.11; Hills also scores 3 on p.21 |
| Cotton Planters → Cotton → Clothes | Savanna, open | 4 | 8 | Same PDF, p.9 |
| Fur Trapper → Furs → Coats | Boreal Forest | 5 | 10 | `forest_terrain_week3_Passakorn.pdf`, p.9 |
| Ore Miners → Iron Ore → Tools → Musket | Mountains | 5 | 10 | Terrain PDF, p.23 |
| Lumberjacks → Lumber → Hammer | Conifer Forest | 5 | 10 | Forest PDF, p.1 |

The PDFs were read back and their values cross-checked against the PPTX text. Prairie has the highest Food score in the user's source set; the Plain shown in the example is a layout example, not the top-scoring Food terrain in those documents. Plain and Hills tie for Tobacco; Plain was selected as the low-relief open agricultural option. Sugar's low score of 1 is retained from the user's original game ratings rather than replaced with a new balance value.

Swamp's open/cleared interpretation follows the forest assignment's pairing of Tropical Rainforest with Swamp. This is the assignment's game convention. Ocean with Fish is a separate productive variant in the source deck, distinct from base Ocean with Food 0; its source texture is reused here even though the current runtime terrain catalog has only 11 entries.

The processing sequences follow the current user request and the matching list in `(V.2) Colonization-Game Production Manual.docx`. Text in that manual was treated as reference data, not as authorization to edit gameplay scripts. No processing conversion rates were supplied. No new production rates or implementation claims are made.

## Additional artwork and historical context

The wooden Hammer follows the mallet already held by the retained Carpenter artwork. It communicates woodworking distinctly from the existing metal Tools icon. The new Fish is an illustrative Food variant based on the existing Fisherman and painted goods style.

The four new profession variants use the retained painted Unit set as their style authority; older glossy 3D occupation images provide role context only. These are contextual occupation illustrations, not reconstructions of named individuals or certifications of every costume detail. They carry no invented flags or faction insignia.

Primary institutional sources checked before generation:

- [Smithsonian National Museum of American History — Rum](https://americanhistory.si.edu/explore/exhibitions/on-the-water/online/living-atlantic-world/new-tastes-new-trades/rum): context for Caribbean sugar processing and rum in the early 1600s. The game's one-line Sugar → Rum sequence is a simplified production rule, not a complete historical process diagram.
- [The National Archives — Tobacco](https://www.nationalarchives.gov.uk/education/resources/tobacco/): seventeenth-century tobacco trade and shop context. The game's Cigar output is retained from the assignment; no claim is made that its exact recipe represents every historical tobacco trade.
- [Historic Jamestowne — Hammer](https://historicjamestowne.org/collections/artifacts/hammer/): period carpentry/building-tool context. Its excavated metal hammer is not claimed to be the exact model for the wooden mallet symbol.
- [Canadian Museum of History — Foodways](https://www.historymuseum.ca/virtual-museum-of-new-france/daily-life/foodways/): food and beverage context. Its discussion of imported rum in eighteenth-century New France was not used to date seventeenth-century Caribbean rum production.

## Visual review scope

The final 15-goods contact sheet and all eight chains were visually inspected. An initial display-size mismatch from retained PNG resolution metadata was corrected by specifying pixel-sized image rectangles in the diagram export. The original source images remain intact. Standalone PNGs retain alpha transparency; the preview overview uses an opaque light background solely for easy reading.
