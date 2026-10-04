#!/usr/bin/env python3
"""Black-box contracts for the bin and just repo-root entrypoints."""
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]


class RepoRootContracts(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(
            prefix="repo-root-", dir=ROOT / ".agents/scratch")
        self.addCleanup(self.temp.cleanup)
        self.copy = Path(self.temp.name) / "checkout with spaces"
        for directory in ("bin", "scripts"):
            (self.copy / directory).mkdir(parents=True)
        for name in ("bin/repo-root", "scripts/repo-root.sh", "justfile"):
            shutil.copy2(ROOT / name, self.copy / name)

    def commands(self, root):
        return ([str(root / "bin/repo-root")],
                ["just", "--justfile", str(root / "justfile"), "repo-root"])

    def test_root_from_unrelated_cwd_and_space_path(self):
        # The copied checkout has no Git metadata and is inside another checkout.
        for root in (ROOT, self.copy):
            for command in self.commands(root):
                with self.subTest(command=command):
                    result = subprocess.run(command, cwd="/", capture_output=True)
                    self.assertEqual(result.returncode, 0, result.stderr)
                    self.assertEqual(result.stdout, (str(root) + "\n").encode())
                    self.assertEqual(result.stderr, b"")

    def test_extra_arguments_fail_without_stdout(self):
        for command in self.commands(ROOT):
            for args in (["extra"], ["two words", "--help"], [""]):
                with self.subTest(command=command, args=args):
                    result = subprocess.run(command + args, cwd="/", capture_output=True)
                    self.assertNotEqual(result.returncode, 0)
                    self.assertEqual(result.stdout, b"")
                    self.assertIn(b"usage", result.stderr.lower())

    def test_recipe_is_listed(self):
        result = subprocess.run(["just", "--list"], cwd=ROOT,
                                capture_output=True, text=True)
        self.assertEqual(result.returncode, 0, result.stderr)
        recipes = [line.split()[0] for line in result.stdout.splitlines()[1:] if line.strip()]
        self.assertIn("repo-root", recipes)


if __name__ == "__main__":
    unittest.main()
