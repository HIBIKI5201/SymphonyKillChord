---
name: skc-presentation-deck
description: Create or update Symphony Kill Chord presentation decks (Slidev or PowerPoint) using Docs/Presentations templates, design tokens, animated GIF tools, and pacing/visual audits. Use when asked to make slides, LT decks, pitch decks, or update presentation templates.
---

# SKC Presentation Deck

Symphony Kill Chord の公式発表資料テンプレート（`Docs/Presentations/`）を使って、Slidev デッキまたは PowerPoint（`.pptx`）資料を制作・更新するための入口スキル。

## 必須参照先

- 総合ガイド・デザイン規約: [Docs/Presentations/README.md](../../../Docs/Presentations/README.md)
- AI エージェント向け制作・検証手順: [Docs/Presentations/AGENT_GUIDE.md](../../../Docs/Presentations/AGENT_GUIDE.md)
- デザイン定数の正本: [Docs/Presentations/design-tokens.json](../../../Docs/Presentations/design-tokens.json)

## モード別の入口

- **Slidev で新規デッキを作る（Web / PDF / ループPPTX / ワンタイムPPTX 一括生成）**:
  - `python Docs/Presentations/slidev/init_deck.py --dir "<出力先>" --title "..." --subtitle "..." --event "..." --speaker "..." --export-name "..."`
  - 詳細コマンド: [Docs/Presentations/slidev/README.md](../../../Docs/Presentations/slidev/README.md)
- **PowerPoint（`.pptx`）を直接編集・生成する**:
  - 雛形: `Docs/Presentations/pptx/SKC_Presentation_Template.pptx`（必ず別フォルダへコピーして編集）
  - 詳細: [Docs/Presentations/pptx/README.md](../../../Docs/Presentations/pptx/README.md)

## 必須条件

1. 着手前に「聞き手・ゴール・尺と出力先」を確定する。
2. `Docs/Presentations/slidev/template/` や `SKC_Presentation_Template.pptx` の本体を個別発表の内容で上書きしない。
3. 完了前に `AGENT_GUIDE.md` の検証チェックリスト（台本ペース検算 `check_script.py`、GIF 開始タイミング・情報量、監査 PNG の目視確認、PPTX 整合確認）を実施する。
