# Slidev 発表資料テンプレート

`G-Lab成果発表/slidev` および `審査会/slidev` の構成・デザイン・ビルドパイプラインを統合した公式テンプレートです。
`slides.md` を単一ソースとして、**Web 発表版・PDF・常時ループ GIF 版 PPTX・1/2段階クリック再生ワンタイム GIF 版 PPTX** を一括生成できます。

## 新規デッキの作成（クイックスタート）

リポジトリルートから `init_deck.py` を実行して、任意の作業フォルダへ雛形を複製します。

```powershell
python Docs/Presentations/slidev/init_deck.py `
  --dir "C:\work\my-skc-presentation" `
  --title "発表タイトル" `
  --subtitle "サブタイトル" `
  --event "イベント名" `
  --speaker "役職 氏名" `
  --export-name "発表資料_2026"

cd "C:\work\my-skc-presentation"
npm install
npx slidev
```

- 発表画面: `http://localhost:3030`
- 発表者画面（台本・タイマー付き）: `http://localhost:3030/presenter`

> **注意**: `Docs/Presentations/slidev/template/` 自体は共通テンプレート本体です。個別の発表資料は `init_deck.py` で別フォルダに複製してから編集してください。

## 一括ビルド（Web / PDF / PNG / 両 PPTX）

```powershell
# 通常ビルド（Web / PDF / 監査PNG / ワンタイムPPTX / ループPPTX）
python tools/build_all.py

# スライド枚数やメディア配置を変えていない文言・CSS修正のみ（高速化）
python tools/build_all.py --skip-measure

# 派生版（例: slides_short.md を別フォルダ・別ファイル名で書き出す）
python tools/build_all.py --slides slides_short.md --suffix short --base-name "発表資料_短縮版"
```

## 個別コマンド

```powershell
# サンプル図解 GIF の生成（4種一括出力: gif / gif_once / gif_still / gif_last）
python tools/gif/make_gifs_sample.py

# 図解 GIF の視覚情報量を定量計測
python tools/gif/infoload.py gif public/gif docs/gif_infoload.json

# 台本ペース検算（目標: 240〜330 字/分）
python tools/check_script.py slides.md
```

## 同梱レイアウト・CSS クラス一覧

| 用途 | 書き方（`slides.md`） |
| --- | --- |
| 表紙 | `layout: "raw"` + `<Stage no-foot accent="#e6283c">` + `.kv` / `.kv-shade` / `.cover` |
| セクション扉（波形アニメ付き） | `layout: "section"`（`section`, `accent`, `no`, `head`, `sub`） |
| 図解 GIF（1段階／2段階クリック） | `layout: "gif"`（`clicks: 1` or `2`, `gif`, `gif2`, `alt`, `take`, `strong`） |
| 作品紹介＋動画/画像 | `.game`（左 `.game-l` + `.pts` / 右 `.card.game-v`） |
| 数字カード3列＋4柱アジェンダ | `.stats` + `.agenda-bar` |
| 3つの約束カード | `.rules` + `.rule-foot` |
| 実例カード（2列 / 3列 / 2×2） | `.cases.c2` / `.cases.c3` / `.cases.c4` |
| 実画面スクショ＋右2段解説 | `.shot-split`（`.shot-card` + `.shot-side`） |
| マイルストーン（6カード） | `.mile` + `.mc` |
| 写真3列カード | `.future` + `.fcard`（上揃えは `.fthumb.top`） |
| 公式ロゴ4列＋下部バー | `.logo-grid` + `.ux-bar`（透過黒ロゴ対応の明背景 `.logo-box`） |
| まとめ3柱＋お礼 | `.sum` + `.thanks` |
| 裏表紙 QR | `.qr` |

## 必要環境

- **Node.js**（LTS 推奨、`npm install` で `@slidev/cli` と `playwright-chromium` を導入）
- **Python 3.10+**（`pip install pillow python-pptx`）
- **フォント**: `BIZ UDPGothic`（詳細は [assets/README.md](../assets/README.md)）
