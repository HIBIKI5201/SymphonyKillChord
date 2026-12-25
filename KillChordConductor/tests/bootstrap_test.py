"""はじめての取得（Tools/Bootstrap）と、選んだモジュールに従う初期化（Tools/ProjectSetup）を、使い捨てのリポジトリで動かすテスト。

使い方: python bootstrap_test.py <KillChordConductor のフォルダ>
本物のリポジトリ・この PC の設定には触らない。動かせるシェル（bash・PowerShell）の分だけ確かめる。
"""
import json
import os
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

CONFIG_FOLDER = Path()
UNITY_TOOLS = "KillChordUnity/Assets/AssetStoreTools"
SPEC = "Docs/NotionSpecifications"
BASH = shutil.which("bash") if os.name != "nt" else None
POWERSHELL = shutil.which("powershell") or shutil.which("pwsh")


def write(path: Path, text: str) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8")


class BootstrapTest(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        # 場所に日本語・空白が無いことを確かめるスクリプトなので、名前は英数字にする。
        cls.temporary = tempfile.TemporaryDirectory(prefix="conductor-bootstrap-", ignore_cleanup_errors=True)
        cls.base = Path(cls.temporary.name).resolve()
        cls.env = dict(os.environ)
        settings = {"protocol.file.allow": "always", "user.name": "test", "user.email": "test@example.com",
                    "core.autocrlf": "false", "init.defaultBranch": "main"}
        cls.env["GIT_CONFIG_COUNT"] = str(len(settings))
        for index, (key, value) in enumerate(settings.items()):
            cls.env[f"GIT_CONFIG_KEY_{index}"] = key
            cls.env[f"GIT_CONFIG_VALUE_{index}"] = value

        for name in ("Tools", "Cri", "Spec"):
            write(cls.base / "remotes" / name / "file.txt", "1\n")
            cls.commit(cls.base / "remotes" / name)
        main = cls.main = cls.base / "remotes" / "Main"
        shutil.copytree(CONFIG_FOLDER / "Tools/ProjectSetup", main / "KillChordConductor/Tools/ProjectSetup")
        shutil.copy(CONFIG_FOLDER / "modules.json", main / "KillChordConductor/modules.json")
        for path in ("README.md", "KillChordUnity/Assets/a.txt", "Docs/agent/a.md", "資料/メモ.md", ".github/a.yml"):
            write(main / path, f"{path}\n")
        write(main / "KillChordUnity/ProjectSettings/ProjectVersion.txt",
              "m_EditorVersion: 0.0.0f1\nm_EditorVersionWithRevision: 0.0.0f1 (abc)\n")
        cls.git(main, "init", "-q")
        # 環境変数の設定は取得元の側の git には渡らないので、リポジトリに書く（無いと Partial Clone が効かない）。
        cls.git(main, "config", "uploadpack.allowFilter", "true")
        cls.git(main, "config", "uploadpack.allowAnySHA1InWant", "true")
        for name, url, path in (("Assets/AssetStoreTools", "../Tools", UNITY_TOOLS),
                                ("Sound/CRIAtomCraft", "../Cri", "KillChordCRI"), (SPEC, "../Spec", SPEC)):
            cls.git(main, "-c", f"remote.origin.url={main.as_uri()}", "submodule", "--quiet", "add", "--name", name, url, path)
        cls.git(main, "config", "-f", ".gitmodules", f"submodule.{SPEC}.ignore", "all")
        cls.commit(main)

    @classmethod
    def tearDownClass(cls):
        cls.temporary.cleanup()

    @classmethod
    def git(cls, folder: Path, *args: str) -> str:
        result = subprocess.run(["git", *args], cwd=folder, env=cls.env, capture_output=True, text=True, encoding="utf-8")
        if result.returncode != 0:
            raise AssertionError(f"git {args} が失敗: {result.stderr}")
        return result.stdout

    @classmethod
    def commit(cls, folder: Path) -> None:
        cls.git(folder, "init", "-q")
        cls.git(folder, "add", "-A")
        cls.git(folder, "commit", "-q", "-m", "変更")

    def setUp(self):
        self.parent = Path(tempfile.mkdtemp(dir=self.base))
        self.repo = self.parent / "SymphonyKillChord"
        self.settings = self.parent / "settings.json"

    def run_command(self, command: list) -> subprocess.CompletedProcess:
        env = dict(self.env, KILLCHORD_CONDUCTOR_SETTINGS=str(self.settings))
        return subprocess.run(command, env=env, stdin=subprocess.DEVNULL, capture_output=True, text=True,
                              encoding="utf-8", errors="replace")

    def powershell(self, script: str) -> subprocess.CompletedProcess:
        return self.run_command([POWERSHELL, "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", script])

    def bootstrap_bash(self, *args: str):
        script = CONFIG_FOLDER / "Tools/Bootstrap/Get-SymphonyKillChord.command"
        return self.run_command([BASH, str(script), "--parent", str(self.parent), "--url", self.main.as_uri(), *args])

    def bootstrap_powershell(self):
        script = CONFIG_FOLDER / "Tools/Bootstrap/Get-SymphonyKillChord.ps1"
        # .bat・iex と同じく、UTF-8 の文字列として読んで動かす。
        return self.powershell(f"& ([scriptblock]::Create([IO.File]::ReadAllText('{script}'))) "
                               f"-Parent '{self.parent}' -Url '{self.main.as_uri()}' -NoLaunch")

    def assert_light_clone(self, result):
        output = result.stdout + result.stderr
        self.assertTrue((self.repo / "README.md").exists(), output)
        self.assertFalse((self.repo / "KillChordUnity").exists(), output)
        for path in ("Docs/agent/a.md", "資料/メモ.md", ".github/a.yml", "KillChordConductor/modules.json"):
            self.assertTrue((self.repo / path).exists(), path)
        self.assertEqual("", self.git(self.repo, "status", "--porcelain"))
        self.assertEqual("true", self.git(self.repo, "config", "--local", "submodule.recurse").strip())
        self.assertNotIn("bootstrapincomplete", self.git(self.repo, "config", "--local", "--list").lower())
        # Unity の中身は、まだ手元に無い（--missing=print は、無いものに ? を付けて出す）。
        missing = self.git(self.repo, "rev-list", "--objects", "--missing=print", "HEAD")
        blob = self.git(self.main, "rev-parse", "HEAD:KillChordUnity/Assets/a.txt").strip()
        self.assertIn(f"?{blob}", missing)

    def break_after_clone(self):
        """履歴だけを取って止まったところを作る。"""
        self.git(self.parent, "clone", "-q", "--filter=blob:none", "--no-checkout",
                 "-c", "killchord.bootstrapIncomplete=true", self.main.as_uri(), str(self.repo))
        write(self.repo / "README.md", "途中まで書かれた")

    @unittest.skipUnless(BASH, "bash が無い")
    def test_bash_light_clone(self):
        write(self.settings, '{\n  "role": "planner"\n}\n')
        result = self.bootstrap_bash("--modules", "spec")
        self.assert_light_clone(result)
        self.assertEqual(0, result.returncode, result.stdout + result.stderr)
        self.assertEqual({"role": "planner", "modules": "core,spec"}, json.loads(self.settings.read_text(encoding="utf-8")))
        self.assertTrue((self.repo / SPEC / "file.txt").exists())
        self.assertFalse((self.repo / "KillChordCRI/file.txt").exists())

    @unittest.skipUnless(BASH, "bash が無い")
    def test_bash_with_unity(self):
        write(self.settings, '{"modules": "core", "role": "lead"}')
        result = self.bootstrap_bash("--modules", "unity,cri", "--no-setup")
        self.assertEqual(0, result.returncode, result.stdout + result.stderr)
        self.assertTrue((self.repo / "KillChordUnity/Assets/a.txt").exists())
        self.assertEqual({"role": "lead", "modules": "core,unity,cri"}, json.loads(self.settings.read_text(encoding="utf-8")))

    @unittest.skipUnless(BASH, "bash が無い")
    def test_bash_resumes_and_keeps_existing(self):
        self.break_after_clone()
        self.assert_light_clone(self.bootstrap_bash("--modules", "core", "--no-setup"))
        write(self.repo / "README.md", "作業中")
        result = self.bootstrap_bash("--modules", "unity", "--no-setup")
        self.assertEqual(1, result.returncode)
        self.assertEqual("作業中", (self.repo / "README.md").read_text(encoding="utf-8"))
        self.assertFalse((self.repo / "KillChordUnity").exists())

    @unittest.skipUnless(POWERSHELL, "PowerShell が無い")
    def test_powershell_light_clone(self):
        self.assert_light_clone(self.bootstrap_powershell())

    @unittest.skipUnless(POWERSHELL, "PowerShell が無い")
    def test_powershell_resumes_and_keeps_existing(self):
        self.break_after_clone()
        self.assert_light_clone(self.bootstrap_powershell())
        write(self.repo / "README.md", "作業中")
        self.assertIn("[Error]", self.bootstrap_powershell().stdout)
        self.assertEqual("作業中", (self.repo / "README.md").read_text(encoding="utf-8"))

    def light_clone(self, modules: str):
        self.git(self.parent, "clone", "-q", "--no-checkout", self.main.as_uri(), str(self.repo))
        self.git(self.repo, "sparse-checkout", "set", "--cone", "KillChordConductor", "Docs")
        self.git(self.repo, "checkout", "-q")
        if modules:
            write(self.settings, json.dumps({"modules": modules}))

    def assert_setup(self, run):
        """Unity を外したクローンでは、選んだものだけを取り、Unity の確認も KillChordUnity への書き込みもしない。"""
        self.light_clone("core,spec")
        result = run()
        output = result.stdout + result.stderr
        self.assertEqual(0, result.returncode, output)
        self.assertTrue((self.repo / SPEC / "file.txt").exists(), output)
        self.assertFalse((self.repo / "KillChordCRI/file.txt").exists(), output)
        self.assertFalse((self.repo / "KillChordUnity").exists(), output)
        self.assertNotIn("Unity CLI", output)

    def assert_setup_without_selection(self, run):
        """まだ選んでいなければ、前と同じく取れるサブモジュールをすべて取る。"""
        self.light_clone("")
        result = run()
        self.assertEqual(0, result.returncode, result.stdout + result.stderr)
        self.assertTrue((self.repo / "KillChordCRI/file.txt").exists())
        self.assertFalse((self.repo / "KillChordUnity").exists())

    def assert_check_with_unity(self, run):
        """Unity があるクローンでは、設定に無くても AssetStoreTools と Unity を確かめる。"""
        self.git(self.parent, "clone", "-q", self.main.as_uri(), str(self.repo))
        write(self.settings, json.dumps({"modules": "core"}))
        output = run("-Check").stdout
        self.assertIn(f"[Error] サブモジュール {UNITY_TOOLS}", output)
        self.assertIn("[Info ] サブモジュール KillChordCRI", output)
        self.assertIn("[Error] Unity 0.0.0f1", output)

    def setup_bash(self, *args: str):
        return self.run_command([BASH, str(self.repo / "KillChordConductor/Tools/ProjectSetup/Setup-Project.sh"), *args])

    def setup_powershell(self, *args: str):
        script = self.repo / "KillChordConductor/Tools/ProjectSetup/Setup-Project.ps1"
        return self.run_command([POWERSHELL, "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(script), *args])

    @unittest.skipUnless(BASH, "bash が無い")
    def test_setup_bash(self):
        self.assert_setup(self.setup_bash)

    @unittest.skipUnless(BASH, "bash が無い")
    def test_setup_bash_without_selection(self):
        self.assert_setup_without_selection(self.setup_bash)

    @unittest.skipUnless(BASH, "bash が無い")
    def test_setup_bash_with_unity(self):
        self.assert_check_with_unity(self.setup_bash)

    # Setup-Project.ps1 は Windows 専用（%APPDATA% などを読む）。
    @unittest.skipUnless(POWERSHELL and os.name == "nt", "Windows ではない")
    def test_setup_powershell(self):
        self.assert_setup(self.setup_powershell)

    @unittest.skipUnless(POWERSHELL and os.name == "nt", "Windows ではない")
    def test_setup_powershell_without_selection(self):
        self.assert_setup_without_selection(self.setup_powershell)

    @unittest.skipUnless(POWERSHELL and os.name == "nt", "Windows ではない")
    def test_setup_powershell_with_unity(self):
        self.assert_check_with_unity(self.setup_powershell)


if __name__ == "__main__":
    CONFIG_FOLDER = Path(sys.argv.pop(1)).resolve()
    unittest.main(verbosity=2)
