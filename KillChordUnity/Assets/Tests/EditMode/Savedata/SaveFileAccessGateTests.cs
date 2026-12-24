using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using NUnit.Framework;
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Tests.EditMode.Savedata
{
    /// <summary>
    ///     同じセーブファイルへの読み書きが重なったときの動きを検証します。
    /// </summary>
    public sealed class SaveFileAccessGateTests
    {
        /// <summary>
        ///     テストごとに空の一時フォルダを用意します。
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _directoryPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directoryPath);
            _filePath = Path.Combine(_directoryPath, "Test.sav");
        }

        /// <summary>
        ///     一時フォルダを消します。
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_directoryPath, true);
        }

        /// <summary>
        ///     待たずに続けて保存しても例外が出ず、最後に頼んだ内容が残ることを確認します。
        /// </summary>
        [Test]
        public async Task WriteAsync_Overlapped_KeepsLastContent()
        {
            Task[] tasks = new Task[WRITE_COUNT];
            for (int i = 0; i < WRITE_COUNT; i++)
            {
                tasks[i] = WriteAsync($"content{i}");
            }

            await Task.WhenAll(tasks);

            Assert.That(File.ReadAllText(_filePath), Is.EqualTo($"content{WRITE_COUNT - 1}"));
        }

        /// <summary>
        ///     2回保存すると、1つ前の内容が予備に残ることを確認します。
        /// </summary>
        [Test]
        public async Task WriteAsync_Twice_KeepsPreviousContentAsBackup()
        {
            await WriteAsync("first");
            await WriteAsync("second");

            Assert.That(File.ReadAllText(_filePath), Is.EqualTo("second"));
            Assert.That(File.ReadAllText(BackupPath), Is.EqualTo("first"));
        }

        /// <summary>
        ///     保存を取り消しても、それまでの内容が残り、次の保存ができることを確認します。
        /// </summary>
        [Test]
        public async Task WriteAsync_Cancelled_KeepsContentAndAllowsNextWrite()
        {
            await WriteAsync("first");
            using CancellationTokenSource cancellation = new();
            cancellation.Cancel();

            bool isCancelled = false;
            try
            {
                await SaveFileAccessGate.WriteAsync(
                    _filePath, BackupPath, Encoding.UTF8.GetBytes("cancelled"), cancellation.Token);
            }
            catch (OperationCanceledException)
            {
                isCancelled = true;
            }

            Assert.That(isCancelled, Is.True);
            Assert.That(File.ReadAllText(_filePath), Is.EqualTo("first"));
            await WriteAsync("second");
            Assert.That(File.ReadAllText(_filePath), Is.EqualTo("second"));
        }

        private const int WRITE_COUNT = 20;

        private string _directoryPath;
        private string _filePath;

        /// <summary> 予備のファイルのパスです。 </summary>
        private string BackupPath => _filePath + ".bak";

        /// <summary>
        ///     文字列をテスト用のファイルへ保存します。
        /// </summary>
        /// <param name="content"> 保存する文字列です。 </param>
        /// <returns> 保存の完了を待つTaskです。 </returns>
        private Task WriteAsync(string content)
        {
            return SaveFileAccessGate.WriteAsync(
                _filePath, BackupPath, Encoding.UTF8.GetBytes(content), CancellationToken.None);
        }
    }
}
