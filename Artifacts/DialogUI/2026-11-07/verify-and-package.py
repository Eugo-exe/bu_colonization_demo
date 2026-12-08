"""Read-only image inspection, file hashing and ZIP packaging. No image editing."""
from pathlib import Path
from PIL import Image
import hashlib
import json
import zipfile

ROOT = Path(__file__).resolve().parent
GOODS = Path(r'C:\Users\ADMIN\.codex\visualizations\2026\10\24\01a16d97-2b22-7011-91cc-5a0ce79c9a63\resource-icons\256')
ARCHIVE = ROOT / 'charted-horizons-dialog-ui.zip'
LAYOUT = json.loads((ROOT / 'ui-layout.json').read_text(encoding='utf-8-sig'))

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def inspect(path):
    with Image.open(path) as im:
        result = {'width': im.width, 'height': im.height, 'mode': im.mode}
        if im.mode == 'RGBA':
            a = im.getchannel('A')
            result.update(alpha_range=a.getextrema(), alpha_bbox=a.getbbox(),
                          corner_alpha=[a.getpixel(p) for p in [(0, 0), (im.width-1, 0),
                                                               (0, im.height-1), (im.width-1, im.height-1)]])
    with Image.open(path) as im:
        im.verify()
    return result

expected_screens = ['01-europe-harbor', '02-departure-splash'] + [d['id'] for d in LAYOUT['dialogs']] + ['10-main-menu']
assert len(expected_screens) == 10
for stem in expected_screens + ['05-royal-source-portrait-variant']:
    info = inspect(ROOT / 'screens' / f'{stem}.png')
    assert (info['width'], info['height']) == (1920, 1080), stem
    assert tuple(info['alpha_range']) == (255, 255), stem

for stem in LAYOUT['characterIds']:
    info = inspect(ROOT / 'characters' / f'{stem}.png')
    assert (info['width'], info['height']) == (768, 1024), stem
    assert info['mode'] == 'RGBA' and tuple(info['alpha_range']) == (0, 255), stem
    assert info['corner_alpha'] == [0, 0, 0, 0], stem
    bb = info['alpha_bbox']
    assert bb and bb[0] > 0 and bb[1] > 0 and bb[2] < 768 and bb[3] < 1024, stem

for d in LAYOUT['dialogs']:
    info = inspect(ROOT / 'combined-blank' / f"{d['id']}.png")
    assert (info['width'], info['height']) == (1920, 1080)
    assert info['corner_alpha'] == [0, 0, 0, 0]

for f in (ROOT / 'backgrounds').glob('*.png'):
    info = inspect(f)
    assert (info['width'], info['height']) == (1920, 1080)
    assert tuple(info['alpha_range']) == (255, 255)

for f in (ROOT / 'panels').glob('*.png'):
    info = inspect(f)
    assert info['mode'] == 'RGBA' and tuple(info['alpha_range']) == (0, 255), f.name
    assert info['corner_alpha'] == [0, 0, 0, 0], f.name

goods_matches = []
for item in LAYOUT['goods']:
    target = ROOT / 'goods-256' / f"{item['id']}.png"
    original = GOODS / target.name
    assert sha(original) == sha(target), target.name
    info = inspect(target)
    assert (info['width'], info['height']) == (256, 256)
    goods_matches.append({'name': target.name, 'sha256': sha(target), 'original_identical': True})

assert len(list((ROOT / 'native').glob('*.png'))) == 11
assert len(list((ROOT / 'characters').glob('*.png'))) == 7
assert len(list((ROOT / 'overlays').glob('*.png'))) == 10
assert len(list((ROOT / 'goods-256').glob('*.png'))) == 16
assert len(list((ROOT / 'backgrounds').glob('*.png'))) == 3
assert len(list((ROOT / 'screens').glob('*.png'))) == 11

excluded = {'manifest.json', 'verification.json', ARCHIVE.name, ARCHIVE.name + '.sha256'}
payload = sorted(p for p in ROOT.rglob('*') if p.is_file() and p.name not in excluded and '__pycache__' not in p.parts)
records = []
for p in payload:
    entry = {'path': p.relative_to(ROOT).as_posix(), 'bytes': p.stat().st_size, 'sha256': sha(p)}
    if p.suffix.lower() in {'.png', '.jpg'}:
        entry['image'] = inspect(p)
    records.append(entry)

manifest = {
    'title': LAYOUT['title'], 'canvas': LAYOUT['canvas'],
    'primary_screens': expected_screens, 'additional_screen': '05-royal-source-portrait-variant',
    'character_count': 7, 'original_goods_count': 16, 'goods_hash_checks': goods_matches,
    'files': records,
}
(ROOT / 'manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf-8')
verification = {
    'date': '2026-11-07', 'image_file_checks': 'passed',
    'primary_screens': 10, 'additional_royal_source_variant': 1,
    'screen_size': [1920, 1080], 'character_count': 7, 'character_size': [768, 1024],
    'character_alpha_and_margins': 'passed', 'blank_dialogue_composites': 7,
    'background_count': 3, 'original_goods_byte_identical': 16,
    'visual_review': {
        'ten_screen_overview': 'reviewed for composition, character placement, shared style, and basic legibility',
        'full_resolution_screens_reviewed': ['01-europe-harbor', '03-scout-dialog', '10-main-menu', '05-royal-source-portrait-variant'],
        'generated_native_art': 'all eleven native images viewed',
        'text_bounds': 'builder measured each label against its rectangle and passed',
    },
    'historical_certification': 'not certified 100 percent; see HISTORICAL-REFERENCES.md',
    'unity_runtime_tested': False,
    'archive': {'name': ARCHIVE.name, 'entries': len(payload)+2, 'crc': 'pending'},
}

def write_verification():
    (ROOT / 'verification.json').write_text(json.dumps(verification, indent=2), encoding='utf-8')

def archive_and_check():
    files = payload + [ROOT / 'manifest.json', ROOT / 'verification.json']
    with zipfile.ZipFile(ARCHIVE, 'w', compression=zipfile.ZIP_DEFLATED, compresslevel=6) as z:
        for p in files:
            z.write(p, p.relative_to(ROOT).as_posix())
    with zipfile.ZipFile(ARCHIVE) as z:
        assert z.testzip() is None
        assert len(z.namelist()) == len(files)
        for p in files:
            assert hashlib.sha256(z.read(p.relative_to(ROOT).as_posix())).hexdigest() == sha(p)

write_verification()
archive_and_check()
verification['archive']['crc'] = 'passed'
verification['archive']['all_entries_equal_source_files'] = True
write_verification()
archive_and_check()
digest = sha(ARCHIVE)
(ROOT / (ARCHIVE.name + '.sha256')).write_text(f'{digest}  {ARCHIVE.name}\n', encoding='ascii')
print(json.dumps({'screens': 10, 'royal_variant': 1, 'characters': 7, 'goods_identical': 16,
                  'archive_entries': verification['archive']['entries'], 'archive_bytes': ARCHIVE.stat().st_size,
                  'archive_sha256': digest, 'result': 'passed'}))
