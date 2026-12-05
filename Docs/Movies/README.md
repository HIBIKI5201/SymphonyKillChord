# Docs/Movies

研修動画などの解説動画を、台本から作るための一式。
MP4 はリポジトリに入れず YouTube に上げ、URL を Notion の該当ページに載せて参照する。

## 構成

```
Docs/Movies/
├── README.md            … このファイル（制作フロー）
├── tools/               … 台本 → 音声 → MP4 → YouTube のスクリプト
│   ├── init_project.py  … 新規プロジェクト雛形生成（--fetch-notion-gifs 対応）
│   ├── slide_kit.py     … 共通スライド部品・レイアウト境界チェック
│   ├── glossary.json    … 英単語・固有名詞の共通読み辞書
│   ├── check_project.py … 素材解像度・未変換英単語のビルド前チェック
│   ├── build.py         … 合成・MP4 書き出し・アップロードの一括実行
│   └── upload_youtube.py… YouTube 限定公開アップロード
├── template/            … YMM4（ゆっくりMovieMaker4）v4.57 のベースプロジェクト
├── projects/<名前>/     … 動画1本分。コミットするのはここ
│   ├── script.txt       … 台本
│   ├── assets/          … スライド画像・GIF
│   ├── project.json     … YouTube のタイトル・説明・公開設定と、アップロード後の URL
│   └── make_assets.py   … 素材を作るスクリプト（slide_kit 利用可）
├── output/<名前>/       … 音声・MP4・.ymmp の書き出し先（Git の管理外）
└── .secrets/            … YouTube の OAuth クライアントとトークン（Git の管理外）
```

プロジェクト名は英小文字のケバブケース（例: `training-02-pure-class`）。

## 制作フロー

1. **雛形作成** — 新しく動画を作るときは `init_project.py` で土台を作る（Notion の GIF 添付も自動で落とせる）。

   ```powershell
   python Docs/Movies/tools/init_project.py training-06-combo-hud --title "Symphony Kill Chord 新規メンバー研修 第6章 ..." --notion-page-id <PAGE_ID> --fetch-notion-gifs
   ```

2. **台本と素材** — `projects/<名前>/` の `script.txt` と `make_assets.py`（`slide_kit.SlideDeck`）を編集し、素材生成と事前チェックを行う。

   ```powershell
   python Docs/Movies/projects/<名前>/make_assets.py
   python Docs/Movies/tools/check_project.py <名前>
   ```

3. **音声 → MP4** — VOICEVOX を起動してから、次を実行する。

   ```powershell
   python Docs/Movies/tools/build.py training-02-pure-class
   ```

   `output/<名前>/<名前>.mp4` ができる。音声は台本が変わったセリフだけ作り直す。
4. **確認** — MP4 を見て、読み間違いは台本の `{表示|読み}` か `tools/glossary.json` で直し、3. をやり直す。
5. **YouTube** — `--upload` を付けて実行するか、`upload_youtube.py` を単体で実行する。
   URL が `project.json` に記録され、MP4 は `output` から消える。
6. **コミット** — `project.json`（URL 入り）と台本・素材をコミットする。
7. **Notion** — 動画の URL を、`project.json` の `notion_page_id` のページに載せる。

YMM4 で手直ししたいときは `build.py <名前> --ymmp`（または `make_ymmp.py`）で
`output/<名前>/<名前>.ymmp` を作って開く。中の画像パスは PC ごとの絶対パスなので、.ymmp はコミットしない。
手直しした内容を残したいときは、台本・素材の側に反映する。

### 台本の書式

```text
# コメント
[画像: title.png]
四国めたん: 第2章は「ピュアクラス」よ。
ずんだもん: {MonoBehaviour|モノビヘイビア}を継承しないのだ？
[間: 1.0]
```

| 書き方 | 意味 |
| --- | --- |
| `キャラ名: セリフ` | 1 セリフ。キャラは `tools/movie_common.py` の `SPEAKERS` に登録したもの |
| `{表示|読み}` | 字幕は「表示」、音声は「読み」を使う。未指定の英単語は `tools/glossary.json` が自動適用される |
| `[画像: ファイル名]` | ここから次の `[画像]` まで、`assets/` のその画像を全画面に出す（GIF はループ） |
| `[間: 秒]` | 無音の間 |

いまの話者は 四国めたん（解説、VOICEVOX スタイル 2）と ずんだもん（聞き手、スタイル 3）。

## 準備（PC ごとに1回）

- Python 3.10 以上で `pip install -r Docs/Movies/tools/requirements.txt`（ffmpeg も入る）
- [VOICEVOX](https://voicevox.hiroshiba.jp/) をインストールする。エンジンは起動中だけ `http://127.0.0.1:50021` で応答する
- YMM4 で手直しする人だけ、YMM4 v4.57 を入れ、VOICEVOX 連携とキャラ「ずんだもん」「四国めたん」を登録する

## YouTube の準備（アップロードする人が1回）

1. [Google Cloud コンソール](https://console.cloud.google.com/) でプロジェクトを作り、「YouTube Data API v3」を有効にする。
2. 「OAuth 同意画面」を「外部」で作り、アップロードする Google アカウントをテストユーザーに入れる。
   公開ステータスが「テスト」のままだと、許可が 7 日で切れて毎回ログインし直しになる。「本番環境」にしておく。
3. 「認証情報」で OAuth クライアント ID（種類は「デスクトップ アプリ」）を作り、JSON を
   `Docs/Movies/.secrets/client_secret.json` として保存する。
4. 初回の `upload_youtube.py` でブラウザが開くので、アップロード先のチャンネルのアカウントで許可する。
5. Google の審査（YouTube API Services の Audit and Quota Extension Form）を申請する。
   審査を通るまで、API で上げた動画は非公開に固定される。研修動画は `project.json` の `privacy` を `unlisted`（限定公開）にしている。

API の上限は 1 日 10,000 ユニットで、1 本のアップロードに 1,600 ユニット使う（1 日 6 本まで）。

## 利用条件

- VOICEVOX はキャラごとに規約がある。動画の説明欄に「VOICEVOX:ずんだもん」「VOICEVOX:四国めたん」を書く（`project.json` の `description` に入れてある）。
- YMM4 で書き出す場合、収益化・商用利用は YMM4 の別ライセンスが要ることがある。`render_video.py` で書き出す場合は YMM4 を使わない。
