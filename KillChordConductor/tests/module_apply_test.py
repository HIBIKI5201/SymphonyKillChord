"""conductor modules を、使い捨てのリポジトリで動かすテスト。

使い方: python module_apply_test.py <conductor の実行ファイル> <KillChordConductor のフォルダ>
本物のリポジトリには触らない。登録ファイル（modules.json など）だけを本物から写す。
"""
import json
import os
import shutil
import stat
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

CONDUCTOR = ""
CONFIG_FOLDER = Path()
ASSET_STORE_TOOLS = "KillChordUnity/Assets/AssetStoreTools"
SPEC = "Docs/NotionSpecifications"


def write(path: Path, text: str) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8")


def remove_tree(path: Path) -> None:
    # git のオブジェクトは読み取り専用なので、Windows ではそのままだと消せない。
    def retry(function, target, _):
        os.chmod(target, stat.S_IWRITE)
        function(target)

    shutil.rmtree(path, onerror=retry)


class ModuleApplyTest(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.base = Path(tempfile.mkdtemp(prefix="conductor-modules-")).resolve()
        cls.env = dict(os.environ)
        settings = {"protocol.file.allow": "always", "user.name": "test", "user.email": "test@example.com",
                    "core.autocrlf": "false", "init.defaultBranch": "main", "uploadpack.allowFilter": "true"}
        cls.env["GIT_CONFIG_COUNT"] = str(len(settings))
        for index, (key, value) in enumerate(settings.items()):
            cls.env[f"GIT_CONFIG_KEY_{index}"] = key
            cls.env[f"GIT_CONFIG_VALUE_{index}"] = value

        cls.remotes = cls.base / "remotes"
        for name in ("Tools", "Cri", "Spec"):
            repository = cls.remotes / name
            write(repository / "file.txt", "1\n")
            write(repository / ".gitignore", "ignored/\n")
            cls.git(repository, "init", "-q")
            cls.commit(repository)

        main = cls.remotes / "Main"
        for name in ("modules.json", "home.json", "launcher-scripts.json"):
            write(main / "KillChordConductor" / name, (CONFIG_FOLDER / name).read_text(encoding="utf-8"))
        for path in ("README.md", "KillChordUnity/Assets/a.txt", "Docs/agent/a.md", "資料/メモ.md", ".github/a.yml"):
            write(main / path, "x\n")
        write(main / "KillChordUnity/.gitignore", "Library/\nTemp/\n")
        cls.git(main, "init", "-q")
        # 本物と同じく、名前とパスが違うサブモジュールにする。
        for name, url, path in (("Assets/AssetStoreTools", "../Tools", ASSET_STORE_TOOLS),
                                ("Sound/CRIAtomCraft", "../Cri", "KillChordCRI"), (SPEC, "../Spec", SPEC)):
            cls.git(main, "-c", f"remote.origin.url={main.as_uri()}", "submodule", "--quiet", "add", "--name", name, url, path)
        cls.git(main, "config", "-f", ".gitmodules", f"submodule.{SPEC}.ignore", "all")
        cls.git(main, "config", "-f", ".gitmodules", f"submodule.{SPEC}.shallow", "true")
        cls.commit(main)

    @classmethod
    def tearDownClass(cls):
        remove_tree(cls.base)

    @classmethod
    def git(cls, folder: Path, *args: str) -> str:
        result = subprocess.run(["git", *args], cwd=folder, env=cls.env, capture_output=True, text=True, encoding="utf-8")
        if result.returncode != 0:
            raise AssertionError(f"git {args} が失敗: {result.stderr}")
        return result.stdout

    @classmethod
    def commit(cls, folder: Path) -> None:
        cls.git(folder, "add", "-A")
        cls.git(folder, "commit", "-q", "-m", "変更")

    def setUp(self):
        self.repo = Path(tempfile.mkdtemp(dir=self.base)) / "clone"
        self.settings = self.repo.parent / "settings.json"
        self.git(self.base, "clone", "-q", "--recurse-submodules", (self.remotes / "Main").as_uri(), str(self.repo))
        self.git(self.repo, "config", "submodule.recurse", "true")

    def conductor(self, *args: str, answer: str = ""):
        env = dict(self.env, KILLCHORD_CONDUCTOR_SETTINGS=str(self.settings))
        return subprocess.run([CONDUCTOR, "modules", *args, "--root", str(self.repo)], env=env, input=answer,
                              capture_output=True, text=True, encoding="utf-8")

    def apply(self, *args: str, code: int = 0) -> dict:
        result = self.conductor("apply", *args, "--yes", "--json")
        self.assertEqual(code, result.returncode, result.stdout + result.stderr)
        return json.loads(result.stdout)

    def states(self, *args: str) -> dict:
        result = self.conductor("list", "--json", *args)
        self.assertEqual(0, result.returncode, result.stderr)
        return {module["id"]: module for module in json.loads(result.stdout)["modules"]}

    def assert_blocked(self, kind: str, *args: str) -> dict:
        before = {module: state["isInstalled"] for module, state in self.states().items()}
        result = self.apply(*args, code=3)
        self.assertFalse(result["success"])
        self.assertIn(kind, [blocker["kind"] for blocker in result["blockers"]])
        self.assertEqual(before, {module: state["isInstalled"] for module, state in self.states().items()}, "止めたら何も変えない")
        return result

    def test_disables_and_enables_everything(self):
        self.apply("--disable", "unity", "cri", "spec")
        self.assertFalse((self.repo / "KillChordUnity").exists())
        self.assertFalse((self.repo / "KillChordCRI/file.txt").exists())
        self.assertFalse((self.repo / SPEC / "file.txt").exists())
        for kept in ("README.md", "Docs/agent/a.md", ".github/a.yml", "資料/メモ.md", "KillChordConductor/home.json"):
            self.assertTrue((self.repo / kept).exists(), kept)
        self.assertEqual("", self.git(self.repo, "status", "--porcelain"))
        states = self.states()
        self.assertEqual("not_installed", states["unity"]["state"])
        self.assertTrue(states["cri"]["hasCache"])
        self.assertEqual("core", json.loads(self.settings.read_text(encoding="utf-8"))["modules"])

        self.apply("--enable", "unity,cri", "--enable=spec")
        self.assertTrue((self.repo / ASSET_STORE_TOOLS / "file.txt").exists())
        self.assertTrue((self.repo / "KillChordCRI/file.txt").exists())
        self.assertTrue((self.repo / SPEC / "file.txt").exists())
        self.assertEqual("", self.git(self.repo, "status", "--porcelain"))
        self.assertEqual({"installed"}, {state["state"] for state in self.states().values()})
        self.assertEqual("false", self.git(self.repo, "config", "--type=bool", "core.sparseCheckout").strip())

    def test_blocks_local_changes(self):
        write(self.repo / "KillChordUnity/Assets/新しい ファイル.txt", "x\n")
        result = self.assert_blocked("changes", "--disable", "unity", "cri")
        self.assertEqual(["KillChordUnity/Assets/新しい ファイル.txt"], result["blockers"][0]["items"])
        self.assertEqual("dirty", self.states()["unity"]["state"])

        (self.repo / "KillChordUnity/Assets/新しい ファイル.txt").unlink()
        write(self.repo / ASSET_STORE_TOOLS / "file.txt", "2\n")
        result = self.assert_blocked("changes", "--disable", "unity")
        self.assertEqual([ASSET_STORE_TOOLS + "/file.txt"], result["blockers"][0]["items"])

    def test_blocks_unpushed_commits(self):
        write(self.repo / "KillChordCRI/file.txt", "2\n")
        self.commit(self.repo / "KillChordCRI")
        self.assert_blocked("unpushed", "--disable", "cri")

        # 親に記録しても、親を送っていなければ、まだ失われうる。
        self.commit(self.repo)
        self.assert_blocked("unpushed", "--disable", "cri")

    def test_blocks_unpushed_branch_that_is_not_checked_out(self):
        cri = self.repo / "KillChordCRI"
        self.git(cri, "checkout", "-q", "-b", "work")
        write(cri / "file.txt", "2\n")
        self.commit(cri)
        self.git(cri, "checkout", "-q", "--detach", "origin/main")
        self.assert_blocked("unpushed", "--disable", "cri")

    def test_allows_recorded_commit_in_shallow_submodule(self):
        # 浅いクローンでは、記録されたコミットがリモートのブランチから辿れないことがある。
        spec = self.repo / SPEC
        recorded = self.git(spec, "rev-parse", "HEAD").strip()
        self.git(spec, "update-ref", "-d", "refs/remotes/origin/HEAD")
        self.git(spec, "update-ref", "-d", "refs/remotes/origin/main")
        self.git(spec, "checkout", "-q", "--detach", recorded)
        self.git(spec, "branch", "-D", "main") if self.git(spec, "branch", "--list", "main").strip() else None
        self.apply("--disable", "spec")
        self.assertFalse((spec / "file.txt").exists())

    def test_purges_cache_only_when_asked(self):
        cache = self.repo / ".git/modules/Sound/CRIAtomCraft"
        self.apply("--disable", "cri")
        self.assertTrue(cache.exists())
        self.apply("--disable", "cri", "--purge-cache")
        self.assertFalse(cache.exists())
        self.assertTrue((self.repo / ".git/modules/Assets/AssetStoreTools/HEAD").exists())
        self.assertFalse(self.states()["cri"]["hasCache"])
        self.apply("--enable", "cri")
        self.assertTrue((self.repo / "KillChordCRI/file.txt").exists())

    def test_blocks_purge_with_stash(self):
        write(self.repo / "KillChordCRI/file.txt", "2\n")
        self.git(self.repo / "KillChordCRI", "stash")
        self.assert_blocked("stash", "--disable", "cri", "--purge-cache")
        self.apply("--disable", "cri")
        self.assert_blocked("stash", "--disable", "cri", "--purge-cache")

    def test_blocks_while_unity_is_open(self):
        lock = self.repo / "KillChordUnity/Temp/UnityLockfile"
        write(lock, "")
        with lock.open("rb"):
            self.assert_blocked("in_use", "--disable", "unity")

    @unittest.skipUnless(os.name == "nt", "Windows ではない")
    def test_ignores_stale_unity_lock_file(self):
        """Unity の強制終了などで残っただけのファイルでは止まらない。"""
        write(self.repo / "KillChordUnity/Temp/UnityLockfile", "")
        self.apply("--disable", "unity", "--dry-run")

    def test_keeps_and_reports_ignored_files(self):
        write(self.repo / "KillChordUnity/Library/cache.bin", "x")
        result = self.apply("--disable", "unity")
        self.assertTrue((self.repo / "KillChordUnity/Library/cache.bin").exists())
        self.assertFalse((self.repo / "KillChordUnity/Assets").exists())
        self.assertTrue(any("Library" in note for note in result["notes"]))
        self.assertEqual("not_installed", self.states()["unity"]["state"])

        write(self.repo / "KillChordCRI/ignored/a.txt", "x")
        result = self.apply("--disable", "cri", "--dry-run")
        self.assertTrue(any("ignored/" in note for note in result["notes"]))

    def test_dry_run_changes_nothing(self):
        result = self.apply("--disable", "unity", "--dry-run")
        self.assertTrue(result["success"])
        self.assertTrue(any("sparse-checkout set --cone" in command for command in result["commands"]))
        self.assertEqual("installed", self.states()["unity"]["state"])
        self.assertFalse(self.settings.exists())

    def test_asks_before_removing(self):
        result = self.conductor("apply", "--disable", "cri", answer="n\n")
        self.assertEqual(4, result.returncode)
        self.assertTrue((self.repo / "KillChordCRI/file.txt").exists())

    def test_reports_missing_access_and_changes_nothing(self):
        self.apply("--disable", "cri", "--purge-cache")
        self.git(self.repo, "config", "-f", ".gitmodules", "submodule.Sound/CRIAtomCraft.url", "../NoSuchRepository")
        self.assertEqual("access_denied", self.states("--check-access")["cri"]["state"])
        result = self.assert_blocked("access_denied", "--enable", "cri", "--disable", "unity")
        self.assertIn("招待", result["blockers"][0]["message"])

    def test_completes_partial_clone_with_only_conductor(self):
        self.repo = self.repo.parent / "light"
        self.git(self.base, "clone", "-q", "--filter=blob:none", "--no-checkout", (self.remotes / "Main").as_uri(), str(self.repo))
        self.git(self.repo, "sparse-checkout", "set", "--cone", "KillChordConductor")
        self.git(self.repo, "checkout", "-q")
        self.assertFalse(self.states()["unity"]["isInstalled"])
        self.apply("--enable", "spec")
        self.assertTrue((self.repo / SPEC / "file.txt").exists())
        self.assertTrue((self.repo / ".github/a.yml").exists())
        self.assertFalse((self.repo / "KillChordUnity").exists())
        self.apply("--enable", "unity")
        self.assertTrue((self.repo / ASSET_STORE_TOOLS / "file.txt").exists())

    def test_fetches_missing_linked_submodule(self):
        self.git(self.repo, "submodule", "deinit", "-f", ASSET_STORE_TOOLS)
        self.assertEqual("incomplete", self.states()["unity"]["state"])
        self.apply("--enable", "unity")
        self.assertEqual("installed", self.states()["unity"]["state"])

    def test_rejects_wrong_selection(self):
        for args in (("--disable", "core"), ("--enable", "nothing"), ("--enable", "cri", "--disable", "cri"), ()):
            self.assertEqual(2, self.conductor("apply", *args, "--yes").returncode, args)


if __name__ == "__main__":
    CONDUCTOR = str(Path(sys.argv[1]).resolve())
    CONFIG_FOLDER = Path(sys.argv[2]).resolve()
    unittest.main(argv=[sys.argv[0], *sys.argv[3:]])
