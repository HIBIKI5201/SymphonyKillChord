#pragma once

#include "CommandContext.h"

namespace skc::conductor::cli
{
    /// <summary>
    ///     conductor modules（モジュールの一覧・役職の勧め・出し入れ）。
    /// </summary>
    /// <param name="context">引数とリポジトリ。</param>
    /// <returns>終了コード。</returns>
    int Modules(const Context& context);
}
