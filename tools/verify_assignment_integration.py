"""Offline asset-integrity and Editor/player C# compilation checks using the installed Unity SDK."""
from pathlib import Path
import hashlib
import json
import re
import subprocess
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
SDK = Path(r"C:\Program Files\Unity\Hub\Editor\6000.5.6f1\Editor\Data")


def main():
    failures = []
    manifest = json.loads((ROOT / 'docs/assignment-integration-manifest.json').read_text())
    for item in manifest['exports']:
        target = ROOT / item['asset']
        if hashlib.sha256(target.read_bytes()).hexdigest() != item['sha256']:
            failures.append('Changed export bytes: ' + item['asset'])
    for item in manifest.get('generated', []):
        if hashlib.sha256((ROOT / item['asset']).read_bytes()).hexdigest() != item['sha256']:
            failures.append('Changed generated image bytes: ' + item['asset'])
    guids = {}
    for meta in (ROOT / 'Assets').rglob('*.meta'):
        match = re.search(r'^guid: (\w+)', meta.read_text(encoding='utf-8-sig'), re.M)
        if match:
            if match[1] in guids:
                failures.append('Duplicate GUID: ' + str(meta))
            guids[match[1]] = meta
    for folder in ('HexSO', 'LandUnitSO', 'NavalUnitSO', 'FactionSO', 'ProductSO'):
        for data in (ROOT / 'Assets/Scripts' / folder).glob('*.asset'):
            for value in re.findall(r'guid: ([a-f0-9]{32})', data.read_text(encoding='utf-8-sig')):
                if value not in guids:
                    failures.append('Missing reference in ' + str(data))
    land = list((ROOT / 'Assets/Scripts/LandUnitSO').glob('*.asset'))
    if len(land) != 27:
        failures.append('Expected 27 occupations; found ' + str(len(land)))
    scene = (ROOT / 'Assets/Scenes/Map01.unity').read_text(encoding='utf-8-sig')
    atlas = ROOT / 'Assets/Resources/Assignment/Characters/faction-envoys.png.meta'
    if atlas.exists():
        atlas_text = atlas.read_text(encoding='utf-8-sig')
        atlas_guid = re.search(r'^guid: (\w+)', atlas_text, re.M)[1]
        portrait_ids = set()
        for faction in (ROOT / 'Assets/Scripts/FactionSO').glob('*.asset'):
            text = faction.read_text(encoding='utf-8-sig')
            leader = re.search(r'^  leaderSprite: \{fileID: (-?\d+), guid: (\w+)', text, re.M)
            if leader is None or leader[2] != atlas_guid:
                failures.append('Old or missing faction portrait: ' + faction.stem)
            else:
                portrait_ids.add(leader[1])
        if len(portrait_ids) != 13:
            failures.append('Expected 13 distinct faction portraits')
        for name in ('MainMenu', 'SelectNation', 'Map01'):
            saved = (ROOT / 'Assets/Scenes' / (name + '.unity')).read_text(encoding='utf-8-sig')
            if 'Assignment' not in saved:
                failures.append('Assignment presentation absent from saved scene: ' + name)
    for data in land:
        value = re.search(r'^guid: (\w+)', Path(str(data) + '.meta').read_text(), re.M)[1]
        if value not in scene:
            failures.append('Occupation absent from map catalog: ' + data.name)
    prefab = (ROOT / 'Assets/Prefabs/Hex.prefab').read_text(encoding='utf-8-sig')
    if 'PolygonCollider2D:' not in prefab or 'BoxCollider2D:' in prefab:
        failures.append('Hex click collider regression')
    output = ROOT / 'Temp/AssignmentVerification'
    output.mkdir(parents=True, exist_ok=True)
    xml = ET.parse(ROOT / 'Assembly-CSharp.csproj')
    ns = {'m': 'http://schemas.microsoft.com/developer/msbuild/2003'}
    references = [Path(node.text) for node in xml.findall('.//m:HintPath', ns)]
    references = [p if p.is_absolute() else ROOT / p for p in references]
    references += list((ROOT / 'Library/ScriptAssemblies').glob('*.dll'))
    references = [p for p in references if p.exists() and not p.name.startswith('Assembly-CSharp')]
    references = list({str(p.resolve()): p.resolve() for p in references}.values())
    csc = next((SDK / 'DotNetSdk/sdk').glob('*/Roslyn/bincore/csc.dll'))
    for mode in ('Editor', 'Player'):
        refs = [p for p in references if mode == 'Editor' or ('UnityEditor' not in p.name and '.Editor' not in p.name)]
        args = ['-nologo', '-target:library', '-langversion:9', '-nostdlib+', '-warn:4',
                '-out:"' + str(output / (mode + '.dll')) + '"']
        if mode == 'Editor':
            args.append('-define:UNITY_EDITOR;UNITY_EDITOR_WIN;UNITY_6000_0_OR_NEWER;ENABLE_INPUT_SYSTEM')
        args += ['-r:"' + str(p) + '"' for p in refs]
        args += ['"' + str(p) + '"' for p in (ROOT / 'Assets/Scripts').rglob('*.cs')]
        rsp = output / (mode + '.rsp')
        rsp.write_text('\n'.join(args), encoding='utf-8')
        result = subprocess.run([str(SDK / 'NetCoreRuntime/dotnet.exe'), str(csc), '@' + str(rsp)], cwd=ROOT, capture_output=True, text=True)
        (output / (mode + '.log')).write_text(result.stdout + result.stderr, encoding='utf-8')
        print(mode + ' compile: ' + ('PASS' if result.returncode == 0 else 'FAIL'))
        if result.returncode:
            print((result.stdout + result.stderr)[-6500:])
            failures.append(mode + ' compilation failed')
    args = ['-nologo', '-target:library', '-langversion:9', '-nostdlib+',
            '-define:UNITY_EDITOR;UNITY_EDITOR_WIN',
            '-out:"' + str(output / 'EditorChecks.dll') + '"',
            '-r:"' + str(output / 'Editor.dll') + '"']
    args += ['-r:"' + str(p) + '"' for p in references]
    args += ['"' + str(p) + '"' for p in (ROOT / 'Assets/Editor').rglob('*.cs')]
    rsp = output / 'EditorChecks.rsp'
    rsp.write_text('\n'.join(args), encoding='utf-8')
    result = subprocess.run([str(SDK / 'NetCoreRuntime/dotnet.exe'), str(csc), '@' + str(rsp)], cwd=ROOT, capture_output=True, text=True)
    print('Editor checks compile: ' + ('PASS' if result.returncode == 0 else 'FAIL'))
    if result.returncode:
        print((result.stdout + result.stderr)[-4000:])
        failures.append('Editor check compilation failed')
    print('Export hashes: ' + str(len(manifest['exports'])) + ' checked')
    print('Generated image hashes: ' + str(len(manifest.get('generated', []))) + ' checked')
    print('Asset/catalog checks: ' + ('PASS' if not failures else 'FAIL'))
    for failure in failures:
        print(failure)
    return 1 if failures else 0


if __name__ == '__main__':
    raise SystemExit(main())
