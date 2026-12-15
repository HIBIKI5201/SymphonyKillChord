using System;
using Unity.Pipeline.Commands;
using UnityEngine;

namespace KillChord.Editor.AIDebugPlay
{
    /// <summary>
    ///     AI 向けデバッグプレイを Unity CLI（unity command skc_qa ...）から使うためのコマンドです。
    ///     処理は AIDebugQaApi・AIDebugAttackQueue・AIDebugQaMonitor・AIDebugStateOverrides に任せ、応答の JSON も変えずに返します。
    ///     要求を断ったときも終了コードは 0 で、成否は JSON の success で表します。
    /// </summary>
    internal static class AIDebugQaCliCommands
    {
        private const string GROUP = "skc_qa";
        private const string EXPECTED_ASSETS_PATH = "expected-assets-path";
        private const string EXPECTED_ASSETS_PATH_HELP = "Refuse unless the Editor has this Assets folder open";
        private const string RUN_ID = "run-id";

        /// <summary>
        ///     ゲームの状態を JSON で返します。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="includeUi"> UI のボタンとテキストを含める場合は true です。 </param>
        /// <param name="expectedAssetsPath"> 操作したいプロジェクトの Assets フォルダです。空なら照合しません。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand(GROUP, "snapshot", "Read the gameplay state as JSON.", Effect = CommandEffect.ReadOnly)]
        internal static ExitCode GetSnapshot(
            CommandContext cmd,
            [CliArg("include-ui", "Include UI buttons and texts")] bool includeUi = true,
            [CliArg(EXPECTED_ASSETS_PATH, EXPECTED_ASSETS_PATH_HELP)] string expectedAssetsPath = null)
        {
            return WriteResponse(cmd, expectedAssetsPath, () => AIDebugQaApi.GetSnapshotJson(includeUi));
        }

        /// <summary>
        ///     スナップショットで得た UI ボタンの onClick を発行します。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="id"> スナップショットの entityId（10 進の文字列）です。 </param>
        /// <param name="path"> スナップショットの階層パスです。 </param>
        /// <param name="expectedAssetsPath"> 操作したいプロジェクトの Assets フォルダです。空なら照合しません。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand(GROUP, "button", "Dispatch onClick of a UI button found in a fresh snapshot.", Effect = CommandEffect.Destructive)]
        internal static ExitCode InvokeButton(
            CommandContext cmd,
            [CliArg("id", "Decimal entityId from the snapshot", Required = true)] string id,
            [CliArg("path", "Exact hierarchy path from the snapshot", Required = true)] string path,
            [CliArg(EXPECTED_ASSETS_PATH, EXPECTED_ASSETS_PATH_HELP)] string expectedAssetsPath = null)
        {
            return WriteResponse(cmd, expectedAssetsPath, () => AIDebugQaApi.InvokeButton(id, path));
        }

        /// <summary>
        ///     拍を指定した攻撃をキューへ登録します。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="queue"> 「green:4,Eight:8」形式の攻撃指定です。 </param>
        /// <param name="prime"> 最初に基準時刻を作る通常攻撃を行う場合は true です。 </param>
        /// <param name="runId"> 再送を識別する UUID です。空なら新しく発行します。 </param>
        /// <param name="deadlineSeconds"> 一時停止を含めた待機期限の秒数です。 </param>
        /// <param name="expectedAssetsPath"> 操作したいプロジェクトの Assets フォルダです。空なら照合しません。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand(GROUP, "attack_enqueue", "Queue just-timed attacks, e.g. green:4,orange:8.", Effect = CommandEffect.Additive)]
        internal static ExitCode EnqueueAttacks(
            CommandContext cmd,
            [CliArg("queue", "Attacks as beat:count pairs", Required = true)] string queue,
            [CliArg("prime", "Attack once first to set the rhythm reference")] bool prime = true,
            [CliArg(RUN_ID, "UUID that makes a retry safe. Issued when omitted")] string runId = null,
            [CliArg("deadline-seconds", "Give up after this many seconds (1-3600)")] double deadlineSeconds = 120d,
            [CliArg(EXPECTED_ASSETS_PATH, EXPECTED_ASSETS_PATH_HELP)] string expectedAssetsPath = null)
        {
            return WriteResponse(cmd, expectedAssetsPath,
                () => AIDebugAttackQueue.Enqueue(queue, prime, runId, deadlineSeconds));
        }

        /// <summary>
        ///     攻撃キューの状態を返します。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="includeDiagnostics"> 失敗前でも入力環境の診断を含める場合は true です。 </param>
        /// <param name="expectedAssetsPath"> 操作したいプロジェクトの Assets フォルダです。空なら照合しません。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand(GROUP, "attack_status", "Read the attack queue state.", Effect = CommandEffect.ReadOnly)]
        internal static ExitCode GetAttackStatus(
            CommandContext cmd,
            [CliArg("include-diagnostics", "Read mouse, focus and input settings too")] bool includeDiagnostics = false,
            [CliArg(EXPECTED_ASSETS_PATH, EXPECTED_ASSETS_PATH_HELP)] string expectedAssetsPath = null)
        {
            return WriteResponse(cmd, expectedAssetsPath, () => AIDebugAttackQueue.GetStatusJson(includeDiagnostics));
        }

        /// <summary>
        ///     自分が登録した攻撃キューを取り消します。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="runId"> 取り消すキューの UUID です。 </param>
        /// <param name="forceRelease"> ゲーム用の入力更新を待たずに押下を解放する場合は true です。 </param>
        /// <param name="expectedAssetsPath"> 操作したいプロジェクトの Assets フォルダです。空なら照合しません。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand(GROUP, "attack_cancel", "Cancel the attack queue you own.", Effect = CommandEffect.Idempotent)]
        internal static ExitCode CancelAttacks(
            CommandContext cmd,
            [CliArg(RUN_ID, "UUID of the queue", Required = true)] string runId,
            [CliArg("force-release", "Release the held press without waiting for a gameplay input update")] bool forceRelease = false,
            [CliArg(EXPECTED_ASSETS_PATH, EXPECTED_ASSETS_PATH_HELP)] string expectedAssetsPath = null)
        {
            return WriteResponse(cmd, expectedAssetsPath, () => AIDebugAttackQueue.Cancel(runId, forceRelease));
        }

        /// <summary>
        ///     エラー・フレーム進行・メモリ・戦闘イベントの観測を始めます。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="runId"> 観測を識別する UUID です。 </param>
        /// <param name="durationSeconds"> 観測する秒数です。 </param>
        /// <param name="expectedAssetsPath"> 操作したいプロジェクトの Assets フォルダです。空なら照合しません。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand(GROUP, "monitor_start", "Start recording errors, frames, memory and combat events.", Effect = CommandEffect.Additive)]
        internal static ExitCode StartMonitor(
            CommandContext cmd,
            [CliArg(RUN_ID, "UUID of the observation", Required = true)] string runId,
            [CliArg("duration-seconds", "Observe for this many seconds (1-3600)")] double durationSeconds = 900d,
            [CliArg(EXPECTED_ASSETS_PATH, EXPECTED_ASSETS_PATH_HELP)] string expectedAssetsPath = null)
        {
            return WriteResponse(cmd, expectedAssetsPath, () => AIDebugQaMonitor.Start(runId, durationSeconds));
        }

        /// <summary>
        ///     観測の状態を返します。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="expectedAssetsPath"> 操作したいプロジェクトの Assets フォルダです。空なら照合しません。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand(GROUP, "monitor_status", "Read the observation state.", Effect = CommandEffect.ReadOnly)]
        internal static ExitCode GetMonitorStatus(
            CommandContext cmd,
            [CliArg(EXPECTED_ASSETS_PATH, EXPECTED_ASSETS_PATH_HELP)] string expectedAssetsPath = null)
        {
            return WriteResponse(cmd, expectedAssetsPath, AIDebugQaMonitor.GetStatusJson);
        }

        /// <summary>
        ///     自分が始めた観測を止めます。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="runId"> 止める観測の UUID です。 </param>
        /// <param name="expectedAssetsPath"> 操作したいプロジェクトの Assets フォルダです。空なら照合しません。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand(GROUP, "monitor_stop", "Stop the observation you own.", Effect = CommandEffect.Idempotent)]
        internal static ExitCode StopMonitor(
            CommandContext cmd,
            [CliArg(RUN_ID, "UUID of the observation", Required = true)] string runId,
            [CliArg(EXPECTED_ASSETS_PATH, EXPECTED_ASSETS_PATH_HELP)] string expectedAssetsPath = null)
        {
            return WriteResponse(cmd, expectedAssetsPath, () => AIDebugQaMonitor.Stop(runId));
        }

        /// <summary>
        ///     プレイヤーの無敵を切り替えます。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="isEnabled"> 無敵にする場合は true です。 </param>
        /// <param name="expectedAssetsPath"> 操作したいプロジェクトの Assets フォルダです。空なら照合しません。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand(GROUP, "player_invincible", "Turn player invincibility on or off.", Effect = CommandEffect.Idempotent)]
        internal static ExitCode SetPlayerInvincible(
            CommandContext cmd,
            [CliArg("enabled", "true to make the player invincible", Required = true)] bool isEnabled,
            [CliArg(EXPECTED_ASSETS_PATH, EXPECTED_ASSETS_PATH_HELP)] string expectedAssetsPath = null)
        {
            return WriteResponse(cmd, expectedAssetsPath, () => AIDebugStateOverrides.SetPlayerInvincible(isEnabled));
        }

        /// <summary>
        ///     出現中の敵と、これから出現する敵の無敵を切り替えます。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="isEnabled"> 無敵にする場合は true です。 </param>
        /// <param name="expectedAssetsPath"> 操作したいプロジェクトの Assets フォルダです。空なら照合しません。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand(GROUP, "enemy_invincible", "Turn invincibility of current and future enemies on or off.", Effect = CommandEffect.Idempotent)]
        internal static ExitCode SetEnemyInvincible(
            CommandContext cmd,
            [CliArg("enabled", "true to make enemies invincible", Required = true)] bool isEnabled,
            [CliArg(EXPECTED_ASSETS_PATH, EXPECTED_ASSETS_PATH_HELP)] string expectedAssetsPath = null)
        {
            return WriteResponse(cmd, expectedAssetsPath, () => AIDebugStateOverrides.SetEnemyInvincible(isEnabled));
        }

        /// <summary>
        ///     プレイヤーの現在 HP を変えます。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="value"> 0 より大きく最大 HP 以下の値です。 </param>
        /// <param name="expectedAssetsPath"> 操作したいプロジェクトの Assets フォルダです。空なら照合しません。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand(GROUP, "player_health", "Set the current HP of the living player.", Effect = CommandEffect.Idempotent)]
        internal static ExitCode SetPlayerHealth(
            CommandContext cmd,
            [CliArg("value", "HP above 0, up to the maximum", Required = true)] float value,
            [CliArg(EXPECTED_ASSETS_PATH, EXPECTED_ASSETS_PATH_HELP)] string expectedAssetsPath = null)
        {
            return WriteResponse(cmd, expectedAssetsPath, () => AIDebugStateOverrides.SetPlayerHealth(value));
        }

        /// <summary>
        ///     プレイヤーのバリア量を変えます。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="value"> 0 以上のバリア量です。 </param>
        /// <param name="expectedAssetsPath"> 操作したいプロジェクトの Assets フォルダです。空なら照合しません。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand(GROUP, "player_barrier", "Set the player barrier. 0 removes it.", Effect = CommandEffect.Idempotent)]
        internal static ExitCode SetPlayerBarrier(
            CommandContext cmd,
            [CliArg("value", "Barrier amount, capped at the maximum HP", Required = true)] float value,
            [CliArg(EXPECTED_ASSETS_PATH, EXPECTED_ASSETS_PATH_HELP)] string expectedAssetsPath = null)
        {
            return WriteResponse(cmd, expectedAssetsPath, () => AIDebugStateOverrides.SetPlayerBarrier(value));
        }

        /// <summary>
        ///     プレイヤーの与ダメージ倍率を変えます。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="value"> 0 以上 1000 以下の倍率です。1 で元に戻します。 </param>
        /// <param name="expectedAssetsPath"> 操作したいプロジェクトの Assets フォルダです。空なら照合しません。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand(GROUP, "player_attack_multiplier", "Multiply damage dealt by the player. 1 restores it.", Effect = CommandEffect.Idempotent)]
        internal static ExitCode SetPlayerAttackMultiplier(
            CommandContext cmd,
            [CliArg("value", "Multiplier (0-1000)", Required = true)] float value,
            [CliArg(EXPECTED_ASSETS_PATH, EXPECTED_ASSETS_PATH_HELP)] string expectedAssetsPath = null)
        {
            return WriteResponse(cmd, expectedAssetsPath, () => AIDebugStateOverrides.SetPlayerAttackMultiplier(value));
        }

        /// <summary>
        ///     付与した無敵と与ダメージ倍率を外します。HP とバリアは戻しません。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="expectedAssetsPath"> 操作したいプロジェクトの Assets フォルダです。空なら照合しません。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand(GROUP, "state_clear", "Remove invincibility and the attack multiplier set by these commands.", Effect = CommandEffect.Idempotent)]
        internal static ExitCode ClearStates(
            CommandContext cmd,
            [CliArg(EXPECTED_ASSETS_PATH, EXPECTED_ASSETS_PATH_HELP)] string expectedAssetsPath = null)
        {
            return WriteResponse(cmd, expectedAssetsPath, AIDebugStateOverrides.Clear);
        }

        /// <summary>
        ///     プロジェクトを照合してから処理を呼び、その JSON をそのまま書き出します。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="expectedAssetsPath"> 操作したいプロジェクトの Assets フォルダです。空なら照合しません。 </param>
        /// <param name="createJson"> 応答の JSON を作る処理です。 </param>
        /// <returns> 終了コードです。 </returns>
        private static ExitCode WriteResponse(CommandContext cmd, string expectedAssetsPath, Func<string> createJson)
        {
            // 別のプロジェクトを開いた Editor に操作を送らないよう、処理を呼ぶ前に確かめる。
            cmd.Result.Write(IsExpectedProject(expectedAssetsPath)
                ? createJson()
                : AIDebugJson.Serialize(AIDebugJson.Object(("success", false), ("message", "Wrong Unity project"))));
            return ExitCode.Success;
        }

        /// <summary>
        ///     この Editor が、指定された Assets フォルダのプロジェクトを開いているか判定します。
        /// </summary>
        /// <param name="expectedAssetsPath"> Assets フォルダの絶対パスです。空なら照合しません。 </param>
        /// <returns> 一致するか、指定が空の場合は true です。 </returns>
        private static bool IsExpectedProject(string expectedAssetsPath)
        {
            return string.IsNullOrEmpty(expectedAssetsPath)
                || string.Equals(NormalizePath(Application.dataPath), NormalizePath(expectedAssetsPath), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     パスの区切り文字を揃えます。
        /// </summary>
        /// <param name="path"> 揃えるパスです。 </param>
        /// <returns> 区切りを / にしたパスです。 </returns>
        private static string NormalizePath(string path)
        {
            return path.Replace('\\', '/');
        }
    }
}
