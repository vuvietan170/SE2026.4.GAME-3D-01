#!/usr/bin/env python3
"""Offline audit for HUS Escape AudioCueId enum, AudioCatalog.asset, and audio GUID references."""
import argparse
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[2]
AUDIO_EXTENSIONS = {'.wav', '.ogg', '.mp3', '.aiff', '.aif', '.flac'}
VALID_CHANNELS = {0, 1, 2}
REQUIRED_NUMERIC_FIELDS = ('volume', 'minPitch', 'maxPitch', 'noiseRadius', 'spatialBlend', 'channel')


def parse_cue_enum(text):
    """Extract {cue_id: cue_name} from the AudioCueId enum definition."""
    block = re.search(r'enum\s+AudioCueId\s*\{([^}]*)\}', text, re.S)
    if not block:
        raise ValueError('AudioCueId enum not found')
    body = re.sub(r'/\*.*?\*/', '', block.group(1), flags=re.S)
    cues = {}
    next_id = 0
    for raw_line in body.splitlines():
        line = re.sub(r'//.*', '', raw_line).strip().rstrip(',').strip()
        if not line:
            continue
        match = re.fullmatch(r'([A-Za-z_][A-Za-z0-9_]*)\s*(?:=\s*(\d+))?', line)
        if not match:
            raise ValueError(f'Cannot parse AudioCueId entry: {raw_line.strip()}')
        name = match.group(1)
        value = int(match.group(2)) if match.group(2) is not None else next_id
        if value in cues:
            raise ValueError(f'Duplicate AudioCueId value {value}: {cues[value]}, {name}')
        cues[value] = name
        next_id = value + 1
    return cues


def parse_catalog_asset(text):
    """Extract m_Script GUID and cue definitions from AudioCatalog.asset YAML."""
    script_match = re.search(
        r'^\s*m_Script:\s*\{[^}]*guid:\s*([0-9a-f]{32})[^}]*\}', text, re.M
    )
    script_guid = script_match.group(1) if script_match else None

    entries = []
    cues_section = re.search(r'^\s*cues:\s*$', text, re.M)
    if not cues_section:
        return script_guid, entries

    current = None
    in_clips = False
    for line in text[cues_section.end():].splitlines():
        if re.match(r'^([A-Za-z_]|---)', line):
            break
        cue_start = re.match(r'^\s*-\s*cue:\s*(-?\d+)\s*$', line)
        if cue_start:
            current = {'cue': int(cue_start.group(1)), 'clips': []}
            entries.append(current)
            in_clips = False
            continue
        if current is None:
            continue
        if re.match(r'^\s*clips:\s*\[\s*\]\s*$', line):
            current['clips'] = []
            in_clips = False
            continue
        if re.match(r'^\s*clips:\s*$', line):
            in_clips = True
            continue
        if in_clips:
            clip_match = re.match(r'^\s*-\s*\{[^}]*guid:\s*([0-9a-f]{32})[^}]*\}', line)
            if clip_match:
                current['clips'].append(clip_match.group(1))
                continue
            if re.match(r'^\s*-\s*\{fileID:\s*0\}\s*$', line):
                current['clips'].append(None)
                continue
            in_clips = False
        field_match = re.match(
            r'^\s*([A-Za-z_][A-Za-z0-9_]*):\s*([-+]?\d+(?:\.\d+)?(?:[eE][-+]?\d+)?)\s*$', line
        )
        if field_match:
            key, raw_val = field_match.group(1), field_match.group(2)
            current[key] = float(raw_val) if ('.' in raw_val or 'e' in raw_val.lower()) else int(raw_val)
    return script_guid, entries


def index_asset_guids(assets_dir):
    """Map 32-hex GUID -> asset Path and record duplicate GUIDs under assets_dir."""
    guids = {}
    duplicates = {}
    for meta_path in assets_dir.rglob('*.meta'):
        if any(part.startswith('.') for part in meta_path.relative_to(assets_dir).parts):
            continue
        asset_path = Path(str(meta_path)[:-5])
        if not asset_path.is_file():
            continue
        content = meta_path.read_text(encoding='utf-8', errors='replace')
        match = re.search(r'^guid:\s*([0-9a-f]{32})\s*$', content, re.M)
        if match:
            guid = match.group(1)
            if guid in guids:
                duplicates.setdefault(guid, [guids[guid]]).append(asset_path)
            else:
                guids[guid] = asset_path
    return guids, duplicates


def _is_number(value):
    return isinstance(value, (int, float)) and not isinstance(value, bool)


def audit(root=ROOT):
    root = Path(root)
    assets_dir = root / 'HUS_Escape/Assets'
    cue_enum_path = assets_dir / '_Project/Scripts/Core/Audio/AudioCueId.cs'
    catalog_path = assets_dir / '_Project/Resources/AudioCatalog.asset'
    catalog_meta_path = assets_dir / '_Project/Scripts/Core/Audio/AudioCatalog.cs.meta'
    scripts_dir = assets_dir / '_Project/Scripts'

    errors = []
    warnings = []
    for required in (cue_enum_path, catalog_path, catalog_meta_path):
        if not required.is_file():
            errors.append(f'Missing required file: {required.relative_to(root).as_posix()}')
    if errors:
        return {'passed': False, 'errors': errors, 'warnings': warnings}

    try:
        cues = parse_cue_enum(cue_enum_path.read_text(encoding='utf-8'))
    except ValueError as exc:
        return {'passed': False, 'errors': [str(exc)], 'warnings': warnings}
    if not cues:
        return {'passed': False, 'errors': ['AudioCueId enum is empty'], 'warnings': warnings}

    meta_text = catalog_meta_path.read_text(encoding='utf-8')
    meta_match = re.search(r'^guid:\s*([0-9a-f]{32})\s*$', meta_text, re.M)
    expected_script_guid = meta_match.group(1) if meta_match else None

    script_guid, entries = parse_catalog_asset(catalog_path.read_text(encoding='utf-8'))
    if not expected_script_guid or script_guid != expected_script_guid:
        errors.append(
            f'AudioCatalog.asset m_Script GUID {script_guid!r} does not match '
            f'AudioCatalog.cs.meta {expected_script_guid!r}'
        )

    guid_index, dup_guids = index_asset_guids(assets_dir)
    seen_ids = set()
    referenced_clip_guids = set()
    cues_without_clips = []

    for entry in entries:
        cue_id = entry['cue']
        if cue_id not in cues:
            errors.append(f'Unknown cue ID in AudioCatalog.asset: {cue_id}')
            continue
        cue_name = cues[cue_id]
        if cue_id in seen_ids:
            errors.append(f'Duplicate cue entry in AudioCatalog.asset: {cue_name} ({cue_id})')
            continue
        seen_ids.add(cue_id)

        missing_fields = [f for f in REQUIRED_NUMERIC_FIELDS if f not in entry or not _is_number(entry[f])]
        if missing_fields:
            errors.append(f'Cue {cue_name} ({cue_id}) missing numeric fields: {", ".join(missing_fields)}')
        else:
            if not (0.0 <= entry['volume'] <= 1.0):
                errors.append(f'Cue {cue_name} ({cue_id}) volume out of [0, 1]: {entry["volume"]}')
            if entry['minPitch'] < 0.01 or entry['maxPitch'] < 0.01:
                errors.append(
                    f'Cue {cue_name} ({cue_id}) pitch below 0.01: '
                    f'min={entry["minPitch"]}, max={entry["maxPitch"]}'
                )
            elif entry['minPitch'] > entry['maxPitch']:
                errors.append(
                    f'Cue {cue_name} ({cue_id}) has minPitch > maxPitch: '
                    f'{entry["minPitch"]} > {entry["maxPitch"]}'
                )
            if entry['noiseRadius'] < 0.0:
                errors.append(f'Cue {cue_name} ({cue_id}) negative noiseRadius: {entry["noiseRadius"]}')
            if not (0.0 <= entry['spatialBlend'] <= 1.0):
                errors.append(
                    f'Cue {cue_name} ({cue_id}) spatialBlend out of [0, 1]: {entry["spatialBlend"]}'
                )
            if not (isinstance(entry['channel'], int) and entry['channel'] in VALID_CHANNELS):
                errors.append(f'Cue {cue_name} ({cue_id}) invalid channel: {entry["channel"]}')

        clips = entry['clips']
        if not clips:
            cues_without_clips.append(cue_name)
            warnings.append(f'Cue {cue_name} ({cue_id}) has no clips assigned')
        else:
            if 'volume' in entry and _is_number(entry['volume']) and entry['volume'] == 0:
                warnings.append(f'Cue {cue_name} ({cue_id}) has clips assigned but volume is 0')
            for clip_guid in clips:
                if clip_guid is None:
                    errors.append(f'Cue {cue_name} ({cue_id}) contains a null clip slot')
                    continue
                referenced_clip_guids.add(clip_guid)
                if clip_guid in dup_guids:
                    paths = [p.relative_to(root).as_posix() for p in dup_guids[clip_guid]]
                    errors.append(f'Cue {cue_name} ({cue_id}) references duplicate GUID {clip_guid}: {paths}')
                elif clip_guid not in guid_index:
                    errors.append(f'Cue {cue_name} ({cue_id}) references missing clip GUID: {clip_guid}')
                else:
                    target = guid_index[clip_guid]
                    if target.suffix.lower() not in AUDIO_EXTENSIONS:
                        errors.append(
                            f'Cue {cue_name} ({cue_id}) clip GUID {clip_guid} points to '
                            f'non-audio file: {target.relative_to(root).as_posix()}'
                        )

    for cue_id in sorted(set(cues) - seen_ids):
        errors.append(f'Missing cue in AudioCatalog.asset: {cues[cue_id]} ({cue_id})')

    valid_names = set(cues.values())
    referenced_cues = set()
    if scripts_dir.is_dir():
        for cs_path in sorted(scripts_dir.rglob('*.cs')):
            if cs_path.resolve() == cue_enum_path.resolve():
                continue
            code = cs_path.read_text(encoding='utf-8', errors='replace')
            for name in re.findall(r'\bAudioCueId\.([A-Za-z_][A-Za-z0-9_]*)', code):
                if name not in valid_names:
                    errors.append(
                        f'Unknown AudioCueId.{name} reference in '
                        f'{cs_path.relative_to(root).as_posix()}'
                    )
                else:
                    referenced_cues.add(name)

    return {
        'passed': not errors,
        'errors': errors,
        'warnings': warnings,
        'enum_cue_count': len(cues),
        'catalog_cue_count': len(entries),
        'unique_clip_count': len(referenced_clip_guids),
        'cues_without_clips': sorted(cues_without_clips),
        'referenced_cues': sorted(referenced_cues),
        'unreferenced_cues': sorted(valid_names - referenced_cues),
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, help='Optional JSON report output path')
    args = parser.parse_args()
    report = audit()
    encoded = json.dumps(report, indent=2, ensure_ascii=False) + '\n'
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(encoded, encoding='utf-8')
        print(f"{'PASS' if report['passed'] else 'FAIL'} audio audit: {args.output}")
    else:
        print(encoded)
    return 0 if report['passed'] else 1


if __name__ == '__main__':
    raise SystemExit(main())
