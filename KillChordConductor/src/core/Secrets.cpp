#include "Secrets.h"

#include <nlohmann/json.hpp>

namespace skc::conductor
{
    namespace
    {
        // ひな形に書いた順でキーを出すよう、キーの順を保つ型を使う。
        using Json = nlohmann::ordered_json;

        /// <summary>
        ///     JSON として読む。読めなければ破棄された値を返す。
        /// </summary>
        Json ParseOrDiscarded(const std::string& text)
        {
            return Json::parse(text, nullptr, false);
        }

        /// <summary>
        ///     値が空（空文字・null・空のオブジェクト・空の配列）かを返す。
        /// </summary>
        bool IsEmptyValue(const Json& value)
        {
            if (value.is_null()) { return true; }
            if (value.is_string()) { return value.get_ref<const std::string&>().empty(); }
            if (value.is_object() || value.is_array()) { return value.empty(); }

            return false;
        }
    }

    SecretsCheck CheckSecrets(const std::string& exampleText, const std::string& secretsText)
    {
        SecretsCheck check;
        Json secrets = ParseOrDiscarded(secretsText);
        if (secrets.is_discarded() || !secrets.is_object()) { return check; }

        check.IsValid = true;
        Json example = ParseOrDiscarded(exampleText);
        if (example.is_discarded() || !example.is_object()) { return check; }

        for (const auto& item : example.items())
        {
            auto found = secrets.find(item.key());
            if (found == secrets.end() || IsEmptyValue(*found)) { check.EmptyKeys.push_back(item.key()); }
        }

        return check;
    }

    std::string FormatSecretsSummary(const std::string& file, bool isValid, const std::vector<std::string>& emptyKeys)
    {
        if (file.empty()) { return "なし（管理者から secrets.json を受け取り、Secrets に置く。Secrets/README.md）"; }
        if (!isValid) { return "JSON として読めません（" + file + "）"; }
        if (emptyKeys.empty()) { return file; }

        std::string keys;
        for (const std::string& key : emptyKeys)
        {
            if (!keys.empty()) { keys += ", "; }
            keys += key;
        }

        return file + "（空のキー: " + keys + "。役職で使わないものは空でよい）";
    }
}
