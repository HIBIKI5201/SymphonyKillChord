# ホームページ

『Symphony Kill Chord』の公式ホームページ。[Astro](https://docs.astro.build) で作り、GitHub Pages で公開する。

## 試す

Node.js 22.12 以上が必要。

- Windows: `dev.bat` をダブルクリックする
- macOS: `dev.command` を Finder でダブルクリックする（ターミナルからなら `./dev.command`）
- Linux: ターミナルで `./dev.command` を実行する

初回は依存パッケージを入れてから、開発サーバーがバックグラウンドで起動し、ブラウザでホーム画面が開く。終了するときは、このフォルダーで `npm run astro -- dev stop` を実行する。

## コマンド

このフォルダーで実行する。

| コマンド | 内容 |
| --- | --- |
| `npm install` | 依存パッケージを入れる |
| `npm run dev` | 開発サーバーを起動する |
| `npm run build` | 公開用のファイルを `dist/` に作る。続けて `scripts/clean-dist-assets.mjs` が動く |
| `npm run preview` | 作った `dist/` を手元で表示する |

## 公開の流れ

`main` に push すると、`[CI/CD] Deploy Astro to GitHub Pages`（`.github/workflows/HomePageDeploy.yml`）がビルドして GitHub Pages へ配備する。`develop` へマージしただけでは公開されない。

## お知らせを足す

`src/content/news/` に Markdown を1件1ファイルで置く。ファイル名が記事の URL（`news/<ファイル名>`）になり、一覧には日付の新しい順に並ぶ。

```markdown
---
title: 記事の題名
date: '2026-09-19'
links:
  - label: リンクの表示名
    href: https://example.com
---

本文
```

- `date` は `YYYY-MM-DD` で書く
- `links` は省いてよい。記事の末尾に並び、別タブで開く

## フォルダの構成

| 場所 | 内容 |
| --- | --- |
| `src/pages/` | ページ。ファイル名が URL になる |
| `src/components/` | ページの部品 |
| `src/layouts/` | 全ページ共通の枠 |
| `src/content/news/` | お知らせの本文 |
| `src/data/` | キャラクター・スキル・ゲーム紹介のデータ |
| `src/assets/` | ビルド時に処理する画像・アイコン |
| `src/styles/` | 色などの共通の値 |
| `public/` | そのまま配るファイル（ファビコン・動画） |
| `scripts/` | ビルド後に動くスクリプト |
