"""Black-box acceptance checks for `bin/repo-root` and `just repo-root`.

Run from anywhere: python3 -m unittest discover -s scripts/tests -v
"""

import os
import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
JUST = shutil.which("just")


def run(argv, cwd):
    return subprocess.run(argv, cwd=cwd, capture_output=True, text=True, timeout=30)


def copy_checkout(destination):
    """Copy the command surface into a checkout-like directory."""
    destination.mkdir(parents=True)
    for folder in ("bin", "scripts"):
        shutil.copytree(REPO_ROOT / folder, destination / folder)
    shutil.copy2(REPO_ROOT / "justfile", destination / "justfile")
    return destination


class RepoRootTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory(prefix="repo-root-test-")
        self.addCleanup(temp.cleanup)
        self.temp = Path(temp.name)
        self.unrelated = self.temp / "unrelated cwd"
        self.unrelated.mkdir()

    def assert_prints_root(self, result, expected_root):
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertTrue(result.stdout.endswith("\n"), repr(result.stdout))
        lines = result.stdout.splitlines()
        self.assertEqual(len(lines), 1, repr(result.stdout))
        printed = lines[0]
        self.assertTrue(os.path.isabs(printed), printed)
        self.assertTrue(os.path.samefile(printed, expected_root), printed)

    def assert_usage_failure(self, result):
        self.assertNotEqual(result.returncode, 0)
        self.assertEqual(result.stdout, "")
        self.assertIn("usage", result.stderr.lower())

    def test_direct_invocation_from_unrelated_cwd_prints_checkout_root(self):
        result = run([str(REPO_ROOT / "bin" / "repo-root")], self.unrelated)
        self.assert_prints_root(result, REPO_ROOT)

    def test_checkout_path_with_spaces_prints_that_checkout_root(self):
        checkout = copy_checkout(self.temp / "copied checkout with spaces")
        result = run([str(checkout / "bin" / "repo-root")], self.unrelated)
        self.assert_prints_root(result, checkout)
        self.assertEqual(result.stdout, f"{checkout}\n")

    def test_extra_arguments_fail_with_usage_on_stderr_only(self):
        for args in (["extra"], ["--help"], ["two words", "second"], [""]):
            with self.subTest(args=args):
                result = run([str(REPO_ROOT / "bin" / "repo-root"), *args], self.unrelated)
                self.assert_usage_failure(result)

    @unittest.skipIf(JUST is None, "just is unavailable on PATH")
    def test_just_recipe_prints_checkout_root(self):
        checkout = copy_checkout(self.temp / "just checkout with spaces")
        for root in (REPO_ROOT, checkout):
            with self.subTest(root=root):
                result = run([JUST, "--justfile", str(root / "justfile"), "repo-root"], self.unrelated)
                self.assert_prints_root(result, root)

    @unittest.skipIf(JUST is None, "just is unavailable on PATH")
    def test_just_recipe_rejects_extra_arguments(self):
        result = run([JUST, "--justfile", str(REPO_ROOT / "justfile"), "repo-root", "extra"], self.unrelated)
        self.assert_usage_failure(result)


if __name__ == "__main__":
    unittest.main()
