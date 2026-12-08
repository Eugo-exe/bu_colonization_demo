"""Connect retained assignment exports without changing the lecture's serialized IDs."""
from pathlib import Path
import hashlib
import json
import re
import shutil
import subprocess
import uuid

ROOT = Path(__file__).resolve().parents[1]


def read(path):
    return (ROOT / path).read_text(encoding="utf-8-sig")


def write(path, value):
    target = ROOT / path
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_text(value, encoding="utf-8", newline="\n")


def guid(path):
    return re.search(r"^guid: (\w+)", read(str(path) + ".meta"), re.M)[1]


def sprite(path):
    return "{fileID: 21300000, guid: " + guid(path) + ", type: 3}"


def reference(path, field, image):
    text = read(path)
    text = re.sub(r"^  " + field + r": .*$", "  " + field + ": " + sprite(image), text, flags=re.M)
    write(path, text)


def copy_sprite(source, destination):
    destination = Path(destination)
    target = ROOT / destination
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(ROOT / source, target)
    image_guid = guid(destination) if Path(str(target) + ".meta").exists() else uuid.uuid4().hex
    meta = read("Assets/Textures/AssignmentArtwork/LandUnits/Farmer.png.meta")
    meta = re.sub(r"^guid: \w+", "guid: " + image_guid, meta, flags=re.M)
    meta = re.sub(r"spriteID: \w+", "spriteID: " + hashlib.md5(image_guid.encode()).hexdigest(), meta)
    meta = re.sub(r"spriteMeshType: \d+", "spriteMeshType: 0", meta)
    write(str(destination) + ".meta", meta)
    return str(destination).replace("\\", "/")


def main():
    records = []
    exports = [
        ("Artifacts/BuildingIcons/2026-11-06/icons-512", "Buildings"),
        ("Artifacts/ProductionChains/2026-10-24/goods-256", "Goods"),
        ("Artifacts/ProductionChains/2026-10-24/chains", "Chains"),
        ("Artifacts/ProductionChains/2026-10-24/units-256", "Occupations"),
        ("Artifacts/ProductionChains/2026-10-24/terrain-256", "TerrainStudies"),
        ("Artifacts/DialogUI/2026-11-07/backgrounds", "Backgrounds"),
        ("Artifacts/DialogUI/2026-11-07/characters", "Characters"),
        ("Artifacts/DialogUI/2026-11-07/panels", "Panels"),
    ]
    for source_dir, group in exports:
        for source in sorted((ROOT / source_dir).glob("*.png")):
            dest = copy_sprite(source.relative_to(ROOT), f"Assets/Resources/Assignment/{group}/{source.name}")
            records.append({"source": source.relative_to(ROOT).as_posix(), "asset": dest,
                            "sha256": hashlib.sha256(source.read_bytes()).hexdigest()})
    for original, name in (("08-silver", "silver"), ("09-horse", "horse"), ("14-trade-goods", "trade-goods")):
        source = Path("Artifacts/DialogUI/2026-11-07/goods-256") / (original + ".png")
        destination = copy_sprite(source, "Assets/Resources/Assignment/Goods/" + name + ".png")
        records.append({"source": source.as_posix(), "asset": destination,
                        "sha256": hashlib.sha256((ROOT / source).read_bytes()).hexdigest()})

    terrain_names = ["Ocean", "Grassland", "Prairie", "Savanna", "Plain", "Tundra", "Desert", "Swamp", "Arctic", "Hills", "Mountains"]
    forest_names = {1: "BroadleafForest", 2: "MixedForest", 3: "SavannaWoodland", 4: "TropicalRainforest", 5: "BorealForest", 6: "ScrubForest", 7: "ConiferForest"}
    for i, path in enumerate(sorted((ROOT / "Assets/Scripts/HexSO").glob("*.asset"))):
        data = path.read_text(encoding="utf-8-sig")
        data = re.sub(r"  terrainSprites:.*?(?=  forestSprites:)", "  terrainSprites:\n  - " + sprite(f"Assets/Textures/AssignmentArtwork/Terrain/{terrain_names[i]}.png") + "\n", data, flags=re.S)
        forest = "  forestSprites: []\n" if i not in forest_names else "  forestSprites:\n  - " + sprite(f"Assets/Textures/AssignmentArtwork/Forest/{forest_names[i]}.png") + "\n"
        data = re.sub(r"  forestSprites:.*?(?=  resourceYield:)", forest, data, flags=re.S)
        write(path.relative_to(ROOT), data)

    for path in (ROOT / "Assets/Scripts/FactionSO").glob("*.asset"):
        image = f"Assets/Textures/AssignmentArtwork/Flags/{path.stem}.png"
        for field in ("flagIcon", "shieldIcon"):
            reference(path.relative_to(ROOT), field, image)

    naval = ["Caravel", "Merchantman", "Galleon", "Privateer", "Frigate", "ManOfWar"]
    for i, path in enumerate(sorted((ROOT / "Assets/Scripts/NavalUnitSO").glob("*.asset"))):
        reference(path.relative_to(ROOT), "shipIcon", f"Assets/Textures/AssignmentArtwork/NavalUnits/{naval[i]}.png")

    # The faction-selection cards contain direct sprite references rather than FactionData bindings.
    replacements = {}
    for nation in ("England", "France", "Spain", "Netherland", "Portugal"):
        original = subprocess.check_output(["git", "show", f"HEAD:Assets/Scripts/FactionSO/{nation}.asset"], cwd=ROOT, text=True)
        for field in ("flagIcon", "shieldIcon"):
            old_guid = re.search(r"  " + field + r": .*guid: (\w+)", original)[1]
            replacements[old_guid] = guid(f"Assets/Textures/AssignmentArtwork/Flags/{nation}.png")
    for path in ("Assets/Scenes/SelectNation.unity", "Assets/Prefabs/UI/NationCard.prefab"):
        data = read(path)
        for previous, current in replacements.items():
            data = data.replace(previous, current)
        write(path, data)

    land = [
        ("FreeColonists", "FreeColonist"), ("VeteranSoldiers", "Soldier"),
        ("HardyPioneers", "HardyPioneer"), ("PlainIndians", "PlainIndians"),
        ("TropicalIndians", "TropicalIndians"), ("SeasonedScouts", "Scout"),
        ("Farmers", "Farmer"), ("Fishermen", "Fisherman"),
        ("Lumberjacks", "Lumberjack"), ("Carpenters", "Carpenter"),
        ("OreMiners", "OreMiner"), ("Blacksmiths", "Blacksmith"),
        ("SugarPlanters", "sugar-planter"), ("TobaccoPlanters", "tobacco-planter"),
        ("CottonPlanters", "CottonPlanter"), ("FurTrappers", "FurTrapper"),
        ("SilverMiners", "OreMiner"), ("Ranchers", "Farmer"),
        ("RumDistillers", "rum-distiller"), ("Tobacconists", "tobacconist"),
        ("CottonWeavers", "CottonWeaver"), ("FurTraders", "FurTrader"),
        ("Missionaries", "Missionary"), ("FirebrandPreachers", "Missionary"),
        ("Statesmen", "Statesman"), ("Gunsmiths", "Gunsmith"),
        ("PettyCriminals", "Criminal"),
    ]
    template = read("Assets/Scripts/LandUnitSO/006_Farmers.asset")
    land_refs = []
    for i, (name, icon) in enumerate(land):
        path = f"Assets/Scripts/LandUnitSO/{i:03}_{name}.asset"
        if not (ROOT / path).exists():
            data = re.sub(r"  m_Name: .*", "  m_Name: " + Path(path).stem, template)
            data = re.sub(r"  unitName: .*", "  unitName: " + re.sub(r"(?<=[a-z])(?=[A-Z])", " ", name), data)
            data = re.sub(r"  landUnitType: \d+", "  landUnitType: " + str(i), data)
            write(path, data)
            write(path + ".meta", "fileFormatVersion: 2\nguid: " + uuid.uuid4().hex + "\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
        image = f"Assets/Textures/AssignmentArtwork/LandUnits/{icon}.png"
        if not (ROOT / image).exists():
            image = f"Assets/Resources/Assignment/Occupations/{icon}.png"
        reference(path, "unitIcon", image)
        land_refs.append("  - {fileID: 11400000, guid: " + guid(path) + ", type: 2}")
    scene = read("Assets/Scenes/Map01.unity")
    scene = re.sub(r"  landUnitData:\n(?:  - .*\n)+", "  landUnitData:\n" + "\n".join(land_refs) + "\n", scene)
    write("Assets/Scenes/Map01.unity", scene)

    goods = {0: "food", 1: "sugar", 2: "tobacco", 3: "cotton", 4: "furs", 5: "lumber", 6: "iron-ore", 7: "silver", 8: "horse", 9: "rum", 10: "cigar", 11: "clothes", 12: "coat", 13: "trade-goods", 14: "tools", 15: "musket"}
    for i, path in enumerate(sorted((ROOT / "Assets/Scripts/ProductSO").glob("*.asset"))):
        if i not in goods:
            continue
        images = [sprite(f"Assets/Resources/Assignment/Goods/{goods[i]}.png")]
        if i == 0:
            images.append(sprite("Assets/Resources/Assignment/Goods/fish.png"))
        data = path.read_text(encoding="utf-8-sig")
        data = re.sub(r"  icons:\n(?:  - .*\n)+", "  icons:\n" + "".join("  - " + img + "\n" for img in images), data)
        write(path.relative_to(ROOT), data)

    # Restore the complete hit area, leaving the current prefab hierarchy intact.
    current = read("Assets/Prefabs/Hex.prefab")
    old = subprocess.check_output(["git", "show", "b0e416b:Assets/Prefabs/Hex.prefab"], cwd=ROOT, text=True)
    polygon = re.search(r"--- !u!60 &\d+\nPolygonCollider2D:.*?(?=--- !u!)", old, re.S)[0]
    current = re.sub(r"--- !u!61 &\d+\nBoxCollider2D:.*?(?=--- !u!)", polygon, current, flags=re.S)
    current = current.replace("component: {fileID: 4732677179946324956}", "component: {fileID: 8630050451266501893}")
    write("Assets/Prefabs/Hex.prefab", current)

    # Reuse the previously verified overlay without its removed help HUD.
    overlay = subprocess.check_output(["git", "show", "b0e416b:Assets/Scripts/UI/UIManager.MovementOverlay.cs"], cwd=ROOT, text=True)
    overlay = overlay.replace("|| townPanel.activeSelf)", "|| !gm.CanIssueMapOrders)")
    write("Assets/Scripts/UI/UIManager.MovementOverlay.cs", overlay)
    write("Assets/Scripts/UI/UIManager.MovementOverlay.cs.meta", "fileFormatVersion: 2\nguid: 685dbd8d3b8148fba5163dbb11b84ddc\n")

    manifest = json.loads(read("Packages/manifest.json"))
    manifest["dependencies"]["com.coplaydev.unity-mcp"] = "https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.0.0"
    write("Packages/manifest.json", json.dumps(manifest, indent=2) + "\n")
    existing_manifest = json.loads(read("docs/assignment-integration-manifest.json")) if (ROOT / "docs/assignment-integration-manifest.json").exists() else {}
    write("docs/assignment-integration-manifest.json", json.dumps({"exports": records, "generated": existing_manifest.get("generated", []), "landCatalogCount": len(land), "notes": "Lecture enum IDs retained. Silver miners, ranchers and firebrand preachers reuse the closest retained occupation illustration. Food/fish share resource 0. Processing diagrams describe chains, not additional production rates."}, indent=2) + "\n")
    foundation = json.loads(read("asset-manifest.json"))
    foundation["scope"] = f"57 retained foundation images plus {len(records)} exported assignment sprites and a 13-portrait generated atlas; lecture IDs 0-26 are preserved. Artwork is authored into saved scenes, UI prefabs and Map01 catalogs."
    foundation["runtimeData"]["landSO"] = len(land)
    foundation["runtimeData"]["landEnumEntries"] = len(land)
    foundation["integrationManifest"] = "docs/assignment-integration-manifest.json"
    write("asset-manifest.json", json.dumps(foundation, indent=2, ensure_ascii=False) + "\n")
    print(f"Connected {len(records)} exported sprites, 11 terrain, 7 forests, 13 faction emblems, 6 ships and {len(land)} occupations.")


if __name__ == "__main__":
    main()
