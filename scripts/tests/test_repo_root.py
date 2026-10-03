"""Black-box acceptance tests for `bin/repo-root` / `scripts/repo-root.sh`.

Exercises the command as an external subprocess per ADR-0006 / ruach-testing:
assertions target observable stdout, stderr, and exit code only.
"""

import os
import shutil
import stat
import subprocess
import tempfile
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
BIN_REPO_ROOT = REPO_ROOT / "bin" / "repo-root"
SCRIPT_REPO_ROOT = REPO_ROOT / "scripts" / "repo-root.sh"


def _run(args, cwd=None):
    return subprocess.run(
        [str(BIN_REPO_ROOT), *args],
        cwd=cwd,
        capture_output=True,
        text=True,
    )


class RepoRootTest(unittest.TestCase):
    def test_no_args_prints_this_checkouts_root(self):
        result = _run([], cwd=str(REPO_ROOT))

        self.assertEqual(result.returncode, 0, msg=result.stderr)
        lines = result.stdout.splitlines()
        self.assertEqual(len(lines), 1, msg=repr(result.stdout))
        self.assertEqual(os.path.realpath(lines[0]), os.path.realpath(REPO_ROOT))
        self.assertTrue(os.path.isabs(lines[0]))

    def test_absolute_invocation_from_unrelated_cwd(self):
        with tempfile.TemporaryDirectory(prefix="repo-root-unrelated-") as tmp:
            result = _run([], cwd=tmp)

        self.assertEqual(result.returncode, 0, msg=result.stderr)
        lines = result.stdout.splitlines()
        self.assertEqual(len(lines), 1, msg=repr(result.stdout))
        self.assertEqual(os.path.realpath(lines[0]), os.path.realpath(REPO_ROOT))

    def test_checkout_path_containing_space_resolves_correctly(self):
        parent = tempfile.mkdtemp(prefix="repo root space ")
        try:
            checkout = Path(parent) / "has space checkout"
            (checkout / "bin").mkdir(parents=True)
            (checkout / "scripts").mkdir(parents=True)

            copied_bin = checkout / "bin" / "repo-root"
            copied_script = checkout / "scripts" / "repo-root.sh"
            shutil.copy(BIN_REPO_ROOT, copied_bin)
            shutil.copy(SCRIPT_REPO_ROOT, copied_script)
            copied_bin.chmod(copied_bin.stat().st_mode | stat.S_IEXEC | stat.S_IXGRP | stat.S_IXOTH)
            copied_script.chmod(copied_script.stat().st_mode | stat.S_IEXEC | stat.S_IXGRP | stat.S_IXOTH)

            with tempfile.TemporaryDirectory(prefix="repo-root-unrelated-") as unrelated_cwd:
                result = subprocess.run(
                    [str(copied_bin)],
                    cwd=unrelated_cwd,
                    capture_output=True,
                    text=True,
                )

            self.assertEqual(result.returncode, 0, msg=result.stderr)
            lines = result.stdout.splitlines()
            self.assertEqual(len(lines), 1, msg=repr(result.stdout))
            self.assertEqual(os.path.realpath(lines[0]), os.path.realpath(checkout))
            self.assertIn(" ", lines[0])
        finally:
            shutil.rmtree(parent)

    def test_extra_argument_rejected_via_bin_entry_point(self):
        result = _run(["extra"], cwd=str(REPO_ROOT))

        self.assertNotEqual(result.returncode, 0)
        self.assertEqual(result.stdout, "")
        self.assertNotEqual(result.stderr.strip(), "")

    def test_extra_argument_rejected_via_script_implementation_directly(self):
        result = subprocess.run(
            [str(SCRIPT_REPO_ROOT), "extra"],
            cwd=str(REPO_ROOT),
            capture_output=True,
            text=True,
        )

        self.assertNotEqual(result.returncode, 0)
        self.assertEqual(result.stdout, "")
        self.assertNotEqual(result.stderr.strip(), "")


if __name__ == "__main__":
    unittest.main()
