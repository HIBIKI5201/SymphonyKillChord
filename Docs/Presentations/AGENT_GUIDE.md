# AI エージェント向け 発表資料制作ガイド

この文書は、AI エージェントが `Symphony Kill Chord` の発表資料を **テンプレート準拠・高品質・再現可能** に制作するための手順書です。
デザイン定数の正本は [`design-tokens.json`](design-tokens.json)、人間向けの全体案内は [`README.md`](README.md) を参照してください。

## 1. 着手前に確定する 3 項目

依頼に不足がある場合は、作り始める前にユーザーへ確認する（または前提を明示して合意を取る）。

1. **聞き手（Audience）**: 審査員 / 新入生 / 協賛企業 / チームメンバーなど
2. **ゴール（Call to Action）**: 興味を持つ / 試遊する / 明日からマネする / 承認するなど
3. **尺・形式・出力先**: 持ち時間（分）、出力形式（Slidev 一式 / PPTX のみ）、作業フォルダパス

## 2. ワークフロー選択

- **Slidev 制作（推奨・デフォルト）**: Web / PDF / 常時ループ GIF 版 PPTX / ワンタイム（1・2段階クリック）GIF 版 PPTX を単一ソース `slides.md` から一括生成したい場合。
  - 雛形生成:
    ```powershell
    python Docs/Presentations/slidev/init_deck.py `
      --dir "<出力先フォルダ>" `
      --title "<タイトル>" `
      --subtitle "<サブタイトル>" `
      --event "<イベント名>" `
      --speaker "<発表者>" `
      --export-name "<出力ベース名>"
    ```
  - **禁止**: `Docs/Presentations/slidev/template/` を個別発表の内容で直接書き換えない。必ず `init_deck.py` で別フォルダへ展開する。
- **PowerPoint 直接編集（`.pptx`）**: ユーザーが PowerPoint 上で直接手直ししたい場合。
  - `Docs/Presentations/pptx/SKC_Presentation_Template.pptx` を作業先へコピーし、`python-pptx` または手編集で差し替える。
  - 新規にプログラム生成する場合は `design-tokens.json` と `Docs/Presentations/pptx/generate_pptx_template.py` のヘルパー設計に合わせる。

## 3. 構成と情報量の設計ルール

- **目次は 3〜4 柱**に絞り、導入（表紙 → 節扉 → 作品紹介 → 規模/目次）とまとめ（3つの鍵 → お礼/QR）で挟む。
- **2 ステップリズム**: 「やったこと・仕組み（図解 GIF 1 枚）」→「実例（ツール名・施策名・実数値 1 枚）」を対にして配置する。
- **1 スライド 1 メッセージ**: `h1.t` に結論を 1 文で書き、カードや図解はその根拠にする。
- **セクション扉（`layout: "section"`）**: 5 秒程度で通過するリズム切り替えとして使う。
- **台本フォーマット**: 各スライド末尾に必ず HTML コメントで記述する。
  ```html
  <!--
  【MM:SS〜MM:SS】読み上げ台本をここに書く。
  -->
  ```
  - 目標速度: **240〜330 字/分**（GIF を見ながら話すスライドは **210〜260 字/分**）。
  - `export_notes.py` と `build_pptx.py` は `<!-- ... -->` の終端境界でスライドとノートを 1 対 1 対応させるため、コメント抜けを作らない。

## 4. レイアウト・メディア配置の注意点

- **図解 GIF（`layout: "gif"`）**:
  - `tools/gif/gifkit.py` を使い、2× スーパーサンプリング（`1280×640`）で `gif/`・`gif_once/`・`gif_still/`・`gif_last/` の 4 種を同時出力する。
  - `gif_once/` は先頭の連続静止フレームが 1 コマ（`0.05s`）に自動トリムされ、クリック即開始になる。
  - Before/After や NG/OK 比較は `XXa_*.gif`（前半）と `XXb_*.gif`（後半）に分離し、`clicks: 2` + `gif` + `gif2` を指定する（ループ版 PPTX は合体版 `XX_*.gif` が `public/gif/` にあれば自動採用する）。
  - 情報量過密を防ぐため `python tools/gif/infoload.py gif public/gif docs/gif_infoload.json` で計測し、同時コンポーネント数を 3〜4 以内に抑える。
- **実画面スクショ（`.shot-split`）**: 左 `1.42fr` に大きく実画面、右 `1fr` に 2 段の解説カード。
- **写真 3 列（`.future`）**: 管理画面など上端タイトルを欠けさせたくない画像は `.fthumb.top` を使う。
- **公式ロゴ 4 列（`.logo-grid`）**: 透過黒ロゴは明るい枠 `.logo-box`（`#f6f7fb`）に載せ、`max-height: 88px; overflow: hidden` で縦はみ出しを防ぐ。
- **PowerPoint の制約**: PPTX 上の GIF は再クリックで 0 秒目へ巻き戻せない。再クリック頭出しが必要な本番は Slidev（`npx slidev`）を案内する。

## 5. ビルドとよくあるハマり回避

```powershell
# 依存導入（初回のみ）
npm install

# 一括ビルド（Web / PDF / 監査PNG / ワンタイムPPTX / ループPPTX）
python tools/build_all.py

# 派生版を別出力（元データを壊さない）
python tools/build_all.py --slides slides_short.md --suffix short --base-name "発表資料_短縮版"
```

- **動画埋め込み時のタイムアウト回避**: `npx slidev export` には必ず `--wait-until load --timeout 90000 --wait 1200` を付ける（`build_all.py` は既定で付与済み）。
- **入場アニメーション途切れ回避**: `--wait 800` だと `.up.d3` / `.up.d4` が半透明のまま撮られることがあるため `--wait 1200` 以上を使う。
- **`--range` 単発書き出しの罠**: `slidev export --format png --range N` は出力先フォルダの既存 PNG を全削除する。PPTX ビルド前は必ず全ページ出力する。
- **OOXML 順序**: PPTX の `<p:transition>` は必ず `<p:timing>` の前に置く（`build_pptx.py` で保証済み）。

## 6. 完了前の必須検証チェックリスト

1. **台本ペース検算**: `python tools/check_script.py slides.md` を実行し、合計時間と `[速め!]` 警告を確認・調整したか。
2. **GIF 開始タイミングと情報量**: `public/gif_once/*.gif` が 0.05s（frame 1）で動き出し、`infoload.py` で過密がないか。
3. **視覚目視確認**: `docs/audit_slides/<N>.png` の新規・変更ページを画像として開き、文字はみ出し・ロゴ枠外れ・アニメーション途切れがないか。
4. **PPTX 整合確認**: ワンタイム版 PPTX の `gif-once*` シェイプとクリックタイミング、ノート枚数（スライド枚数と一致）を確認したか。
5. **秘密情報チェック**: リポジトリへコミットするファイルに、非公開 Drive ID・個人メールアドレス・認証情報・巨大な一時成果物（`node_modules/` 等）が含まれていないか。
