# 共通素材・フォント（assets）

発表資料の表紙やテンプレートで共通利用する軽量素材を置くフォルダです。

## 収録ファイル

| ファイル | 用途 | 備考 |
| --- | --- | --- |
| `key_visual.jpg` | 表紙・裏表紙のキービジュアル背景 | G-Lab 成果発表・審査会 LT で共通使用している公式 KV（約 250KB） |

## フォント（BIZ UDPGothic）の入手方法

本テンプレートの標準フォントは **BIZ UDPGothic**（Regular / Bold）です。フォントファイル本体（約 9MB）はリポジトリ肥大化を防ぐため Git には含めていません。

### PowerPoint 版を使う場合
- Windows 10 / 11 環境では「BIZ UDPゴシック」が標準または Windows オプション機能（「日本語補助フォント」）で利用可能です。
- インストールされていない場合は [Google Fonts: BIZ UDPGothic](https://fonts.google.com/specimen/BIZ+UDPGothic) から `BIZUDPGothic-Regular.ttf` と `BIZUDPGothic-Bold.ttf` をダウンロードし、右クリック →「インストール」してください。

### Slidev 版を使う場合
- `python Docs/Presentations/slidev/init_deck.py` で新規デッキを作成する際、ローカル環境に `BIZUDPGothic-Regular.ttf` / `BIZUDPGothic-Bold.ttf` が見つかれば自動で `public/fonts/` へコピーされます。
- 自動コピーされなかった場合は、Google Fonts から取得した 2 ファイルを新規デッキの `public/fonts/` へ配置してください。

## 素材の置き方ルール

- 大きな動画（`.mp4`）・高解像度画像・個別発表専用の写真は、`Docs/Presentations/` のテンプレート内にはコミットせず、各自の発表資料フォルダ（または共有ドライブ）の `public/img/`・`public/video/` に配置してください。
- 個人連絡先や非公開 Drive の ID・URL など秘密情報はリポジトリに置かないでください。
