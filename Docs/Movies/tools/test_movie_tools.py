"""Docs/Movies/tools 用の自動テスト。"""
import json
import os
import subprocess
import sys
import tempfile
import unittest
from PIL import Image

TOOLS_DIR = os.path.dirname(os.path.abspath(__file__))
if TOOLS_DIR not in sys.path:
    sys.path.insert(0, TOOLS_DIR)

import check_project
import movie_common
import slide_kit


class GlossaryTests(unittest.TestCase):
    def test_explicit_ruby_takes_precedence(self):
        glossary = {"MonoBehaviour": "モノビヘイビア", "Unity": "ユニティ"}
        text = "{MonoBehaviour|カスタム読み}とUnityとMonoBehaviourを学ぶ"
        self.assertEqual(
            movie_common.apply_glossary(text, glossary),
            "カスタム読みとユニティとモノビヘイビアを学ぶ",
        )

    def test_longer_match_and_ascii_boundaries(self):
        glossary = movie_common.load_glossary()
        text = "readonly ref structのDTOをinで受け取り、beginやdomainNameはそのまま、Domainは置換する"
        out = movie_common.apply_glossary(text, glossary)
        self.assertIn("リードオンリー・レフ・ストラクトのディーティーオーをインで受け取り", out)
        self.assertIn("beginやdomainNameはそのまま", out)
        self.assertIn("ドメインは置換する", out)

    def test_existing_voice_caches_unchanged(self):
        checked = 0
        for name in sorted(os.listdir(movie_common.PROJECTS_DIR)):
            idx_path = os.path.join(movie_common.OUTPUT_DIR, name, "voices", "index.json")
            if not os.path.exists(idx_path):
                continue
            with open(idx_path, encoding="utf-8") as f:
                cached = json.load(f)
            voices = [
                e for e in movie_common.parse_script(
                    os.path.join(movie_common.PROJECTS_DIR, name, "script.txt")
                )
                if e[0] == "voice"
            ]
            self.assertEqual(len(cached), len(voices), name)
            for i, (c, v) in enumerate(zip(cached, voices)):
                self.assertEqual(c["reading"], v[3], f"{name}[{i}]")
            checked += 1
        self.assertGreaterEqual(checked, 1)


class SlideKitTests(unittest.TestCase):
    def test_standard_slides_render_and_pass_layout_check(self):
        with tempfile.TemporaryDirectory() as tmp:
            deck = slide_kit.SlideDeck(tmp, "第99章 テスト", strict=True)
            deck.title_slide("title.png", "第99章 テスト", "サブタイトル")
            deck.bullets_slide(
                "bullets.png",
                "箇条書き",
                [("項目1", "説明1"), ("項目2", "説明2"), ("項目3", "説明3")],
                lead="リード文",
                footer="フッター",
            )
            deck.table_slide(
                "table.png",
                "比較表",
                ["列A", "列B", "列C"],
                [["Domain", "ピュア", "ルール"], ["View", "Unity", "表示"]],
                col_ratios=[0.25, 0.25, 0.5],
                note=("注意", "本文テキスト"),
            )
            deck.code_slide(
                "code.png",
                "コード解説",
                ["public class Sample", "{", "    public int Value { get; }", "}"],
                notes=[("ポイント1", "解説1"), ("ポイント2", "解説2")],
                source_path="Assets/Scripts/Sample.cs",
                hl={0},
            )
            deck.compare_slide(
                "compare.png",
                "まとめ",
                {"title": "左", "lines": ["A", "B"]},
                {"title": "右", "lines": ["C", "D"], "color": slide_kit.COLORS["PU"]},
                footer="まとめフッター",
            )
            deck.credit_slide("credit.png")
            deck.verify_all()

            for fn in ("title.png", "bullets.png", "table.png", "code.png", "compare.png", "credit.png"):
                with Image.open(os.path.join(tmp, fn)) as im:
                    self.assertEqual(im.size, (1920, 1080))

    def test_safe_area_violation_raises_when_strict(self):
        with tempfile.TemporaryDirectory() as tmp:
            deck = slide_kit.SlideDeck(tmp, "テスト", strict=True)
            c = deck.new_slide("はみ出し検証", filename="bad.png")
            c.text((100, slide_kit.SAFE_Y - 10), "字幕エリアに被る文字列", size=32)
            deck.save(c, "bad.png")
            with self.assertRaises(RuntimeError):
                deck.verify_all()


class InitAndCheckProjectTests(unittest.TestCase):
    def test_init_project_generates_runnable_and_checkable_project(self):
        with tempfile.TemporaryDirectory() as tmp:
            cmd = [
                sys.executable,
                os.path.join(TOOLS_DIR, "init_project.py"),
                "training-99-sample",
                "--title",
                "Symphony Kill Chord 新規メンバー研修 第99章 サンプル",
                "--notion-page-id",
                "00000000-0000-0000-0000-000000000000",
                "--out-root",
                tmp,
            ]
            subprocess.run(cmd, check=True)

            proj_dir = os.path.join(tmp, "training-99-sample")
            subprocess.run([sys.executable, os.path.join(proj_dir, "make_assets.py")], check=True)

            errors, warnings, summary = check_project.check_one(
                "training-99-sample", root=tmp, strict_ascii=True
            )
            self.assertEqual(errors, [])
            self.assertEqual(warnings, [])
            self.assertGreaterEqual(summary["voices"], 1)
            self.assertEqual(summary["images"], 4)


if __name__ == "__main__":
    unittest.main()
