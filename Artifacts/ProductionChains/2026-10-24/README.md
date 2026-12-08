# Goods icons and eight production chains

## Deliverables

- `goods-256/`: 15 transparent PNGs, exactly 256 × 256. This is 14 distinct goods concepts plus a Fish illustration for the existing Food resource; it does not introduce a separate Fish gameplay resource.
- `chains/`: eight transparent PNG production diagrams. Every node is displayed in a 256 × 256 image area; each diagram is wider to keep the complete production chain readable.
- `units-256/`: 15 transparent occupation sprites used by the diagrams. Eleven original AssignmentArtwork files are reused byte-for-byte; four matching occupation variants were made for Sugar Planter, Tobacco Planter, Rum Distiller and Tobacconist.
- `terrain-256/`: eight transparent hex icons using the original terrain/forest PPTX textures and the existing project's hex alpha footprint.
- `generated-originals/`: high-resolution originals for the two new goods and four matching occupation variants.
- `goods-preview.png`: goods contact sheet; its dark review background and labels are not part of individual icons.
- `production-chains-overview.png`: all eight chains on a light review background.
- `production-data.json`: labels, sequence, raw-yield arithmetic and source page for each chain.
- `asset-manifest.json`: exact sizes, transparency checks, source mapping and SHA-256 values.
- `generated-sources.json`: actual built-in Image Gen prompts and reference paths for the six new images.
- [Source notes](SOURCE_NOTES.md): source choices, values and historical reference scope.

## Reuse and naming

Thirteen 256px goods files are byte-identical to the preceding resource-icon assignment. The additional goods are `fish.png` and `hammer.png`. The existing folded Cloth illustration is retained as `clothes.png` to match this assignment's wording. The existing Ore resource is labeled Iron Ore. Hammer is a separate wooden carpenter's mallet; Tools retains the existing metalworking tool icon.

All image labels are English. Individual icons contain no embedded words or quantity counters. Existing Unity code, data assets, scenes and production rules were not changed; this delivery is an artwork package.

## Quantity rules

The specialist multiplier applies to the raw terrain yield once. The assignment does not give numeric conversion ratios for processing, so the final goods are named without invented numerical rates. For example, the Ore chain shows `5 × 2 = 10` at Iron Ore, followed by Blacksmith → Tools → Gunsmiths → Musket. It does not assert ten Tools or ten Muskets.

The raw-yield values come from the previous terrain/forest assignment documents, not from a running production system. Forest values are the proposed ratings in the original forest assignment. The current checkout's HexData `resourceYield` entries are empty.

## Verification

All 38 individual icon files were reopened and checked for exactly 256 × 256 dimensions, transparent pixels and visible opaque content. All eight raw-yield equations were checked. Original-file hashes were compared for the 13 reused goods and 11 reused units. The complete goods sheet and all eight chains were visually reviewed; labels are clear of artwork. The final ZIP was reopened and every included file compared to its source hash.
