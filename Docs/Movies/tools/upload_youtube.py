"""書き出した MP4 を YouTube にアップロードし、URL を projects/<名前>/project.json に記録する。

使い方:  python Docs/Movies/tools/upload_youtube.py <プロジェクト名> [--keep] [--new]
前提:    Docs/Movies/.secrets/client_secret.json（Google Cloud の OAuth クライアント。README の手順で作る）
         初回はブラウザが開くので、アップロード先の YouTube アカウントでログインして許可する。
         許可の結果は .secrets/youtube_token.json に保存され、2回目からはそのまま使う。
公開設定: project.json の "privacy"（unlisted / private / public）。API プロジェクトが Google の審査を
         通るまでは、YouTube 側で非公開に固定される。
アップロードが済んだら output の MP4 を消す（--keep で残す）。
"""
import argparse
import datetime
import os

from movie_common import SECRETS_DIR, load_meta, output_dir, save_meta

SCOPES = ["https://www.googleapis.com/auth/youtube.upload"]
CLIENT_SECRET = os.path.join(SECRETS_DIR, "client_secret.json")
TOKEN = os.path.join(SECRETS_DIR, "youtube_token.json")


def credentials():
    try:
        from google.auth.transport.requests import Request
        from google.oauth2.credentials import Credentials
        from google_auth_oauthlib.flow import InstalledAppFlow
    except ImportError:
        raise SystemExit("Google のライブラリが無い。pip install -r Docs/Movies/tools/requirements.txt を実行する")
    creds = Credentials.from_authorized_user_file(TOKEN, SCOPES) if os.path.exists(TOKEN) else None
    if creds and creds.expired and creds.refresh_token:
        creds.refresh(Request())
    if not creds or not creds.valid:
        if not os.path.exists(CLIENT_SECRET):
            raise SystemExit(f"{CLIENT_SECRET} が無い。Docs/Movies/README.md の「YouTube の準備」を行う")
        creds = InstalledAppFlow.from_client_secrets_file(CLIENT_SECRET, SCOPES).run_local_server(port=0)
    os.makedirs(SECRETS_DIR, exist_ok=True)
    with open(TOKEN, "w", encoding="utf-8") as f:
        f.write(creds.to_json())
    return creds


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("project")
    ap.add_argument("--keep", action="store_true", help="アップロード後も MP4 を残す")
    ap.add_argument("--new", action="store_true", help="アップロード済みでも、別の動画として上げ直す")
    args = ap.parse_args()

    meta = load_meta(args.project)
    if meta.get("youtube", {}).get("video_id") and not args.new:
        raise SystemExit(f"アップロード済み: {meta['youtube']['url']}（上げ直すなら --new）")
    mp4 = os.path.join(output_dir(args.project), f"{args.project}.mp4")
    if not os.path.exists(mp4):
        raise SystemExit(f"{mp4} が無い。先に render_video.py を実行する")

    from googleapiclient.discovery import build
    from googleapiclient.http import MediaFileUpload
    youtube = build("youtube", "v3", credentials=credentials())
    body = {
        "snippet": {"title": meta["title"], "description": meta.get("description", ""),
                    "tags": meta.get("tags", []), "categoryId": meta.get("category_id", "27")},  # 27 = 教育
        "status": {"privacyStatus": meta.get("privacy", "unlisted"), "selfDeclaredMadeForKids": False},
    }
    media = MediaFileUpload(mp4, chunksize=8 * 1024 * 1024, resumable=True)
    req = youtube.videos().insert(part="snippet,status", body=body, media_body=media)
    res = None
    while res is None:
        status, res = req.next_chunk()
        if status:
            print(f"アップロード中 {status.progress() * 100:.0f}%")
    stream = getattr(media, "stream", None)
    if callable(stream):
        fd = stream()
        if fd is not None and not fd.closed:
            fd.close()
    video_id = res["id"]
    meta["youtube"] = {
        "video_id": video_id,
        "url": f"https://youtu.be/{video_id}",
        "privacy": res.get("status", {}).get("privacyStatus"),
        "uploaded_at": datetime.date.today().isoformat(),
    }
    save_meta(args.project, meta)
    if not args.keep:
        try:
            os.remove(mp4)
        except OSError as e:  # プレーヤーなどが開いていると消せない。アップロードは済んでいるので止めない
            print(f"MP4 を消せなかった（{e}）。不要なら手で消す: {mp4}")
    print(f"{meta['youtube']['url']}（公開設定: {meta['youtube']['privacy']}）を project.json に記録した")


if __name__ == "__main__":
    main()
