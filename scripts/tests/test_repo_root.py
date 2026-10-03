#!/usr/bin/env python3
"""Black-box acceptance checks for bin/repo-root and `just repo-root`.

Run from anywhere: python3 -m unittest discover -s scripts/tests -v
"""
from __future__ import annotations

import os
import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def run(cmd: list[str], cwd: Path) -> subprocess.CompletedProcess[str]:
    return subprocess.run(cmd, cwd=cwd, capture_output=True, text=True, timeout=30)


class RepoRootTest(unittest.TestCase):
    def setUp(self) -> None:
        tmp = tempfile.TemporaryDirectory(prefix="repo root ")
        self.addCleanup(tmp.cleanup)
        self.tmp = Path(tmp.name).resolve()
        # A copy of the checkout's tooling at a path containing spaces.
        self.copy = self.tmp / "checkout with spaces"
        self.copy.mkdir()
        shutil.copytree(ROOT / "bin", self.copy / "bin")
        shutil.copytree(ROOT / "scripts", self.copy / "scripts",
                        ignore=shutil.ignore_patterns("tests", "__pycache__"))
        shutil.copy2(ROOT / "justfile", self.copy / "justfile")
        self.elsewhere = self.tmp / "unrelated cwd"
        self.elsewhere.mkdir()

    def assert_prints_root(self, result: subprocess.CompletedProcess[str], root: Path) -> None:
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual(result.stdout, f"{root}\n")
        self.assertTrue(Path(result.stdout.rstrip("\n")).is_absolute())

    def test_prints_this_checkout_root_from_unrelated_cwds(self) -> None:
        for cwd in (Path("/"), self.elsewhere, self.copy):
            with self.subTest(cwd=str(cwd)):
                self.assert_prints_root(run([str(ROOT / "bin/repo-root")], cwd), ROOT)

    def test_checkout_path_with_spaces(self) -> None:
        for cwd in (Path("/"), self.elsewhere, ROOT):
            with self.subTest(cwd=str(cwd)):
                result = run([str(self.copy / "bin/repo-root")], cwd)
                self.assert_prints_root(result, self.copy)

    def test_extra_arguments_fail_with_usage(self) -> None:
        for args in (["extra"], ["--help"], ["a", "b c"], [""]):
            with self.subTest(args=args):
                result = run([str(self.copy / "bin/repo-root"), *args], self.elsewhere)
                self.assertNotEqual(result.returncode, 0)
                self.assertEqual(result.stdout, "")
                self.assertIn("usage", result.stderr.lower())
                self.assertLessEqual(len(result.stderr.splitlines()), 2)

    @unittest.skipUnless(shutil.which("just"), "just is not on PATH")
    def test_just_recipe(self) -> None:
        justfile = str(self.copy / "justfile")
        result = run(["just", "--justfile", justfile, "repo-root"], self.elsewhere)
        self.assert_prints_root(result, self.copy)

        failed = run(["just", "--justfile", justfile, "repo-root", "extra"], self.elsewhere)
        self.assertNotEqual(failed.returncode, 0)
        self.assertEqual(failed.stdout, "")
        self.assertIn("usage", failed.stderr.lower())

        self.assert_prints_root(run(["just", "repo-root"], self.copy), self.copy)

    def test_entry_points_are_executable(self) -> None:
        self.assertTrue(os.access(ROOT / "bin/repo-root", os.X_OK))
        self.assertTrue(os.access(ROOT / "scripts/repo-root.sh", os.X_OK))


if __name__ == "__main__":
    unittest.main()
