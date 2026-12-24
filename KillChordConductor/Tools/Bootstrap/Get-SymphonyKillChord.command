#!/bin/bash
# はじめての PC に、選んだものだけの軽い形でリポジトリを取る（macOS / Linux 用。Windows は Get-SymphonyKillChord.bat）。
#
# クローンする前に動かすので、このファイルだけで動く。ターミナルに次を貼る。
#   bash -c "$(curl -fsSL https://raw.githubusercontent.com/HIBIKI5201/SymphonyKillChord/develop/KillChordConductor/Tools/Bootstrap/Get-SymphonyKillChord.command)"
#
# 手順は Get-SymphonyKillChord.ps1 と同じ。KillChord Conductor の画面は Windows にしか無いので、
# 最後に入れるモジュールをここで聞き、Setup-Project.sh で取る。
#
# 引数（省くと聞く）:
#   --parent <場所>        この中に SymphonyKillChord フォルダを作る
#   --modules <id,id,…>    入れるモジュール（unity・cri・spec。何も入れないなら core）
#   --url <URL>            取得元
#   --no-setup             最後の Setup-Project.sh を動かさない
#
# macOS 標準の bash 3.2 でも動くよう書く。
set -uo pipefail

FOLDER_NAME='SymphonyKillChord'
URL='https://github.com/HIBIKI5201/SymphonyKillChord.git'
# 途中で止まったクローンに付けておく印。次に動かしたとき、続きから始める。
INCOMPLETE_KEY='killchord.bootstrapIncomplete'
PARENT=''
MODULES=''
RUNS_SETUP=1

fail() {
    echo "[Error] $1" >&2
    exit "${2:-1}"
}

while [ $# -gt 0 ]; do
    case "$1" in
        --parent | --modules | --url)
            [ $# -ge 2 ] || fail "$1 の値がありません。" 2
            case "$1" in --parent) PARENT="$2" ;; --modules) MODULES="$2" ;; --url) URL="$2" ;; esac
            shift 2
            ;;
        --no-setup) RUNS_SETUP=0; shift ;;
        *) fail "不明な引数です: $1" 2 ;;
    esac
done

command -v git > /dev/null 2>&1 || fail 'git が見つかりません。macOS は xcode-select --install で入れて、もう一度動かしてください。'
version="$(git --version | sed -n 's/^[^0-9]*\([0-9]*\)\.\([0-9]*\).*/\1 \2/p')"
major="${version% *}"
minor="${version#* }"
if [ "${major:-0}" -lt 2 ] || { [ "$major" -eq 2 ] && [ "$minor" -lt 35 ]; }; then
    fail "git が古すぎます（$(git --version)）。2.35 以降を入れて、もう一度動かしてください。"
fi

if [ -z "$PARENT" ]; then
    [ -t 0 ] || fail '--parent で作る場所を指定してください。' 2
    echo "どのフォルダの中に $FOLDER_NAME を作りますか？（日本語や空白を含まない場所）"
    read -r -p "場所 [$HOME]: " PARENT
    PARENT="${PARENT:-$HOME}"
    case "$PARENT" in '~') PARENT="$HOME" ;; '~/'*) PARENT="$HOME/${PARENT#\~/}" ;; esac
fi
# Unity のビルドや一部のツールが、日本語や空白を含むパスの解決に失敗するため。
if printf '%s' "$PARENT" | LC_ALL=C grep -q '[^!-~]'; then
    fail "場所に日本語か空白が含まれています（$PARENT）。ほかの場所で、もう一度動かしてください。"
fi
mkdir -p "$PARENT" && PARENT="$(cd "$PARENT" && pwd)" || fail "場所を作れません（$PARENT）。"
TARGET="$PARENT/$FOLDER_NAME"

is_resuming=0
if [ -e "$TARGET" ] && [ -n "$(ls -A "$TARGET" 2> /dev/null)" ]; then
    if [ -e "$TARGET/.git" ] && [ "$(git -C "$TARGET" config --local --get "$INCOMPLETE_KEY")" = 'true' ]; then
        is_resuming=1
        echo '前に途中で止まった取得の続きから始めます。'
    else
        fail "$TARGET は、もうあります。何も変えていません。"
    fi
else
    echo '1/3 履歴を取っています...'
    git clone --filter=blob:none --no-checkout -c core.longpaths=true -c "$INCOMPLETE_KEY=true" -- "$URL" "$TARGET" ||
        fail 'クローンできませんでした。上に出た git のエラーとネットワークを確かめて、もう一度動かしてください。'
fi

if [ -z "$MODULES" ] && [ -t 0 ]; then
    MODULES='core'
    ask_module() {
        local answer
        read -r -p "$2 [y/N]: " answer
        case "$answer" in [yY]*) MODULES="$MODULES,$1" ;; esac
    }
    echo '入れるものを選んでください（あとから変えられます）。'
    ask_module unity 'Unity プロジェクト（プログラマー・リード向け。容量がいちばん大きい）'
    ask_module cri 'CRI Atom Craft のサウンドの元データ（サウンド向け）'
    ask_module spec 'プロジェクト ドキュメントの写し（全員に勧める）'
fi
case ",$MODULES," in *,core,*) ;; *) MODULES="core${MODULES:+,$MODULES}" ;; esac

echo '2/3 ファイルを出しています...'
case ",$MODULES," in
    *,unity,*) git -C "$TARGET" sparse-checkout disable ;;
    # 外すのは KillChordUnity だけ。ほかはルート直下のフォルダをすべて出す（conductor modules apply と同じ決まり）。
    *) git -C "$TARGET" ls-tree -d HEAD | sed -n 's/^[0-9]* tree [0-9a-f]*	//p' | grep -vx 'KillChordUnity' |
        git -C "$TARGET" sparse-checkout set --cone --stdin ;;
esac || fail '出すフォルダを決められませんでした。もう一度動かしてください（続きから始めます）。'
if [ "$is_resuming" -eq 1 ]; then git -C "$TARGET" checkout --force; else git -C "$TARGET" checkout; fi ||
    fail 'ファイルを出せませんでした。上に出た git のエラーを確かめて、もう一度動かしてください（続きから始めます）。'
git -C "$TARGET" config --local submodule.recurse true

# 選んだものを KillChord Conductor と同じ設定に残す。Setup-Project.sh がこれを読み、選んでいないものを取らない。
SETTINGS="${KILLCHORD_CONDUCTOR_SETTINGS:-${XDG_CONFIG_HOME:-$HOME/.config}/killchord-conductor/settings.json}"
mkdir -p "$(dirname "$SETTINGS")"
if [ ! -s "$SETTINGS" ]; then
    printf '{\n  "modules": "%s"\n}\n' "$MODULES" > "$SETTINGS"
else
    if grep -q '"modules"[[:space:]]*:' "$SETTINGS"; then
        updated="$(sed "s/\"modules\"[[:space:]]*:[[:space:]]*\"[^\"]*\"/\"modules\": \"$MODULES\"/" "$SETTINGS")"
    elif grep -q '"[^"]*"[[:space:]]*:' "$SETTINGS"; then
        updated="$(awk -v modules="$MODULES" '!done && sub(/\{/, "{\n  \"modules\": \"" modules "\",") { done = 1 } { print }' "$SETTINGS")"
    else
        updated="$(printf '{\n  "modules": "%s"\n}' "$MODULES")"
    fi
    printf '%s\n' "$updated" > "$SETTINGS"
fi
git -C "$TARGET" config --local --unset "$INCOMPLETE_KEY"

echo "3/3 取得しました: $TARGET"
echo 'GitHub Desktop・SourceTree・Fork などでは、このフォルダを「既存のリポジトリ」として足してください。'
if [ "$RUNS_SETUP" -eq 1 ]; then
    echo
    /bin/bash "$TARGET/KillChordConductor/Tools/ProjectSetup/Setup-Project.sh"
    exit $?
fi
