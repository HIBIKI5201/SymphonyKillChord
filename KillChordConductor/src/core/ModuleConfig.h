#pragma once

#include "HomeConfig.h"

#include <string>
#include <vector>

namespace skc::conductor
{
    /// <summary>
    ///     モジュールの実体の種類。入れ方・外し方が変わる。
    /// </summary>
    enum class ModuleKind
    {
        /// <summary>いつも入っているもの（外せない）。</summary>
        Core,

        /// <summary>ふつうのフォルダ。Sparse Checkout で出し入れする。</summary>
        Directory,

        /// <summary>サブモジュール。init・deinit で出し入れする。</summary>
        Submodule,
    };

    /// <summary>
    ///     選んで取得できるモジュール1つ分。modules.json の modules の1要素に当たる。
    /// </summary>
    struct ModuleEntry
    {
        /// <summary>重複しない識別子（unity など）。</summary>
        std::string Id;

        /// <summary>画面に出す名前。</summary>
        std::string Name;

        /// <summary>何が入っているか。</summary>
        std::string Description;

        /// <summary>主に使う役職の目安。</summary>
        std::string Audience;

        /// <summary>実体の種類。</summary>
        ModuleKind Kind = ModuleKind::Core;

        /// <summary>対象のフォルダ（リポジトリのルートからの / 区切り）。Core なら空。</summary>
        std::string Path;

        /// <summary>一緒に出し入れするサブモジュール。Kind が Submodule なら Path だけが入る。</summary>
        std::vector<std::string> Submodules;

        /// <summary>はじめから入れるのを勧める役職。</summary>
        std::vector<std::string> RecommendedRoles;

        /// <summary>アプリが開いている間だけ掴むファイル（Unity の UnityLockfile など）。無ければ空。</summary>
        std::string LockFile;

        /// <summary>動いていれば使用中とみなすプログラム名（拡張子なし）。</summary>
        std::vector<std::string> Processes;
    };

    /// <summary>
    ///     modules.json の中身。
    /// </summary>
    struct ModuleConfig
    {
        /// <summary>このツールが読める形式の版。</summary>
        static constexpr int SUPPORTED_VERSION = 1;

        /// <summary>権限が無いときの案内。</summary>
        std::string AccessText;

        /// <summary>権限が無いときに開く URL。</summary>
        std::string AccessUrl;

        /// <summary>モジュール（ファイルに書いた順）。</summary>
        std::vector<ModuleEntry> Modules;

        /// <summary>
        ///     モジュールを id で探す。
        /// </summary>
        /// <param name="id">モジュールの id。</param>
        /// <returns>見つかったモジュール。無ければ null。</returns>
        const ModuleEntry* Find(const std::string& id) const;
    };

    /// <summary>
    ///     modules.json を読んだ結果。失敗したときは Error に理由が入る。
    /// </summary>
    struct ModuleConfigResult
    {
        /// <summary>読めた設定。</summary>
        ModuleConfig Config;

        /// <summary>読めなかった理由。読めたら空。</summary>
        std::string Error;

        /// <summary>
        ///     読めたかを返す。
        /// </summary>
        /// <returns>読めたら true。</returns>
        bool IsSuccess() const { return Error.empty(); }
    };

    /// <summary>
    ///     種類を modules.json の kind の文字列にする。
    /// </summary>
    /// <param name="kind">種類。</param>
    /// <returns>core・directory・submodule のどれか。</returns>
    const char* ModuleKindName(ModuleKind kind);

    /// <summary>
    ///     modules.json の本文（UTF-8）を読む。
    /// </summary>
    /// <param name="jsonText">JSON の本文。</param>
    /// <param name="roles">home.json の役職。無い役職を指していれば失敗にする。</param>
    /// <returns>読んだ結果。</returns>
    ModuleConfigResult ParseModuleConfig(const std::string& jsonText, const std::vector<RoleEntry>& roles);

    /// <summary>
    ///     役職に勧めるモジュールの id を返す（core はいつも入る）。
    /// </summary>
    /// <param name="config">モジュールの定義。</param>
    /// <param name="role">役職の id。</param>
    /// <returns>id（ファイルに書いた順）。</returns>
    std::vector<std::string> RecommendedModules(const ModuleConfig& config, const std::string& role);
}
