"""Black-box acceptance checks: python3 -m unittest discover -s scripts/tests -v."""

from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest


ROOT = Path(__file__).resolve().parents[2]
SCRATCH = ROOT / ".agents" / "scratch"


class RepoRootAcceptance(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.just = shutil.which("just")
        if cls.just is None:
            raise RuntimeError("repo-root acceptance checks require just on PATH")

    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory(prefix="repo-root-", dir=SCRATCH)
        self.addCleanup(self.temporary.cleanup)
        self.workspace = Path(self.temporary.name)
        self.foreign = self.workspace / "unrelated cwd"
        self.foreign.mkdir()

    def commands(self, root):
        return {
            "entry point": [str(root / "bin" / "repo-root")],
            "implementation": ["sh", str(root / "scripts" / "repo-root.sh")],
            "just": [self.just, "--justfile", str(root / "justfile"), "repo-root"],
        }

    def run_command(self, command, cwd, args=()):
        return subprocess.run(
            [*command, *args], cwd=cwd, capture_output=True, text=True, timeout=10
        )

    def assert_root(self, result, root):
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual(result.stdout, f"{root.resolve()}\n")
        self.assertEqual(result.stderr, "")

    def copy_command_files(self):
        # Exercise the shipped files in a relocated checkout layout, without Git
        # metadata, extra worktrees, dependencies, or files outside local scratch.
        root = self.workspace / "checkout with spaces"
        for relative in ("bin/repo-root", "scripts/repo-root.sh", "justfile"):
            target = root / relative
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(ROOT / relative, target)
        return root

    def test_zero_arguments_in_this_checkout(self):
        for name, command in self.commands(ROOT).items():
            with self.subTest(command=name):
                self.assert_root(self.run_command(command, ROOT), ROOT)

    def test_absolute_invocation_from_unrelated_cwd(self):
        for name, command in self.commands(ROOT).items():
            with self.subTest(command=name):
                self.assert_root(self.run_command(command, self.foreign), ROOT)

    def test_just_discovers_recipe_from_nested_checkout_directory(self):
        self.assert_root(
            self.run_command([self.just, "repo-root"], ROOT / "scripts"), ROOT
        )

    def test_checkout_path_with_spaces_from_unrelated_cwd(self):
        root = self.copy_command_files()
        for name, command in self.commands(root).items():
            with self.subTest(command=name):
                self.assert_root(self.run_command(command, self.foreign), root)

    def test_extra_arguments_are_rejected(self):
        for name, command in self.commands(ROOT).items():
            for args in (("extra",), ("--help",), ("",), ("two words", "second")):
                with self.subTest(command=name, args=args):
                    result = self.run_command(command, self.foreign, args)
                    self.assertNotEqual(result.returncode, 0)
                    self.assertEqual(result.stdout, "")
                    usage = [
                        line for line in result.stderr.splitlines()
                        if line.lower().startswith("usage:")
                    ]
                    self.assertEqual(len(usage), 1, result.stderr)
                    self.assertIn("repo-root", usage[0])
                    self.assertLess(len(usage[0]), 120)

    def test_spaced_checkout_rejects_arguments(self):
        root = self.copy_command_files()
        for name, command in self.commands(root).items():
            with self.subTest(command=name):
                result = self.run_command(command, self.foreign, ("two words", ""))
                self.assertNotEqual(result.returncode, 0)
                self.assertEqual(result.stdout, "")
                self.assertIn("usage:", result.stderr.lower())

    def assert_delegation(self, target, command_name):
        root = self.copy_command_files()
        # Controlled substitute at the delegation boundary: observe arguments,
        # streams, and failure propagation without asserting recipe/source text.
        (root / target).write_text(
            '#!/bin/sh\nprintf "<%s>\\n" "$@"\n'
            'printf "delegation sentinel\\n" >&2\nexit 23\n', encoding="utf-8"
        )
        result = self.run_command(
            self.commands(root)[command_name], self.foreign, ("two words", "", "--flag")
        )
        self.assertNotEqual(result.returncode, 0)
        self.assertEqual(result.stdout, "<two words>\n<>\n<--flag>\n")
        self.assertIn("delegation sentinel\n", result.stderr)
        if command_name == "entry point":
            self.assertEqual(result.returncode, 23)

    def test_just_delegates_to_entry_point(self):
        self.assert_delegation("bin/repo-root", "just")

    def test_entry_point_delegates_to_implementation(self):
        self.assert_delegation("scripts/repo-root.sh", "entry point")


if __name__ == "__main__":
    unittest.main()
