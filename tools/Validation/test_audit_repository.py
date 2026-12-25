#!/usr/bin/env python3
"""Unit tests for cross-platform path handling in tools/Validation/audit_repository.py."""
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parent))
import audit_repository  # noqa: E402

SCENE_GUID = '1' * 32
SCRIPT_GUID = '2' * 32
GITIGNORE = '\n'.join([
    'HUS_Escape/Library/',
    'HUS_Escape/Temp/',
    'HUS_Escape/Logs/',
    'HUS_Escape/UserSettings/',
    'HUS_Escape/Builds/',
    'HUS_Escape/*.slnx',
    'HUS_Escape/.vscode/',
    'tools/VT105/bin/',
    'tools/VT105/obj/',
    'artifacts/',
]) + '\n'


def _write_meta(target: Path, guid: str) -> None:
    Path(str(target) + '.meta').write_text(f'fileFormatVersion: 2\nguid: {guid}\n', encoding='utf-8')


def _build_fixture(root: Path, *, build_scene_guid: str = SCENE_GUID, add_missing_meta: bool = False) -> None:
    (root / '.gitignore').write_text(GITIGNORE, encoding='utf-8')
    scene_path = root / 'HUS_Escape/Assets/_Project/Scenes/Bootstrap/Bootstrap.unity'
    settings_path = root / 'HUS_Escape/ProjectSettings/EditorBuildSettings.asset'
    scene_path.parent.mkdir(parents=True, exist_ok=True)
    settings_path.parent.mkdir(parents=True, exist_ok=True)
    scene_path.write_text('%YAML 1.1\n', encoding='utf-8')

    # Write deterministic folder metas for every directory under Assets.
    assets = root / 'HUS_Escape/Assets'
    counter = 10
    for d in sorted(p for p in assets.rglob('*') if p.is_dir()):
        _write_meta(d, f'{counter:032x}')
        counter += 1
    _write_meta(scene_path, SCENE_GUID)

    script_path = root / 'HUS_Escape/Assets/_Project/Scripts/Utilities/JourneySession.cs'
    script_path.parent.mkdir(parents=True, exist_ok=True)
    for d in (assets / '_Project/Scripts', script_path.parent):
        if not Path(str(d) + '.meta').exists():
            _write_meta(d, f'{counter:032x}')
            counter += 1
    script_path.write_text('class JourneySession {}\n', encoding='utf-8')
    _write_meta(script_path, SCRIPT_GUID)

    if add_missing_meta:
        (assets / '_Project/NoMeta.txt').write_text('missing meta\n', encoding='utf-8')

    settings_path.write_text(
        'EditorBuildSettings:\n'
        '  m_Scenes:\n'
        '  - enabled: 1\n'
        '    path: Assets/_Project/Scenes/Bootstrap/Bootstrap.unity\n'
        f'    guid: {build_scene_guid}\n',
        encoding='utf-8',
    )
    subprocess.run(['git', 'init', '-q'], cwd=root, check=True)
    subprocess.run(['git', 'add', '.'], cwd=root, check=True)


class AuditRepositoryTests(unittest.TestCase):
    def test_valid_fixture_passes_with_posix_build_scene_matching(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _build_fixture(root)
            report = audit_repository.audit(root)
            self.assertTrue(report['passed'], report['errors'])
            self.assertEqual(report['errors'], [])
            self.assertEqual(report['build_scenes'], ['Assets/_Project/Scenes/Bootstrap/Bootstrap.unity'])

    def test_invalid_scene_guid_and_missing_meta_fail_with_posix_paths(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _build_fixture(root, build_scene_guid='9' * 32, add_missing_meta=True)
            report = audit_repository.audit(root)
            self.assertFalse(report['passed'])
            self.assertTrue(any('Invalid build scene: Assets/_Project/Scenes/Bootstrap/Bootstrap.unity' == e for e in report['errors']))
            self.assertTrue(any(e == 'Missing meta: HUS_Escape/Assets/_Project/NoMeta.txt' for e in report['errors']))


if __name__ == '__main__':
    unittest.main()
