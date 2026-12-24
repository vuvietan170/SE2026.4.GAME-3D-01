#!/usr/bin/env python3
"""Unit tests for tools/Validation/audit_audio.py."""
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parent))
import audit_audio  # noqa: E402

SCRIPT_GUID = 'a' * 32
CLIP_GUID = 'b' * 32
OTHER_GUID = 'c' * 32


def _write_fixture(root, *, catalog_entries, script_guid=SCRIPT_GUID, clip_ext='.wav', cs_ref='Footstep_Walk'):
    audio_dir = root / 'HUS_Escape/Assets/_Project/Scripts/Core/Audio'
    res_dir = root / 'HUS_Escape/Assets/_Project/Resources'
    sfx_dir = root / 'HUS_Escape/Assets/_Project/Audio/SFX'
    for directory in (audio_dir, res_dir, sfx_dir):
        directory.mkdir(parents=True, exist_ok=True)

    (audio_dir / 'AudioCueId.cs').write_text(
        'public enum AudioCueId {\n    Footstep_Walk = 0,\n    BGM_Menu = 1\n}\n',
        encoding='utf-8',
    )
    (audio_dir / 'AudioCatalog.cs.meta').write_text(
        f'fileFormatVersion: 2\nguid: {SCRIPT_GUID}\n', encoding='utf-8'
    )
    clip_file = sfx_dir / f'Sample{clip_ext}'
    clip_file.write_bytes(b'data')
    (sfx_dir / f'Sample{clip_ext}.meta').write_text(
        f'fileFormatVersion: 2\nguid: {CLIP_GUID}\n', encoding='utf-8'
    )
    (audio_dir / 'Caller.cs').write_text(
        f'class Caller {{ void Test() {{ var c = AudioCueId.{cs_ref}; }} }}\n',
        encoding='utf-8',
    )
    (res_dir / 'AudioCatalog.asset').write_text(
        'MonoBehaviour:\n'
        f'  m_Script: {{fileID: 11500000, guid: {script_guid}, type: 3}}\n'
        '  cues:\n' + catalog_entries,
        encoding='utf-8',
    )


def _entry(cue, clips_yaml, volume=0.8, min_pitch=1, max_pitch=1, radius=3, channel=0, blend=1, loop=0):
    return (
        f'  - cue: {cue}\n'
        f'{clips_yaml}'
        f'    volume: {volume}\n'
        f'    minPitch: {min_pitch}\n'
        f'    maxPitch: {max_pitch}\n'
        f'    noiseRadius: {radius}\n'
        f'    channel: {channel}\n'
        f'    spatialBlend: {blend}\n'
        f'    loop: {loop}\n'
    )


class AudioAuditTests(unittest.TestCase):
    def test_valid_catalog_warns_on_empty_bgm(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            entries = (
                _entry(0, f'    clips:\n    - {{fileID: 8300000, guid: {CLIP_GUID}, type: 3}}\n')
                + _entry(1, '    clips: []\n', volume=0, radius=0, channel=1, blend=0, loop=1)
            )
            _write_fixture(root, catalog_entries=entries)
            report = audit_audio.audit(root)
            self.assertTrue(report['passed'], report['errors'])
            self.assertEqual(report['enum_cue_count'], 2)
            self.assertEqual(report['catalog_cue_count'], 2)
            self.assertEqual(report['unique_clip_count'], 1)
            self.assertEqual(report['cues_without_clips'], ['BGM_Menu'])
            self.assertEqual(report['referenced_cues'], ['Footstep_Walk'])
            self.assertEqual(report['unreferenced_cues'], ['BGM_Menu'])
            self.assertEqual(len(report['warnings']), 1)

    def test_missing_cue_fails(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            entries = _entry(0, f'    clips:\n    - {{fileID: 8300000, guid: {CLIP_GUID}, type: 3}}\n')
            _write_fixture(root, catalog_entries=entries)
            report = audit_audio.audit(root)
            self.assertFalse(report['passed'])
            self.assertTrue(any('Missing cue' in e and 'BGM_Menu' in e for e in report['errors']))

    def test_duplicate_and_unknown_cue_fail(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            clip_block = f'    clips:\n    - {{fileID: 8300000, guid: {CLIP_GUID}, type: 3}}\n'
            entries = _entry(0, clip_block) + _entry(0, clip_block) + _entry(1, '    clips: []\n') + _entry(9, '    clips: []\n')
            _write_fixture(root, catalog_entries=entries)
            report = audit_audio.audit(root)
            self.assertFalse(report['passed'])
            self.assertTrue(any('Duplicate cue' in e for e in report['errors']))
            self.assertTrue(any('Unknown cue ID' in e and '9' in e for e in report['errors']))

    def test_missing_and_null_clip_fail(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            clips = f'    clips:\n    - {{fileID: 8300000, guid: {OTHER_GUID}, type: 3}}\n    - {{fileID: 0}}\n'
            entries = _entry(0, clips) + _entry(1, '    clips: []\n', channel=1)
            _write_fixture(root, catalog_entries=entries)
            report = audit_audio.audit(root)
            self.assertFalse(report['passed'])
            self.assertTrue(any('missing clip GUID' in e for e in report['errors']))
            self.assertTrue(any('null clip slot' in e for e in report['errors']))

    def test_non_audio_clip_extension_fails(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            entries = (
                _entry(0, f'    clips:\n    - {{fileID: 8300000, guid: {CLIP_GUID}, type: 3}}\n')
                + _entry(1, '    clips: []\n', channel=1)
            )
            _write_fixture(root, catalog_entries=entries, clip_ext='.png')
            report = audit_audio.audit(root)
            self.assertFalse(report['passed'])
            self.assertTrue(any('non-audio file' in e for e in report['errors']))

    def test_invalid_numeric_bounds_fail(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            entries = (
                _entry(0, f'    clips:\n    - {{fileID: 8300000, guid: {CLIP_GUID}, type: 3}}\n',
                       volume=1.5, min_pitch=1.2, max_pitch=0.9, radius=-1, channel=5, blend=2)
                + _entry(1, '    clips: []\n', channel=1)
            )
            _write_fixture(root, catalog_entries=entries)
            report = audit_audio.audit(root)
            self.assertFalse(report['passed'])
            self.assertTrue(any('volume out of' in e for e in report['errors']))
            self.assertTrue(any('minPitch > maxPitch' in e for e in report['errors']))
            self.assertTrue(any('negative noiseRadius' in e for e in report['errors']))
            self.assertTrue(any('spatialBlend out of' in e for e in report['errors']))
            self.assertTrue(any('invalid channel' in e for e in report['errors']))

    def test_bad_script_guid_and_unknown_cs_ref_fail(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            entries = (
                _entry(0, f'    clips:\n    - {{fileID: 8300000, guid: {CLIP_GUID}, type: 3}}\n')
                + _entry(1, '    clips: []\n', channel=1)
            )
            _write_fixture(root, catalog_entries=entries, script_guid=OTHER_GUID, cs_ref='No_Such_Cue')
            report = audit_audio.audit(root)
            self.assertFalse(report['passed'])
            self.assertTrue(any('m_Script GUID' in e for e in report['errors']))
            self.assertTrue(any('Unknown AudioCueId.No_Such_Cue' in e for e in report['errors']))


if __name__ == '__main__':
    unittest.main()
