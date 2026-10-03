"""Black-box contract checks; run with python3 scripts/tests/test_repo_root.py."""

from pathlib import Path
import os
import shutil
import subprocess
import tempfile
import unittest


ROOT = Path(__file__).resolve().parents[2]


class RepoRootTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.temporary = tempfile.TemporaryDirectory(prefix="repo-root tests ")
        cls.addClassCleanup(cls.temporary.cleanup)
        cls.unrelated = Path(cls.temporary.name) / "unrelated cwd"
        cls.unrelated.mkdir()
        cls.spaced = Path(cls.temporary.name) / "checkout with spaces"
        shutil.copytree(
            ROOT, cls.spaced,
            ignore=shutil.ignore_patterns(".git", "scratch", "__pycache__"),
        )

    def entry_points(self, root):
        return (
            [str(root / "bin/repo-root")],
            [str(root / "scripts/repo-root.sh")],
            ["just", "--justfile", str(root / "justfile"), "repo-root"],
        )

    def test_root_output_from_all_entry_points_and_locations(self):
        for root in (ROOT, self.spaced):
            for cwd in (root, self.unrelated):
                for command in self.entry_points(root):
                    with self.subTest(root=root, cwd=cwd, command=command):
                        result = subprocess.run(command, cwd=cwd, capture_output=True)
                        self.assertEqual(result.returncode, 0)
                        self.assertEqual(result.stdout, os.fsencode(str(root.resolve()) + "\n"))
                        self.assertEqual(result.stderr, b"")

    def test_arguments_are_rejected_without_stdout(self):
        for root in (ROOT, self.spaced):
            for command in self.entry_points(root):
                for arguments in (["unexpected"], ["--help"], ["two words", "second"], [""]):
                    with self.subTest(root=root, command=command, arguments=arguments):
                        result = subprocess.run(
                            command + arguments, cwd=self.unrelated, capture_output=True,
                        )
                        self.assertNotEqual(result.returncode, 0)
                        self.assertEqual(result.stdout, b"")
                        # just may append its own failure diagnostic to the concise usage.
                        lines = result.stderr.splitlines()
                        self.assertTrue(lines, "Missing usage on stderr")
                        self.assertRegex(lines[0], rb"(?i)^usage: .{1,80}$")
                        self.assertNotIn(os.fsencode(str(root)), result.stderr)
                        if command[0] != "just":
                            self.assertEqual(len(lines), 1)

    def test_direct_entry_points_are_executable(self):
        for root in (ROOT, self.spaced):
            for relative in ("bin/repo-root", "scripts/repo-root.sh"):
                with self.subTest(root=root, path=relative):
                    self.assertTrue(os.access(root / relative, os.X_OK))


if __name__ == "__main__":
    unittest.main(verbosity=2)
