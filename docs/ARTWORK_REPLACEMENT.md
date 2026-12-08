# Assignment artwork replacement

The 8 December 2026 presentation update authors the artwork into the saved Unity scenes and UI prefabs. MainMenu's world-space background is replaced by a canvas background; nation-card backgrounds are handled separately so an object named `Background` inside a card cannot be mistaken for the scene backdrop.

| Surface | Artwork and integration |
| --- | --- |
| Main menu | Retained departure-harbor painting, blank parchment menu board and live green/brown buttons |
| Nation selection | Five visible portrait cards with retained faction flags; selecting a card updates a separate commissioner preview |
| Commission and departure | Retained harbor/departure paintings, editable text and the selected faction's commissioner |
| Naval, army, scout, colony, trade and religious dialogs | Retained separate character paintings and blank dialog boards, replacing the lecture's combined character/board mock images |
| Royal and diplomatic dialogs | Faction-specific portraits; the retained Philip IV portrait remains restricted to Spain in 1644 |
| Europe | Retained harbor painting, live port/transit labels, controls and market prices |
| Town | Retained frontier painting, building illustrations, live colonist/port areas and warehouse stock |
| UI purchase/training/drag icons | Assignment land-unit, ship and goods illustrations in saved scenes and UI prefabs |
| Remaining market goods | Silver, horse and trade-goods illustrations reused from the November DialogUI export |

The 13 newly generated portraits are stored in one transparent `faction-envoys.png` atlas and imported as individual named sprites. England, France, Spain, Netherland, Portugal, Sioux, Tupi, Iroquois, Apache, Aztec, Huron, Maya and Inca each have a distinct assigned sprite. They portray fictional game representatives; they are not portraits of named historical rulers or verified reconstructions of historical clothing.

`docs/assignment-integration-manifest.json` records 79 retained PNG exports and the generated atlas with SHA-256 hashes. The original source exports remain in `Artifacts`.

To reapply the scene bindings after a scene overwrite, stop Play Mode and use **Colonization > Apply assignment artwork to saved scenes**. The command refuses unsaved scenes and preserves the open-scene setup. The runtime presentation code also applies the same layout idempotently, while the Field Guide and building-button actions are initialized at runtime.

Run `python tools/verify_assignment_integration.py` for retained/generated image integrity, distinct faction portrait bindings, GUID checks and Editor/Player compilation. **Colonization > Verify assignment integration** additionally checks live gameplay, portrait-card callbacks and scene transitions. Results and reviewed captures are retained under `docs/verification`.
