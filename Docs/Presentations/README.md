# Symphony Kill Chord 発表資料テンプレート

`G-Lab成果発表` および `審査会（サウンド同期LT）` の 2 つの公式発表資料から抽出した、**Symphony Kill Chord 共通の発表資料テンプレート体制**です。
チームメンバー誰でも・どの AI エージェントでも、統一されたデザインと伝わる構成で発表資料を作成できます。

## どの作り方を選ぶか

| 方式 | 向いている人・場面 | テンプレート場所 |
| --- | --- | --- |
| **PowerPoint 直接編集版（`.pptx`）** | デザイナー・プランナー・まず手軽に作りたい人、共同編集したいとき | [`pptx/SKC_Presentation_Template.pptx`](pptx/SKC_Presentation_Template.pptx)（[使い方](pptx/README.md)） |
| **Slidev 版（Markdown → Web / PDF / 両 PPTX）** | エンジニア・AI エージェントと作る人、カスタム図解 GIF・1/2段階クリック再生・台本ペース検算まで一気通貫でやりたいとき | [`slidev/template/`](slidev/template/)（[使い方](slidev/README.md)） |

## クイックスタート

### 1. PowerPoint でそのまま作る
1. [`pptx/SKC_Presentation_Template.pptx`](pptx/SKC_Presentation_Template.pptx) を作業フォルダへコピーしてリネームする。
2. 必要なレイアウト（全 12 種）を複製し、テキスト・画像・スピーカーノートを差し替える。
3. フォント **BIZ UDPGothic** が無い場合は [assets/README.md](assets/README.md) を参照して導入する。

### 2. Slidev で新規デッキを作る
```powershell
python Docs/Presentations/slidev/init_deck.py `
  --dir "C:\work\my-skc-deck" `
  --title "発表タイトル" `
  --subtitle "サブタイトル" `
  --event "イベント名" `
  --speaker "役職 氏名" `
  --export-name "発表資料_2026"

cd "C:\work\my-skc-deck"
npm install
npx slidev               # プレビュー（発表者画面: http://localhost:3030/presenter）
python tools/build_all.py # Web / PDF / ワンタイムPPTX / ループPPTX を一括生成
```

### 3. AI エージェントに資料作成を頼む
このリポジトリの共通スキル（[`.agents/skills/skc-presentation-deck/SKILL.md`](../../.agents/skills/skc-presentation-deck/SKILL.md)）と [AGENT_GUIDE.md](AGENT_GUIDE.md) が整備されています。以下のように依頼すると、テンプレートに沿って構成・台本・図解 GIF・ビルドまで進められます。

> 例：「`Docs/Presentations/` のテンプレートを使って、〇〇向けの 10 分発表資料を Slidev で作って。出力先は `C:\work\lt-deck`。ゴールは試遊してもらうこと。」

## 共通デザイン規約

色の正本は [`design-tokens.json`](design-tokens.json) に定義しています。

- **画面比率**: `16:9`（`1280 × 720` / `13.333 × 7.5 in`）
- **背景**: ダークネイビー `#0e0f14`（パネル `#1a1c24` / `#15161d`）
- **フォント**: `BIZ UDPGothic`（Regular / Bold）
- **セクション別アクセントカラー（7色）**:
  - `#e6283c`（Red / SKCレッド）: 表紙・まとめ・最重要テーマ
  - `#3ec8f0`（Cyan）: 導入・作品紹介
  - `#ff8a1f`（Orange）: ルール・体制・課題提起
  - `#3ddc84`（Green）: 仕組み・ツール・技術・成果
  - `#3b6cff`（Blue）: 情報設計・ドキュメント・分析
  - `#a65cff`（Purple）: 実践・展示・今後の展望
  - `#ffd21f`（Yellow）: 強調ハイライト・注意喚起

## 伝わる構成の原則

1. **先に「誰に・何を・何分で」を決める**: 目次は 3〜4 柱に絞る。
2. **結論先出し**: スライド見出しに 1 メッセージの結論を書き、カードや図解をその根拠にする。
3. **2 ステップリズム**: 「やったこと（概念図解 1 枚）」→「実例（具体ツール名・数値 1 枚）」を対にする。
4. **台本と尺を守る**: スピーカーノートに `【MM:SS〜MM:SS】` 形式で台本を書き、読み上げ速度は **240〜330 字/分**（GIF 解説中は 210〜260 字/分）に収める。

## ディレクトリ構成

```text
Docs/Presentations/
├── README.md                          … このファイル（総合ガイド）
├── AGENT_GUIDE.md                     … AI エージェント向け制作・検証マニュアル
├── design-tokens.json                 … 色・フォント・余白・ペースの機械可読正本
├── assets/
│   ├── README.md                      … 共通素材・BIZ UDPGothic フォント導入手順
│   └── key_visual.jpg                 … 表紙用公式キービジュアル
├── pptx/
│   ├── README.md                      … PowerPoint テンプレートの使い方
│   ├── SKC_Presentation_Template.pptx … 編集可能 PowerPoint テンプレート（全12レイアウト）
│   └── generate_pptx_template.py      … design-tokens.json からのテンプレート再生成スクリプト
└── slidev/
    ├── README.md                      … Slidev テンプレートの使い方・コマンド一覧
    ├── .gitignore                     … 作業フォルダ用の Git 除外設定
    ├── init_deck.py                   … 新規 Slidev デッキ雛形生成 CLI
    └── template/                      … Slidev テンプレート本体（layouts / components / styles / tools）
```

> **運用ルール**: 個別の発表資料（巨大な動画・生成 PDF/PPTX・`node_modules/` 等）は、このテンプレートフォルダ内に直接作らず、別の作業フォルダまたは共有ドライブへ `init_deck.py` やファイルコピーで展開して制作してください。
