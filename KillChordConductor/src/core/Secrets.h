#pragma once

#include <string>
#include <vector>

namespace skc::conductor
{
    /// <summary>秘密情報のファイルの、リポジトリのルートからの相対パス。</summary>
    inline constexpr const char* SECRETS_FILE_RELATIVE_PATH = "Secrets/secrets.json";

    /// <summary>秘密情報のひな形（キーの一覧）の、リポジトリのルートからの相対パス。</summary>
    inline constexpr const char* SECRETS_EXAMPLE_RELATIVE_PATH = "Secrets/secrets.example.json";

    /// <summary>
    ///     秘密情報のファイルを調べた結果。値そのものは持たない。
    /// </summary>
    struct SecretsCheck
    {
        /// <summary>JSON のオブジェクトとして読めたか。</summary>
        bool IsValid = false;

        /// <summary>ひな形にあるキーのうち、ファイルに無いか空のもの（ひな形の順）。</summary>
        std::vector<std::string> EmptyKeys;
    };

    /// <summary>
    ///     秘密情報のファイルを、ひな形のキーと突き合わせる。値は読むだけで、結果に入れない。
    ///     空文字・null・空のオブジェクト・空の配列は「空」とみなす。
    /// </summary>
    /// <param name="exampleText">ひな形（secrets.example.json）の中身。読めなければキーの一覧を空とみなす。</param>
    /// <param name="secretsText">秘密情報のファイル（secrets.json）の中身。</param>
    /// <returns>結果。</returns>
    SecretsCheck CheckSecrets(const std::string& exampleText, const std::string& secretsText);

    /// <summary>
    ///     conductor status に出す、秘密情報の1行を作る。値は出さない。
    /// </summary>
    /// <param name="file">秘密情報のファイルの場所。無ければ空。</param>
    /// <param name="isValid">JSON のオブジェクトとして読めたか。</param>
    /// <param name="emptyKeys">空のキー。</param>
    /// <returns>1行（改行は付けない）。</returns>
    std::string FormatSecretsSummary(const std::string& file, bool isValid, const std::vector<std::string>& emptyKeys);
}
