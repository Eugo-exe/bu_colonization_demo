from hashlib import sha256
import json
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile

from PIL import Image


root = Path(__file__).resolve().parent
buildings = json.loads((root / "building-list.json").read_text(encoding="utf-8"))
expected_ids = [building["id"] for building in buildings]
assert len(set(expected_ids)) == len(expected_ids) == 16
assert [int(building_id[:2]) for building_id in expected_ids] == list(range(1, 17))
assert sorted(path.stem for path in (root / "icons-512").glob("*.png")) == expected_ids

entries = []
for building in buildings:
    path = root / "icons-512" / (building["id"] + ".png")
    with Image.open(path) as encoded:
        encoded.verify()
    with Image.open(path) as png:
        assert png.format == "PNG" and png.size == (512, 512), path
        assert png.mode == "RGBA", path
        alpha = png.getchannel("A")
        bins = alpha.histogram()
        transparent_fraction = sum(bins[:9]) / (512 * 512)
        assert 0.15 < transparent_fraction < 0.97, (path, transparent_fraction)
        assert sum(bins[240:]) > 3000, path
        assert all(
            alpha.getpixel(corner) <= 8
            for corner in [(0, 0), (0, 511), (511, 0), (511, 511)]
        ), path
        bounds = alpha.point(lambda value: 255 if value > 32 else 0).getbbox()
        assert bounds and min(bounds[0], bounds[1], 512 - bounds[2], 512 - bounds[3]) >= 3, (path, bounds)
    entries.append(
        {
            "slot": int(building["id"][:2]),
            "name": building["name"],
            "function": building["role"],
            "file": path.relative_to(root).as_posix(),
            "size": [512, 512],
            "sha256": sha256(path.read_bytes()).hexdigest(),
        }
    )

with Image.open(root / "building-icons-preview.png") as preview:
    assert preview.size == (1440, 1280)
    preview.verify()

prompts = json.loads((root / "imagegen-prompts.json").read_text(encoding="utf-8-sig"))
assert [item["id"] for item in prompts["icons"]] == expected_ids
assert all(item["prompt"] for item in prompts["icons"])

manifest = root / "manifest.json"
manifest.write_text(
    json.dumps({"tier": "starter", "icons": entries}, ensure_ascii=False, indent=2) + "\n",
    encoding="utf-8",
)

members = [entry["file"] for entry in entries]
members += ["building-icons-preview.png", "README.md", "manifest.json", "imagegen-prompts.json"]
archive = root / "starter-building-icons-16.zip"
with ZipFile(archive, "w", compression=ZIP_DEFLATED, compresslevel=3) as output:
    for member in members:
        output.write(root / member, member)

with ZipFile(archive) as output:
    assert output.namelist() == members
    assert output.testzip() is None
    assert all(output.read(member) == (root / member).read_bytes() for member in members)

print(json.dumps({"icons": len(entries), "size": [512, 512], "archive_entries": len(members), "bytes": archive.stat().st_size}))
