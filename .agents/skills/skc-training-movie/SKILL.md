---
name: skc-training-movie
description: Create and verify Symphony Kill Chord training videos in Docs/Movies using init_project.py, slide_kit.py, glossary.json, check_project.py, and build.py. Use when creating or updating training/tutorial videos and embedding YouTube links in Notion.
---

# SKC Training Movie

Symphony Kill Chord の研修動画・解説動画（`Docs/Movies/`）を、共通テンプレートと事前検証ツールを使って作成・公開するための手順スキル。

## 参照先

- ワークフロー全体の説明: [Docs/Movies/README.md](../../../Docs/Movies/README.md)
- 共通読み辞書: [Docs/Movies/tools/glossary.json](../../../Docs/Movies/tools/glossary.json)
- 共通スライド部品: [Docs/Movies/tools/slide_kit.py](../../../Docs/Movies/tools/slide_kit.py)
- Notion 更新ルール: [skc-notion-spec-write](../skc-notion-spec-write/SKILL.md)

## 制作手順

1. **雛形生成**（Notion に添付 GIF がある場合は `--fetch-notion-gifs` を付ける）:
   ```powershell
   python Docs/Movies/tools/init_project.py <kebab-name> --title "<タイトル>" --notion-page-id <PAGE_ID> --fetch-notion-gifs
   ```
2. **台本とスライド作成**:
   - `script.txt` を作成（四国めたん＝解説、ずんだもん＝聞き手）。
   - `glossary.json` に載っている用語はそのまま記述してよい（必要なら `{表示|読み}` で個別上書き、または `glossary.json` へ追記）。
   - `make_assets.py` では `slide_kit.SlideDeck`（`title_slide`, `bullets_slide`, `table_slide`, `code_slide`, `compare_slide`, `credit_slide`）を使い、`deck.verify_all()` で下部字幕セーフエリア（`Y <= 840`）と横枠はみ出しを検証する。
3. **生成・事前チェック**:
   ```powershell
   python Docs/Movies/projects/<kebab-name>/make_assets.py
   python Docs/Movies/tools/check_project.py <kebab-name>
   ```
   - `WARN` に出た読み未変換の英単語を確認し、`glossary.json` または `{表示|読み}` で補う。
4. **合成・MP4ビルド・YouTube アップロード**（VOICEVOX を起動した状態で実行）:
   ```powershell
   python Docs/Movies/tools/build.py <kebab-name> --upload
   ```
   - YouTube Data API v3 の日次クォータ（10,000 ユニット / 1本あたり 1,600 ユニット）により、**1日あたり最大 6 本まで**。
5. **Notion ページへの動画埋め込み**:
   - `NotionMarkdownWriter.exe pull` で対象ページを取得し、先頭 `</callout>` の直後・`---` の直前に以下を挿入する：
     ```markdown
     **🎤 この章の解説動画（約<分>分）**
     <video src="https://www.youtube.com/watch?v=<video_id>"></video>
     ```
   - 必ず `skc-notion-spec-write` に従い **dry-run（`--confirm` なし）** の差分を提示し、ユーザー承認後に `--confirm` を付けて反映する。
