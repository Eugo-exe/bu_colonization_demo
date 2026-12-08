# Historical reference and art decisions

Research checked 7 November 2026. The user's requirement is historically accurate design. This file separates what the sources establish from what the artwork interprets.

## 1. Royal dialogue: Philip IV of Spain, 1644

**Documented identity/date:** The Frick Collection identifies Diego Velázquez's *King Philip IV of Spain* as a painting of **1644**. The chosen portrait provides a contemporary visual basis for the King's face, hair, moustache, broad white collar, red-and-silver dress, hat and baton.

- [The Frick Collection — The King at War: Velázquez's Portrait of Philip IV](https://www.frick.org/exhibitions/past/2011/velazquez)
- [The Frick Collection — collection object](https://collections.frick.org/objects/271/king-philip-iv-of-spain)
- [Meadows Museum — Velázquez's King Philip IV of Spain, 1644, on loan from The Frick Collection](https://meadowsmuseumdallas.org/exhibitions/mir-velazquez-king-philip/)
- [Wikimedia Commons — downloaded public-domain reproduction, image record and provenance](https://commons.wikimedia.org/wiki/File:Philip_IV_of_Spain_-_Vel%C3%A1zquez_1644.jpg)

**What is delivered:**

- `characters/king-philip-iv-1644.png` is a newly generated interpretation closely following that portrait, rendered in the project's asset style. It is not itself a historical painting or evidence of an undocumented costume.
- `screens/05-royal-source-portrait-variant.png` uses the actual downloaded painting reproduction, resized into the interface. This is the preferred variant when source fidelity matters more than matching the other cutout portraits.
- `sources/philip-iv-1644.jpg` preserves the downloaded original reproduction at 4860 × 6352.

**Routing rule:** Spain / Philip IV / 1644. The asset does not represent an English or French king, or a sovereign of the Dutch Republic. Other factions and dates require their own ruler research. A single static portrait cannot be historically correct over an entire 1500–1700 campaign.

**Not a historical quotation:** The dispatch on the sample screen is invented neutral UI copy. It is not attributed as a statement actually made by Philip IV. The portrait does not supply evidence for a specific tax announcement or policy.

## 2. Clothing reference, approximately 1600–1650

The Museo del Traje documents a surviving doublet dated around 1630 and explains the contemporary relationship between shirt, doublet, hose and outer garments.

- [Spanish Ministry of Culture, Museo del Traje — Jubón, ca. 1630](https://www.cultura.gob.es/mtraje/en/visita/visita-virtual/tiempos-lejanos/tesoros-pasados/jubon-080289.html)
- [Royal Collection Trust — British School, 17th century, Portrait of an Unknown Knight of the Garter](https://www.rct.uk/collection/420896/portrait-of-an-unknown-knight-of-the-garter)

**Design application:** broad-brimmed felt hats, plain linen collars, layered garments and restrained materials were used as a period direction. The new naval character wears a fictional sea-going outfit rather than a named regulated naval uniform. His chart and dividers communicate his role. The later epaulettes, bicorne, medals and formal navy coat visible in the user's vintage example were not used as costume authority for a 1644 character.

**Project continuity:** Scout, Soldier, Missionary and Fur Trader reference the actual PNGs in this project's `Assets/Textures/AssignmentArtwork/LandUnits`, rather than characters from a different project checkout. Those existing assets establish game identity; they do not independently prove historical accuracy.

**Limits:** the fictional woman's precise social/local dress, every garment seam, buttons, the soldier's detailed gun-lock mechanism and the missionary's precise regional order practice have not been individually authenticated to a named location and year. The images must not be described as expert-certified 100% exact reconstruction. Further specialist review would be needed for that standard.

## 3. Harbor, ship and frontier

Period harbor painting was used for visual context: timber waterfronts, working vessels and gabled merchant buildings.

- [National Gallery of Art — Amsterdam Harbor Scene, c. 1654/1655](https://www.nga.gov/artworks/154215-amsterdam-harbor-scene)
- [Royal Museums Greenwich — A Dutch and an English Ship off a Harbour](https://www.rmg.co.uk/collections/objects/rmgc-object-12224)

**Design application:** the harbor is an invented northern-European merchant waterfront. It is not a reconstruction of a specific Spanish port, and its gabled skyline should not be used as evidence of one. The royal dialogue represents a Spanish faction interaction independently of the generic European market backdrop.

The splash is an edit of the harbor background, adding a wooden sailing vessel. It is a game illustration, not a naval architecture plan or a verified portrait of a named ship. The ship in the loading panel is the existing project Caravel icon. The generic wooded frontier, river and small settlement are fictional scenery without a named geographical or Indigenous identity.

## 4. Source reproduction credit

Diego Velázquez (1599–1660), *King Philip IV of Spain*, 1644, The Frick Collection, New York, accession 1911.1.123. Reproduction downloaded from Wikimedia Commons; its file page marks the underlying work and faithful reproduction as public domain. The generated adaptation is identified separately throughout this package.

## 5. What verification establishes

Image dimension checks, alpha-channel checks, hashes and ZIP checks establish that the asset files meet the exported technical specification. They do not establish historical authenticity, provenance for invented scenes, text truth, or successful Unity runtime integration. Visual review is reported separately in `verification.json`.
