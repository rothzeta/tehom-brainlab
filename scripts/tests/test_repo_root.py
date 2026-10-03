#!/usr/bin/env python3
"""Contract acceptance tests for repo-root CLI tooling.

Asserts contract invariants for `bin/repo-root` and `just repo-root`:
- Exit 0 and output exactly one line with the repository root when invoked without args.
- Work by absolute path from an unrelated cwd.
- Work when the checkout path contains spaces.
- Reject unexpected arguments with a nonzero exit code, concise usage diagnostic on stderr, and no stdout.
"""

from __future__ import annotations

import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest


REPO_ROOT = Path(__file__).resolve().parents[2]


class RepoRootContractTests(unittest.TestCase):
    def setUp(self) -> None:
        self.bin_repo_root = REPO_ROOT / "bin/repo-root"
        self.script_repo_root = REPO_ROOT / "scripts/repo-root.sh"
        self.assertTrue(self.bin_repo_root.is_file(), f"Missing {self.bin_repo_root}")
        self.assertTrue(self.script_repo_root.is_file(), f"Missing {self.script_repo_root}")
        self.assertTrue(os.access(self.bin_repo_root, os.X_OK), "bin/repo-root must be executable")

    def test_bin_repo_root_no_args_from_repo_root(self) -> None:
        proc = subprocess.run(
            [str(self.bin_repo_root)],
            cwd=str(REPO_ROOT),
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(proc.returncode, 0)
        self.assertEqual(proc.stdout, f"{REPO_ROOT}\n")
        self.assertEqual(proc.stderr, "")

    def test_bin_repo_root_absolute_path_from_unrelated_cwd(self) -> None:
        with tempfile.TemporaryDirectory() as unrelated_dir:
            proc = subprocess.run(
                [str(self.bin_repo_root.resolve())],
                cwd=unrelated_dir,
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(proc.returncode, 0)
            self.assertEqual(proc.stdout, f"{REPO_ROOT}\n")
            self.assertEqual(proc.stderr, "")

    def test_just_repo_root_no_args(self) -> None:
        proc = subprocess.run(
            ["just", "repo-root"],
            cwd=str(REPO_ROOT),
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(proc.returncode, 0)
        self.assertEqual(proc.stdout, f"{REPO_ROOT}\n")
        self.assertEqual(proc.stderr, "")

    def test_just_repo_root_from_subdirectory(self) -> None:
        subdir = REPO_ROOT / "docs"
        proc = subprocess.run(
            ["just", "repo-root"],
            cwd=str(subdir),
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(proc.returncode, 0)
        self.assertEqual(proc.stdout, f"{REPO_ROOT}\n")
        self.assertEqual(proc.stderr, "")

    def test_bin_repo_root_extra_args_rejected(self) -> None:
        for extra_args in [["extra"], ["arg1", "arg2"], ["--flag"]]:
            with self.subTest(extra_args=extra_args):
                proc = subprocess.run(
                    [str(self.bin_repo_root)] + extra_args,
                    cwd=str(REPO_ROOT),
                    capture_output=True,
                    text=True,
                    check=False,
                )
                self.assertNotEqual(proc.returncode, 0)
                self.assertEqual(proc.stdout, "", "stdout must be empty on argument error")
                self.assertIn("usage: repo-root", proc.stderr)

    def test_just_repo_root_extra_args_rejected(self) -> None:
        proc = subprocess.run(
            ["just", "repo-root", "extra"],
            cwd=str(REPO_ROOT),
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertNotEqual(proc.returncode, 0)
        self.assertEqual(proc.stdout, "", "stdout must be empty on argument error")
        self.assertIn("usage: repo-root", proc.stderr)

    def test_scripts_repo_root_sh_direct_invocation(self) -> None:
        # Success with no args
        proc_ok = subprocess.run(
            [str(self.script_repo_root)],
            cwd=str(REPO_ROOT),
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(proc_ok.returncode, 0)
        self.assertEqual(proc_ok.stdout, f"{REPO_ROOT}\n")
        self.assertEqual(proc_ok.stderr, "")

        # Failure with extra args
        proc_fail = subprocess.run(
            [str(self.script_repo_root), "unexpected"],
            cwd=str(REPO_ROOT),
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertNotEqual(proc_fail.returncode, 0)
        self.assertEqual(proc_fail.stdout, "")
        self.assertIn("usage: repo-root", proc_fail.stderr)

    def test_checkout_path_containing_spaces(self) -> None:
        with tempfile.TemporaryDirectory(prefix="checkout space ") as temp_checkout_str:
            temp_checkout = Path(temp_checkout_str).resolve()
            # Set up mock checkout directory structure
            (temp_checkout / "bin").mkdir(parents=True, exist_ok=True)
            (temp_checkout / "scripts").mkdir(parents=True, exist_ok=True)
            shutil.copy2(self.bin_repo_root, temp_checkout / "bin/repo-root")
            shutil.copy2(self.script_repo_root, temp_checkout / "scripts/repo-root.sh")
            shutil.copy2(REPO_ROOT / "justfile", temp_checkout / "justfile")

            # Direct invocation by absolute path from an unrelated cwd
            with tempfile.TemporaryDirectory() as unrelated_cwd:
                proc = subprocess.run(
                    [str(temp_checkout / "bin/repo-root")],
                    cwd=unrelated_cwd,
                    capture_output=True,
                    text=True,
                    check=False,
                )
                self.assertEqual(proc.returncode, 0)
                self.assertEqual(proc.stdout, f"{temp_checkout}\n")
                self.assertEqual(proc.stderr, "")

            # Invocation via just inside the checkout with spaces
            proc_just = subprocess.run(
                ["just", "repo-root"],
                cwd=str(temp_checkout),
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(proc_just.returncode, 0)
            self.assertEqual(proc_just.stdout, f"{temp_checkout}\n")
            self.assertEqual(proc_just.stderr, "")

            # Extra args failure in the checkout with spaces
            proc_fail = subprocess.run(
                [str(temp_checkout / "bin/repo-root"), "unexpected"],
                cwd=str(temp_checkout),
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertNotEqual(proc_fail.returncode, 0)
            self.assertEqual(proc_fail.stdout, "")
            self.assertIn("usage: repo-root", proc_fail.stderr)


if __name__ == "__main__":
    unittest.main()
