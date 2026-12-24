#!/usr/bin/env bash
# クローン後の初期セットアップを行う（macOS / Linux 用。Windows は Setup-Project.ps1）。
#
# Unity を開く前に、次を確かめて、直せるものは直す。Setup-Project.ps1 と同じ手順にそろえる。
# - クローン先のパス（日本語・空白が無いか）とフォルダ名（SymphonyKillChord か）
# - git の設定（submodule.recurse / core.longpaths）
# - サブモジュールの取得（閲覧権限が無ければ招待を頼むよう案内する）
#   project-setup.json の RequiredSubmodules にあるものだけ必須。ほかは取れなくても警告に留める
#   KillChord Conductor の「モジュール」で選んでいないものは取らない（まだ選んでいなければ、すべて取る）
# - Unity エディタのバージョンと Android Build Support
# - Unity CLI（unity コマンド。無ければ公式のスクリプトで入れる）
# - 構成変更（2026-11-30。Unity プロジェクトを KillChordUnity/ へ移した）前の場所に残った
#   Library などの生成物・サブモジュールの作業フォルダ・ビルド成果物を、新しい場所へ移す
# - 秘密情報を前の場所（KillChordUnity/UserSettings/KillChord・SinfoniaOperator）から Secrets/secrets.json へ移す
# Unity プロジェクトを入れていない（KillChordUnity が無い）ときは、Unity についての確認・移行・記録を飛ばす。
# 必須の項目がすべて通ったら、KillChordUnity/UserSettings/KillChord/ProjectSetupState.json に記録する。
# Unity はこの記録を起動時に読み、無ければ警告ウィンドウを出す。
# 手順を増やしたら project-setup.json の SetupVersion を上げ、両方のスクリプトに足す。
#
# 使い方:
#   ./KillChordConductor/Tools/ProjectSetup/Setup-Project.sh          # 確認して直す
#   ./KillChordConductor/Tools/ProjectSetup/Setup-Project.sh -Check   # 確認だけを行い、何も変更しない
#
# macOS 標準の bash 3.2 でも動くよう、連想配列などは使わない。
set -uo pipefail

CHECK=0
for argument in "$@"; do
    case "$argument" in
        -Check | --check) CHECK=1 ;;
        *) echo "不明な引数です: $argument（使えるのは -Check だけです）" >&2; exit 2 ;;
    esac
done

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# このファイルは KillChordConductor/Tools/ProjectSetup にある。Unity プロジェクトはルート直下の KillChordUnity。
REPO_ROOT="$(cd "$SCRIPT_DIR/../../.." && pwd)"
UNITY_PROJECT="$REPO_ROOT/KillChordUnity"
CONFIG_PATH="$SCRIPT_DIR/project-setup.json"
STATE_PATH="$UNITY_PROJECT/UserSettings/KillChord/ProjectSetupState.json"
ERROR_COUNT=0

# JSON から、文字列か数値の値を1つ取り出す（このスクリプトが読む単純なファイル専用）。
json_value() {
    sed -n "s/.*\"$2\"[[:space:]]*:[[:space:]]*\"\{0,1\}\([^\",}]*\)\"\{0,1\}.*/\1/p" "$1" | head -n 1
}

# 状態: OK / Fixed（直した）/ Warn（推奨）/ Info（役職によって必要）/ Error（必須で未完了）
add_result() {
    local name="$1" status="$2" message="$3" color
    case "$status" in
        OK) color='32' ;; Fixed) color='36' ;; Warn) color='33' ;; Info) color='90' ;; *) color='31' ;;
    esac
    if [ "$status" = 'Error' ]; then ERROR_COUNT=$((ERROR_COUNT + 1)); fi
    if [ -t 1 ]; then
        printf '\033[%sm[%-5s] %s: %s\033[0m\n' "$color" "$status" "$name" "$message"
    else
        printf '[%-5s] %s: %s\n' "$status" "$name" "$message"
    fi
}

git_in_repo() {
    git -C "$REPO_ROOT" "$@"
}

SETUP_VERSION="$(json_value "$CONFIG_PATH" SetupVersion)"
EXPECTED_FOLDER_NAME="$(json_value "$CONFIG_PATH" RepositoryFolderName)"

echo "Symphony Kill Chord プロジェクトセットアップ（SetupVersion $SETUP_VERSION）"
if [ "$CHECK" -eq 1 ]; then echo '確認だけを行います（-Check）。何も変更しません。'; fi
echo "リポジトリ: $REPO_ROOT"
echo

# --- git -------------------------------------------------------------------
if ! command -v git > /dev/null 2>&1; then
    add_result 'git' 'Error' 'git が見つかりません。macOS は `xcode-select --install` で入れてから再実行してください。'
    exit 1
fi

# --- クローン先のパス ------------------------------------------------------
# Unity のビルドや一部のツールが、日本語や空白を含むパスの解決に失敗するため。
if printf '%s' "$REPO_ROOT" | LC_ALL=C grep -q '[^!-~]'; then
    add_result 'クローン先のパス' 'Warn' "日本語か空白が含まれています（$REPO_ROOT）。ビルドやツールが失敗する原因になるので、英数字だけのパスへクローンし直すことを勧めます。"
else
    add_result 'クローン先のパス' 'OK' "$REPO_ROOT"
fi

# --- クローン先のフォルダ名 ------------------------------------------------
# Unity と IDE はフォルダ名からソリューション（<フォルダ名>.slnx）を作る。
# 名前が違うと別名のソリューションができ、誤ってコミットされて二重になるため、名前を揃える。
FOLDER_NAME="$(basename "$REPO_ROOT")"
if [ "$FOLDER_NAME" = "$EXPECTED_FOLDER_NAME" ]; then
    add_result 'クローン先のフォルダ名' 'OK' "$FOLDER_NAME"
else
    add_result 'クローン先のフォルダ名' 'Error' "フォルダ名が '$FOLDER_NAME' です。Unity と IDE を閉じてから、フォルダ名を '$EXPECTED_FOLDER_NAME' に変えてください（変えたあと、古い名前の .sln / .slnx は消してよい）。"
fi

# --- git の設定 ------------------------------------------------------------
# submodule.recurse: pull や checkout のときにサブモジュールも追従させる。
# core.longpaths: Windows で 260 文字を超えるパスを扱えるようにする（同じクローンを Windows で使う場合に備えてそろえる）。
for key in submodule.recurse core.longpaths; do
    expected='true'
    current="$(git_in_repo config --local --get "$key" 2> /dev/null)"
    if [ "$current" = "$expected" ]; then
        add_result "git config $key" 'OK' "$expected"
    elif [ "$CHECK" -eq 1 ]; then
        add_result "git config $key" 'Error' "未設定です（現在: '$current'）。"
    else
        git_in_repo config --local "$key" "$expected"
        add_result "git config $key" 'Fixed' "$expected に設定しました。"
    fi
done

# --- 選んだモジュール ------------------------------------------------------
# 何を入れるかは KillChord Conductor の「モジュール」（conductor modules）で選び、この PC の設定に残る。
# 選んだことが無ければ空（すべて取る）。選択はこの PC で1つなので、Unity は設定ではなく、実際にあるかで見分ける。
HAS_UNITY=0
if [ -f "$UNITY_PROJECT/ProjectSettings/ProjectVersion.txt" ]; then HAS_UNITY=1; fi
CONDUCTOR_SETTINGS="${KILLCHORD_CONDUCTOR_SETTINGS:-${XDG_CONFIG_HOME:-$HOME/.config}/killchord-conductor/settings.json}"
SELECTED_MODULES=''
if [ -f "$CONDUCTOR_SETTINGS" ]; then
    SELECTED_MODULES="$(sed -n 's/.*"modules"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p' "$CONDUCTOR_SETTINGS" | head -n 1)"
fi
# サブモジュールのパスから、modules.json のモジュールの id を探す（id が path より前にある書き方の専用）。
module_id_of_submodule() {
    awk -F'"' -v wanted="$1" '$2 == "id" { id = $4 } $2 == "path" && $4 == wanted { print id; exit }' "$REPO_ROOT/KillChordConductor/modules.json"
}
is_submodule_wanted() {
    local id
    case "$1" in KillChordUnity/*) [ "$HAS_UNITY" -eq 1 ]; return ;; esac
    [ -n "$SELECTED_MODULES" ] || return 0
    id="$(module_id_of_submodule "$1")"
    [ -n "$id" ] || return 0
    case ",$SELECTED_MODULES," in *",$id,"*) return 0 ;; esac
    return 1
}

# --- サブモジュール --------------------------------------------------------
# git が認証を尋ねられるよう標準入力は空けておき、一覧は別の記述子（3）から読む。
SUBMODULE_LINES="$(git_in_repo config -f .gitmodules --get-regexp '^submodule\..*\.path$')"
# 必須でないもの（サウンドの元データ・プロジェクト ドキュメントの写し）は、閲覧権限が無い役職でも作業できるので警告に留める。
REQUIRED_SUBMODULES_LINE="$(grep '"RequiredSubmodules"' "$CONFIG_PATH")"
submodule_failure_status() {
    if [ -z "$REQUIRED_SUBMODULES_LINE" ] || printf '%s' "$REQUIRED_SUBMODULES_LINE" | grep -qF "\"$1\""; then
        echo 'Error'
    else
        echo 'Warn'
    fi
}
while read -r key path <&3; do
    [ -n "$path" ] || continue
    failure_status="$(submodule_failure_status "$path")"
    optional_note=''
    if [ "$failure_status" = 'Warn' ]; then optional_note='必須ではないので、このまま作業できます。'; fi
    name="${key%.path}"
    status="$(git_in_repo submodule status -- "$path" 2> /dev/null)"
    full_path="$REPO_ROOT/$path"
    if [ -n "$status" ] && [ "${status:0:1}" != '-' ] && [ -d "$full_path" ] && [ -n "$(ls -A "$full_path" 2> /dev/null)" ]; then
        add_result "サブモジュール $path" 'OK' '取得済みです。'
        continue
    fi
    if ! is_submodule_wanted "$path"; then
        add_result "サブモジュール $path" 'Info' '入れないと選んだので、取りません（KillChord Conductor の「モジュール」で変えられます）。'
        continue
    fi
    if [ "$CHECK" -eq 1 ]; then
        add_result "サブモジュール $path" "$failure_status" "まだ取得していません。$optional_note"
        continue
    fi

    # プロジェクト ドキュメントのように本体の記録を気にせず最新を読むもの（ignore = all）は、ブランチの最新を取る。
    arguments=(submodule update --init --recursive)
    if [ "$(git_in_repo config -f .gitmodules --get "$name.ignore")" = 'all' ]; then
        arguments+=(--remote --depth 1)
    fi

    # 大きなサブモジュールは時間がかかるので、git の進捗表示をそのまま見せる。
    echo "  $path を取得しています..."
    if git_in_repo "${arguments[@]}" -- "$path"; then
        add_result "サブモジュール $path" 'Fixed' '取得しました。'
    else
        add_result "サブモジュール $path" "$failure_status" "取得できませんでした。上に出た git のエラーを確認してください。認証や「Repository not found」のエラーなら、非公開リポジトリの閲覧権限がありません。必要ならリードに GitHub の招待を頼んでください。$optional_note"
    fi
done 3<<< "$SUBMODULE_LINES"

# --- 構成変更前の場所に残ったものの移行 --------------------------------------
# 2026-11-30 に Unity プロジェクトをリポジトリのルートから KillChordUnity/ へ移した。
# git pull では Git の管理外のもの（Library など）とサブモジュールの作業フォルダが元の場所に残る。
# ここで新しい場所へ移し、要らなくなったものを消して、pull のあと Setup.command 1回で移行が終わるようにする。
# サブモジュールは上の手順で新しい場所へ取り出してあるので、古い作業フォルダは中身を突き合わせて片付ける。
# 手順は Setup-Project.ps1 と同じ。
has_items() {
    [ -d "$1" ] && [ -n "$(ls -A "$1" 2> /dev/null)" ]
}
MIGRATION_BACKUP="$REPO_ROOT/Build/MigrationBackup/$(date +%Y%m%d-%H%M%S)"
BACKED_UP=0
# 古いフォルダの中身を新しいフォルダへ寄せる。新しい側に無いものは移し、同じものは捨て、
# 中身が違うものは消さずに退避フォルダへ移す。最後に古いフォルダを消す。.git（サブモジュールの印）は移さない。
merge_tree() {
    local old="$1" new="$2" relative="$3" file sub destination
    if [ ! -e "$new" ]; then
        mkdir -p "$(dirname "$new")" && mv "$old" "$new"
        return
    fi
    while IFS= read -r -d '' file; do
        sub="${file#"$old"/}"
        destination="$new/$sub"
        if [ ! -e "$destination" ]; then
            mkdir -p "$(dirname "$destination")" && mv "$file" "$destination"
        elif ! cmp -s "$file" "$destination"; then
            mkdir -p "$(dirname "$MIGRATION_BACKUP/$relative/$sub")"
            mv "$file" "$MIGRATION_BACKUP/$relative/$sub"
            BACKED_UP=$((BACKED_UP + 1))
        fi
    done < <(find "$old" -name .git -prune -o -type f -print0)
    rm -rf "$old"
}

# 作り直せるキャッシュ。新しい場所に無ければ移し（Library の作り直しは1時間ほどかかる）、あれば古い方を消す。
LEGACY_CACHES='Library Temp Logs obj'
# Unity プロジェクトの中身。新しい場所へ寄せる（UserSettings には各自の秘密情報、Packages には Hot Reload などがある）。
# プロファイラ・メモリの記録や、ツールの出力（.uloop・.utmp）も Unity プロジェクトの横に出るので一緒に寄せる。
LEGACY_PROJECT_FOLDERS='UserSettings Assets Packages ProjectSettings UIElementsSchema .uloop .utmp MemoryCaptures ProfilerCaptures Recordings ExportedPackages'
# 古い場所 新しい場所（サブモジュール）。新しい場所に取り出せているときだけ片付ける。
LEGACY_SUBMODULES='Assets/AssetStoreTools:KillChordUnity/Assets/AssetStoreTools Sound/CRIAtomCraft:KillChordCRI'
# 開発ツールの古い場所。Git の管理するファイルが無ければ、残っているのは生成物なので消す。
LEGACY_TOOL_FOLDERS='Conductor scripts PowerShell RoslynAnalyzers Sound BuildRunner'

is_untracked_folder() {
    [ -e "$REPO_ROOT/$1" ] && [ -z "$(git -C "$REPO_ROOT" ls-files -- "$1" 2> /dev/null)" ]
}
# ルートに Unity・IDE が書き出していたプロジェクトファイル。今は KillChordUnity に出る。
# ルートのソリューション（SymphonyKillChord.sln / .slnx）は Unity 以外のコードもまとめて開くために残す。
legacy_project_files() {
    for file in "$REPO_ROOT"/*.csproj "$REPO_ROOT"/*.csproj.user "$REPO_ROOT"/*.sln "$REPO_ROOT"/*.slnx; do
        [ -f "$file" ] || continue
        name="$(basename "$file")"
        case "$name" in SymphonyKillChord.sln | SymphonyKillChord.slnx) continue ;; esac
        [ -z "$(git -C "$REPO_ROOT" ls-files -- "$name" 2> /dev/null)" ] && printf '%s\n' "$name"
    done
}
legacy_leftovers() {
    found=''
    for name in $LEGACY_CACHES $LEGACY_PROJECT_FOLDERS Builds; do
        if [ -e "$REPO_ROOT/$name" ]; then found="$found $name"; fi
    done
    for name in $LEGACY_TOOL_FOLDERS; do
        if is_untracked_folder "$name"; then found="$found $name"; fi
    done
    for file in $(legacy_project_files); do found="$found $file"; done
    echo "${found# }"
}
contains_word() {
    case " $1 " in *" $2 "*) return 0 ;; esac
    return 1
}

leftovers="$(legacy_leftovers)"
if [ -z "$leftovers" ]; then
    add_result '構成変更の移行' 'OK' '古い場所に残っているものはありません。'
elif [ "$HAS_UNITY" -eq 0 ]; then
    add_result '構成変更の移行' 'Info' "古い場所に残っていますが（$leftovers）、移す先の Unity プロジェクトを入れていないので、何もしません。"
elif [ "$CHECK" -eq 1 ]; then
    add_result '構成変更の移行' 'Error' "古い場所に残っています（$leftovers）。Unity を閉じて Setup.command を実行すると、移して片付けます。"
elif [ -e "$REPO_ROOT/Temp/UnityLockfile" ] || [ -e "$UNITY_PROJECT/Temp/UnityLockfile" ]; then
    add_result '構成変更の移行' 'Error' 'Unity が開いています（Temp/UnityLockfile があります）。Unity を閉じてから、もう一度実行してください。'
elif has_items "$REPO_ROOT/BuildRunner" && pgrep -f 'Runner.Listener|Runner.Worker' > /dev/null 2>&1; then
    add_result '構成変更の移行' 'Error' 'ビルドランナーが動いています。ランナーのウィンドウを閉じてから、もう一度実行してください。'
else
    echo '  構成変更前の場所に残ったものを移しています（サブモジュールの突き合わせに数分かかることがあります）...'
    for name in $LEGACY_CACHES; do
        old="$REPO_ROOT/$name"
        [ -e "$old" ] || continue
        if [ -e "$UNITY_PROJECT/$name" ]; then
            rm -rf "$old" && add_result "移行 $name" 'Fixed' "新しい場所にあるので、古い $old を消しました。"
        else
            mv "$old" "$UNITY_PROJECT/$name" && add_result "移行 $name" 'Fixed' "$UNITY_PROJECT/$name へ移しました。"
        fi
    done

    # 取り出せていないサブモジュールの古い作業フォルダは残し、それを含むフォルダ（Assets・Sound）にも手を付けない。
    kept_roots=''
    for pair in $LEGACY_SUBMODULES; do
        old_relative="${pair%%:*}"
        new_relative="${pair#*:}"
        old="$REPO_ROOT/$old_relative"
        [ -e "$old" ] || continue
        status="$(git -C "$REPO_ROOT" submodule status -- "$new_relative" 2> /dev/null)"
        if ! printf '%s' "$status" | grep -Eq '^[ +U][0-9a-f]{40}' || ! has_items "$REPO_ROOT/$new_relative"; then
            add_result "移行 $old_relative" 'Warn' "$new_relative を取り出せていないため、古い作業フォルダを残しました（$old）。"
            kept_roots="$kept_roots ${old_relative%%/*}"
            continue
        fi
        merge_tree "$old" "$REPO_ROOT/$new_relative" "$old_relative"
        add_result "移行 $old_relative" 'Fixed' "古い作業フォルダを $new_relative と突き合わせて片付けました。"
    done

    for name in $LEGACY_PROJECT_FOLDERS; do
        old="$REPO_ROOT/$name"
        [ -e "$old" ] || continue
        contains_word "$kept_roots" "$name" && continue
        merge_tree "$old" "$UNITY_PROJECT/$name" "$name"
        add_result "移行 $name" 'Fixed' "KillChordUnity/$name へ移しました。"
    done

    if [ -e "$REPO_ROOT/Builds" ]; then
        merge_tree "$REPO_ROOT/Builds" "$REPO_ROOT/Build" 'Builds'
        add_result '移行 Builds' 'Fixed' 'Build へ移しました。'
    fi

    # ビルドランナー: この PC に入れたランナー本体（Git の管理外）を KillChordUnity/BuildRunner へ寄せる。
    if is_untracked_folder BuildRunner; then
        merge_tree "$REPO_ROOT/BuildRunner" "$UNITY_PROJECT/BuildRunner" 'BuildRunner'
        add_result '移行 BuildRunner' 'Fixed' 'KillChordUnity/BuildRunner へ移しました。ランナーは KillChordUnity/BuildRunner から起動してください。'
    fi

    for name in $LEGACY_TOOL_FOLDERS; do
        contains_word "$kept_roots" "$name" && continue
        if is_untracked_folder "$name"; then
            rm -rf "${REPO_ROOT:?}/$name" && add_result "移行 $name" 'Fixed' '古い場所の生成物を消しました。'
        fi
    done

    legacy_project_files | while IFS= read -r file; do rm -f "$REPO_ROOT/$file"; done

    if [ "$BACKED_UP" -gt 0 ]; then
        add_result '移行の退避' 'Warn' "新しい場所と中身が違うファイルが $BACKED_UP 件ありました。消さずに $MIGRATION_BACKUP へ移しました。要らなければフォルダごと消してください。"
    fi
    remaining=''
    for name in $(legacy_leftovers); do
        contains_word "$kept_roots" "$name" || remaining="$remaining $name"
    done
    if [ -n "$remaining" ]; then
        add_result '構成変更の移行' 'Error' "片付けられなかったものがあります（${remaining# }）。開いているアプリを閉じて、もう一度実行してください。"
    elif [ -n "$kept_roots" ]; then
        add_result '構成変更の移行' 'Warn' "取り出せていないサブモジュールの古い作業フォルダ（${kept_roots# }）のほかは、移して片付けました。"
    else
        add_result '構成変更の移行' 'Fixed' '古い場所のものを移し、片付けました。Unity Hub に登録したプロジェクトは、KillChordUnity フォルダを追加し直してください。'
    fi
fi

# --- 秘密情報 --------------------------------------------------------------
# 秘密情報はリポジトリのルートの Secrets/secrets.json 1つにまとめる（Secrets/README.md）。
# 前の場所に残っていれば移す。中身（値）は表示しない。
SECRETS_PATH="$REPO_ROOT/Secrets/secrets.json"
legacy_secrets=''
for candidate in "$UNITY_PROJECT/UserSettings/KillChord/secrets.json" "$REPO_ROOT/SinfoniaOperator/sinfonia-operator.secrets.json"; do
    if [ -f "$candidate" ]; then legacy_secrets="$legacy_secrets
$candidate"; fi
done
legacy_secrets="${legacy_secrets#
}"
first_legacy_secrets="$(printf '%s\n' "$legacy_secrets" | head -n 1)"
second_legacy_secrets="$(printf '%s\n' "$legacy_secrets" | sed -n 2p)"
if [ -f "$SECRETS_PATH" ]; then
    if [ -n "$legacy_secrets" ]; then
        add_result '秘密情報' 'Warn' "Secrets/secrets.json を使っています。前の場所のファイル（$(printf '%s' "$legacy_secrets" | tr '\n' ',' )）は読まれないので、中身を確かめて要らなければ消してください。"
    else
        add_result '秘密情報' 'OK' 'Secrets/secrets.json があります。'
    fi
elif [ -z "$legacy_secrets" ]; then
    add_result '秘密情報' 'Info' 'Secrets/secrets.json がありません。Notion・Google Drive などの連携を使う人は、管理者から受け取って置いてください（Secrets/README.md）。'
elif [ "$CHECK" -eq 1 ]; then
    add_result '秘密情報' 'Warn' "前の場所にあります（$first_legacy_secrets）。Setup.command を実行すると Secrets/secrets.json へ移します。"
else
    mkdir -p "$REPO_ROOT/Secrets"
    mv "$first_legacy_secrets" "$SECRETS_PATH"
    add_result '秘密情報' 'Fixed' "$first_legacy_secrets を Secrets/secrets.json へ移しました。"
    if [ -n "$second_legacy_secrets" ]; then
        add_result '秘密情報' 'Warn' "前の場所のファイル（$second_legacy_secrets）も残っています。Secrets/secrets.json に足りないキーがあれば移し、要らなければ消してください。"
    fi
fi

if [ "$HAS_UNITY" -eq 1 ]; then
    # --- Unity エディタ --------------------------------------------------------
    VERSION_FILE="$UNITY_PROJECT/ProjectSettings/ProjectVersion.txt"
    UNITY_VERSION="$(sed -n 's/^m_EditorVersion:[[:space:]]*\([^[:space:]]*\).*/\1/p' "$VERSION_FILE")"
    UNITY_REVISION="$(sed -n 's/^m_EditorVersionWithRevision:[[:space:]]*[^[:space:]]*[[:space:]]*(\([[:alnum:]]*\)).*/\1/p' "$VERSION_FILE")"
    HUB_INSTALL_URI="unityhub://$UNITY_VERSION/$UNITY_REVISION"

    # Unity Hub の既定のインストール先（.github/unity-paths.json の editorRoots。CI と同じ）と、
    # Hub で変更したインストール先を探す。unity-paths.json を読めないときは固定のパスを使う。
    # macOS: <ルート>/<版>/Unity.app と <ルート>/<版>/PlaybackEngines
    # Linux: <ルート>/<版>/Editor/Unity と <ルート>/<版>/Editor/Data/PlaybackEngines
    UNITY_PATHS_FILE="$REPO_ROOT/.github/unity-paths.json"

    # unity-paths.json から、指定した OS の editorRoots を1行に1つずつ出す（1要素1行で書かれた単純なファイル専用）。
    unity_editor_roots() {
        [ -f "$UNITY_PATHS_FILE" ] || return 0
        awk -v os="\"$1\"" '
            index($0, os) { in_os = 1 }
            in_os && /"editorRoots"/ { in_roots = 1; next }
            in_roots && /\]/ { exit }
            in_roots && match($0, /"[^"]*"/) { print substr($0, RSTART + 1, RLENGTH - 2) }
        ' "$UNITY_PATHS_FILE"
    }

    if [ "$(uname -s)" = 'Darwin' ]; then
        UNITY_PATHS_OS='macOS'
        DEFAULT_EDITOR_ROOTS=("$HOME/Applications/Unity/Hub/Editor" '/Applications/Unity/Hub/Editor')
        SECONDARY_PATH_FILE="$HOME/Library/Application Support/UnityHub/secondaryInstallPath.json"
        EDITOR_EXECUTABLE='Unity.app'
        ANDROID_PLAYER='PlaybackEngines/AndroidPlayer'
    else
        UNITY_PATHS_OS='Linux'
        DEFAULT_EDITOR_ROOTS=("$HOME/Unity/Hub/Editor")
        SECONDARY_PATH_FILE="${XDG_CONFIG_HOME:-$HOME/.config}/UnityHub/secondaryInstallPath.json"
        EDITOR_EXECUTABLE='Editor/Unity'
        ANDROID_PLAYER='Editor/Data/PlaybackEngines/AndroidPlayer'
    fi
    EDITOR_ROOTS=()
    while IFS= read -r root; do
        case "$root" in
            '~') root="$HOME" ;;
            '~/'*) root="$HOME/${root#\~/}" ;;
        esac
        if [ -n "$root" ]; then EDITOR_ROOTS+=("$root"); fi
    done < <(unity_editor_roots "$UNITY_PATHS_OS")
    if [ "${#EDITOR_ROOTS[@]}" -eq 0 ]; then EDITOR_ROOTS=("${DEFAULT_EDITOR_ROOTS[@]}"); fi
    if [ -f "$SECONDARY_PATH_FILE" ]; then
        # 中身は JSON の文字列1つ（例: "/Volumes/Data/Unity"）。
        secondary="$(sed -e 's/^[[:space:]]*"//' -e 's/"[[:space:]]*$//' "$SECONDARY_PATH_FILE")"
        if [ -n "$secondary" ]; then EDITOR_ROOTS+=("$secondary"); fi
    fi
    EDITOR_PATH=''
    for root in "${EDITOR_ROOTS[@]}"; do
        if [ -e "$root/$UNITY_VERSION/$EDITOR_EXECUTABLE" ]; then
            EDITOR_PATH="$root/$UNITY_VERSION"
            break
        fi
    done

    if [ -z "$EDITOR_PATH" ]; then
        searched="$(printf '%s, ' "${EDITOR_ROOTS[@]}")"
        add_result "Unity $UNITY_VERSION" 'Error' "インストールされていません（探した場所: ${searched%, }）。Unity Hub で $HUB_INSTALL_URI を開き、Android Build Support を付けて入れてください。"
    else
        add_result "Unity $UNITY_VERSION" 'OK' "$EDITOR_PATH"
        # ビルドターゲットが Android なので、ビルドしない役職でも無いとプロジェクトを開いたときに警告が出る。
        if [ -d "$EDITOR_PATH/$ANDROID_PLAYER" ]; then
            add_result 'Android Build Support' 'OK' '入っています。'
        else
            add_result 'Android Build Support' 'Error' "入っていません。Unity Hub の「インストール」で $UNITY_VERSION の歯車 →「モジュールを加える」から入れてください。"
        fi
    fi

    # --- Unity CLI --------------------------------------------------------------
    # AI エージェントが Unity を操作するのに使う（エディタの操作は com.unity.pipeline 経由）。
    # 公式のインストールスクリプトで、ユーザーのフォルダ（macOS: ~/.unity/bin、Linux: ~/.local/bin）に入る。
    find_unity_cli() {
        command -v unity 2> /dev/null && return 0
        for candidate in "$HOME/.unity/bin/unity" "$HOME/.local/bin/unity"; do
            if [ -x "$candidate" ]; then echo "$candidate"; return 0; fi
        done
        return 1
    }
    if UNITY_CLI="$(find_unity_cli)"; then
        add_result 'Unity CLI' 'OK' "$("$UNITY_CLI" --version 2> /dev/null)"
    elif [ "$CHECK" -eq 1 ]; then
        add_result 'Unity CLI' 'Error' '入っていません。'
    else
        echo '  Unity CLI を入れています...'
        if curl -fsSL 'https://public-cdn.cloud.unity3d.com/hub/prod/cli/install.sh' | bash; then
            if UNITY_CLI="$(find_unity_cli)"; then
                add_result 'Unity CLI' 'Fixed' "$("$UNITY_CLI" --version 2> /dev/null) を入れました。新しく開いたターミナルから unity コマンドを使えます。"
            else
                add_result 'Unity CLI' 'Error' '入れましたが unity コマンドが見つかりません。ターミナルを開き直してから、もう一度実行してください。'
            fi
        else
            add_result 'Unity CLI' 'Error' '入れられませんでした。ネットワークを確かめて、もう一度実行してください。'
        fi
    fi
else
    add_result 'Unity プロジェクト' 'Info' '入れていないので、Unity の確認を飛ばします（入れたあとに、もう一度実行してください）。'
fi

# --- 役職によって必要なもの ------------------------------------------------
# SinfoniaOperator/run-tool.sh と同じく、公式インストールスクリプトの既定の配置先も探す。
DOTNET_CMD="$(command -v dotnet 2> /dev/null)"
for candidate in "${DOTNET_ROOT:-}/dotnet" "$HOME/.dotnet/dotnet" /usr/local/share/dotnet/dotnet; do
    if [ -z "$DOTNET_CMD" ] && [ -x "$candidate" ]; then DOTNET_CMD="$candidate"; fi
done
if [ -n "$DOTNET_CMD" ] && "$DOTNET_CMD" --list-sdks 2> /dev/null | grep -q '^10\.'; then
    add_result '.NET SDK 10' 'OK' 'SinfoniaOperator のツールを実行できます（./SinfoniaOperator/run-tool.sh）。'
else
    add_result '.NET SDK 10' 'Info' 'SinfoniaOperator のツール（Notion・Discord の書き出しなど）を使う人だけ必要です。macOS / Linux では exe が動かないため、ソースから実行します。'
fi

# --- まとめ ----------------------------------------------------------------
echo
if [ "$ERROR_COUNT" -gt 0 ]; then
    echo "未完了の必須項目が $ERROR_COUNT 件あります。上の [Error] の案内に従って直し、もう一度実行してください。"
    exit 1
fi

if [ "$HAS_UNITY" -eq 0 ]; then
    echo 'セットアップは完了しています。Unity プロジェクトは入れていません。'
    exit 0
fi

if [ "$CHECK" -eq 0 ]; then
    mkdir -p "$(dirname "$STATE_PATH")"
    printf '{\n    "SetupVersion": %s,\n    "CompletedAtUtc": "%s",\n    "UnityVersion": "%s"\n}' \
        "$SETUP_VERSION" "$(date -u '+%Y-%m-%dT%H:%M:%SZ')" "$UNITY_VERSION" > "$STATE_PATH"
fi
echo 'セットアップは完了しています。Unity Hub からプロジェクトを開いてください。'
exit 0
