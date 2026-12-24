#pragma once

#include "ModuleConfig.h"

#include <set>
#include <string>
#include <vector>

namespace skc::conductor
{
    /// <summary>
    ///     .gitmodules のサブモジュール1つ分。
    /// </summary>
    struct SubmoduleDefinition
    {
        /// <summary>名前。キャッシュ（.git/modules）の場所に使われ、パスと違うことがある。</summary>
        std::string Name;

        /// <summary>パス。</summary>
        std::string Path;

        /// <summary>URL（../ で始まる相対のこともある）。</summary>
        std::string Url;

        /// <summary>記録したコミットを気にせず、ブランチの最新を取るものか（ignore = all）。</summary>
        bool IsFollowingBranch = false;
    };

    /// <summary>
    ///     モジュールが今どうなっているか。
    /// </summary>
    struct ModuleState
    {
        /// <summary>モジュールの id。</summary>
        std::string Id;

        /// <summary>installed・incomplete・dirty・not_installed・access_denied のどれか。</summary>
        std::string State;

        /// <summary>手元に出ているか（一部だけのときも true）。</summary>
        bool IsInstalled = false;

        /// <summary>手元の変更があるファイル。</summary>
        std::vector<std::string> Changes;

        /// <summary>まだ取っていない連動サブモジュール。</summary>
        std::vector<std::string> MissingSubmodules;

        /// <summary>外してあるが、.git の中にキャッシュが残っているか。</summary>
        bool HasCache = false;

        /// <summary>調べられなかった理由。調べられたら空。</summary>
        std::string Error;
    };

    /// <summary>
    ///     モジュールの出し入れに使う git の道具の状態。
    /// </summary>
    struct GitTools
    {
        /// <summary>git --version の出力。無ければ空。</summary>
        std::string Version;

        /// <summary>フォルダのモジュールを外せる版か。</summary>
        bool SupportsSparse = false;

        /// <summary>Git LFS が入っているか。</summary>
        bool HasLfs = false;
    };

    /// <summary>
    ///     モジュールを外せない・入れられない理由1つ分。
    /// </summary>
    struct ModuleBlocker
    {
        /// <summary>モジュールの id。</summary>
        std::string ModuleId;

        /// <summary>理由の種類（changes・unpushed・stash・in_use・access_denied・network・unknown）。</summary>
        std::string Kind;

        /// <summary>人に見せる文。</summary>
        std::string Message;

        /// <summary>対象のファイル・コミット。</summary>
        std::vector<std::string> Items;
    };

    /// <summary>
    ///     conductor modules apply の結果。
    /// </summary>
    struct ModuleApplyResult
    {
        /// <summary>計画だけで、何も変えていないか。</summary>
        bool IsDryRun = false;

        /// <summary>最後まで終わったか（計画だけのときは、進めてよいか）。</summary>
        bool IsSuccess = false;

        /// <summary>入れるモジュールの id。</summary>
        std::vector<std::string> Enabled;

        /// <summary>外すモジュールの id。</summary>
        std::vector<std::string> Disabled;

        /// <summary>止めた理由。</summary>
        std::vector<ModuleBlocker> Blockers;

        /// <summary>動かす（動かした）git のコマンド。</summary>
        std::vector<std::string> Commands;

        /// <summary>知っておいてほしいこと（消えるもの・残るもの）。</summary>
        std::vector<std::string> Notes;
    };

    /// <summary>
    ///     入れる・外すの指定を確かめる。
    /// </summary>
    /// <param name="config">モジュールの定義。</param>
    /// <param name="enable">入れる id。</param>
    /// <param name="disable">外す id。</param>
    /// <returns>誤りの説明。無ければ空。</returns>
    std::string ValidateModuleSelection(const ModuleConfig& config, const std::vector<std::string>& enable, const std::vector<std::string>& disable);

    /// <summary>
    ///     git config --file .gitmodules --list -z の出力を読む。
    /// </summary>
    /// <param name="output">出力。</param>
    /// <returns>サブモジュール（パスのあるものだけ）。</returns>
    std::vector<SubmoduleDefinition> ParseGitmodulesList(const std::string& output);

    /// <summary>
    ///     git status --porcelain=v1 -z の出力から、変更のあるファイルを読む。
    /// </summary>
    /// <param name="output">出力。</param>
    /// <param name="isIgnored">true なら無視しているもの（!!）だけ、false ならそれ以外を返す。</param>
    /// <returns>パス。</returns>
    std::vector<std::string> ParseStatusPaths(const std::string& output, bool isIgnored);

    /// <summary>
    ///     NUL 区切りの出力を分ける。
    /// </summary>
    /// <param name="output">出力。</param>
    /// <returns>分けたもの（空は除く）。</returns>
    std::vector<std::string> SplitNul(const std::string& output);

    /// <summary>
    ///     git --version の出力の版が、指定以上かを返す。
    /// </summary>
    /// <param name="versionOutput">"git version 2.47.1.windows.1" など。</param>
    /// <param name="major">要る版の1つ目の数。</param>
    /// <param name="minor">要る版の2つ目の数。</param>
    /// <returns>指定以上なら true。読めなければ false。</returns>
    bool IsGitVersionAtLeast(const std::string& versionOutput, int major, int minor);

    /// <summary>
    ///     サブモジュールの相対 URL（../X.git）を、親の origin の URL から絶対にする。
    /// </summary>
    /// <param name="originUrl">親の origin の URL（https・ssh・git@host:owner/repo・パス）。</param>
    /// <param name="url">.gitmodules の URL。</param>
    /// <returns>絶対の URL。</returns>
    std::string ResolveSubmoduleUrl(const std::string& originUrl, const std::string& url);

    /// <summary>
    ///     git のエラーが、権限でなく通信の失敗かを返す。
    /// </summary>
    /// <param name="gitError">git の出力。</param>
    /// <returns>通信の失敗なら true。</returns>
    bool IsNetworkError(const std::string& gitError);

    /// <summary>
    ///     Sparse Checkout の Cone Mode で、フォルダが丸ごと出ているかを返す。
    /// </summary>
    /// <param name="coneDirectories">git sparse-checkout list のフォルダ。</param>
    /// <param name="path">調べるフォルダ。</param>
    /// <returns>丸ごと出ていれば true。</returns>
    bool IsInCone(const std::vector<std::string>& coneDirectories, const std::string& path);

    /// <summary>
    ///     手元に出すルート直下のフォルダを決める。モジュールでないフォルダは、いつも出す。
    /// </summary>
    /// <param name="config">モジュールの定義。</param>
    /// <param name="topDirectories">コミットにある、ルート直下のフォルダ。</param>
    /// <param name="enabled">入れておくモジュールの id。</param>
    /// <returns>出すフォルダ（topDirectories の順）。</returns>
    std::vector<std::string> SelectConeDirectories(const ModuleConfig& config, const std::vector<std::string>& topDirectories,
        const std::set<std::string>& enabled);

    /// <summary>
    ///     モジュールの状態の名前を決める。
    /// </summary>
    /// <param name="state">調べた結果（State 以外を入れておく）。</param>
    /// <param name="isAccessDenied">入れる権限が無いと分かっているか。</param>
    /// <returns>installed・incomplete・dirty・not_installed・access_denied のどれか。</returns>
    std::string DecideModuleStateName(const ModuleState& state, bool isAccessDenied);
}
