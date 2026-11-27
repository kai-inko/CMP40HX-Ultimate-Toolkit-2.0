using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Xunit;

namespace Cmp40Hx.Core.Tests
{
    internal sealed class FakeUnlockRegistry : IUnlockPolicyRegistry
    {
        public bool Exists;
        public readonly Dictionary<string, int> Values = new Dictionary<string, int>();

        public bool KeyExists() { return Exists; }

        public int GetDword(string name, int defaultValue)
        {
            int value;
            return Values.TryGetValue(name, out value) ? value : defaultValue;
        }

        public void SetDword(string name, int value) { Exists = true; Values[name] = value; }
    }

    public class UnlockerTests
    {
        // ---- policy ----

        [Fact]
        public void Policy_MissingKeyLoadsDefaults()
        {
            UnlockPolicy p = new UnlockPolicyStore(new FakeUnlockRegistry()).Load();

            Assert.Equal(DriverStrategy.Unload, p.Strategy);
            Assert.False(p.Gen2AutoHard);
            Assert.Equal(3, p.RetryCount);
            Assert.Equal(1, p.RetryIntervalMinutes);
        }

        [Theory]
        [InlineData(0, DriverStrategy.Unload)]
        [InlineData(1, DriverStrategy.Retry)]
        [InlineData(2, DriverStrategy.Watchdog)]
        [InlineData(7, DriverStrategy.Unload)]
        public void Policy_StrategyValueMapsToEnum(int stored, DriverStrategy expected)
        {
            var reg = new FakeUnlockRegistry();
            reg.Values[UnlockPolicyStore.StrategyValue] = stored;

            Assert.Equal(expected, new UnlockPolicyStore(reg).Load().Strategy);
        }

        [Fact]
        public void Policy_LoadClampsOutOfRangeValues()
        {
            var reg = new FakeUnlockRegistry();
            reg.Values[UnlockPolicyStore.RetryCountValue] = 99;
            reg.Values[UnlockPolicyStore.IntervalValue] = 0;

            UnlockPolicy p = new UnlockPolicyStore(reg).Load();

            Assert.Equal(12, p.RetryCount);
            Assert.Equal(1, p.RetryIntervalMinutes);
        }

        [Fact]
        public void Policy_SaveThenLoadRoundTripsAndClamps()
        {
            var reg = new FakeUnlockRegistry();
            var store = new UnlockPolicyStore(reg);

            store.Save(new UnlockPolicy { Strategy = DriverStrategy.Watchdog, Gen2AutoHard = true, RetryCount = 5, RetryIntervalMinutes = 999 });
            UnlockPolicy p = store.Load();

            Assert.True(reg.Exists);
            Assert.Equal(DriverStrategy.Watchdog, p.Strategy);
            Assert.True(p.Gen2AutoHard);
            Assert.Equal(5, p.RetryCount);
            Assert.Equal(240, p.RetryIntervalMinutes);
            Assert.Equal(2, reg.Values[UnlockPolicyStore.StrategyValue]);
        }

        // ---- install detection ----

        [Fact]
        public void Detector_FalseWhenNothingExists()
        {
            using (var dir = new TempDir())
            {
                var d = new UnlockerInstallDetector(new FakeUnlockRegistry(), dir.Combine("pd"), dir.Combine("win"));
                Assert.False(d.IsInstalled());
            }
        }

        [Fact]
        public void Detector_TrueWhenRegistryKeyExists()
        {
            using (var dir = new TempDir())
            {
                var d = new UnlockerInstallDetector(new FakeUnlockRegistry { Exists = true }, dir.Combine("pd"), dir.Combine("win"));
                Assert.True(d.IsInstalled());
            }
        }

        [Fact]
        public void Detector_TrueWhenTaskFileExists()
        {
            using (var dir = new TempDir())
            {
                dir.Write("x", "win", "System32", "Tasks", UnlockerInstallDetector.TaskName);
                var d = new UnlockerInstallDetector(new FakeUnlockRegistry(), dir.Combine("pd"), dir.Combine("win"));
                Assert.True(d.HasGen2Task());
                Assert.True(d.IsInstalled());
            }
        }

        [Fact]
        public void Detector_BackupDriverMustBeNonEmpty()
        {
            using (var dir = new TempDir())
            {
                dir.Write("", "pd", "40HXUnlock", "drivers", "ThrottleStop.sys");
                var d = new UnlockerInstallDetector(new FakeUnlockRegistry(), dir.Combine("pd"), dir.Combine("win"));
                Assert.False(d.HasDriverBackup());

                dir.Write("data", "pd", "40HXUnlock", "drivers", "WinRing0x64.sys");
                Assert.True(d.HasDriverBackup());
            }
        }

        // ---- log tailer ----

        [Fact]
        public void Tailer_HoldsBackAnUnfinishedLineUntilFinal()
        {
            using (var dir = new TempDir())
            {
                string path = dir.Write("one\r\ntw", "a.log");
                var tailer = new LogFileTailer(path);

                Assert.Equal(new[] { "one" }, tailer.ReadNew(false));
                Assert.Empty(tailer.ReadNew(false));

                File.AppendAllText(path, "o\r\n\r\nthree");
                Assert.Equal(new[] { "two" }, tailer.ReadNew(false));
                Assert.Equal(new[] { "three" }, tailer.ReadNew(true));
            }
        }

        [Fact]
        public void Tailer_MissingFileGivesNoLines()
        {
            using (var dir = new TempDir())
            {
                Assert.Empty(new LogFileTailer(dir.Combine("none.log")).ReadNew(true));
            }
        }

        [Fact]
        public void Tailer_ReadsUtf8Text()
        {
            using (var dir = new TempDir())
            {
                string path = dir.Combine("u.log");
                File.WriteAllText(path, "Đã xong\n", new UTF8Encoding(false));

                Assert.Equal(new[] { "Đã xong" }, new LogFileTailer(path).ReadNew(false));
            }
        }

        // ---- translator ----

        [Fact]
        public void Translator_ReplacesCaseInsensitivelyAndKeepsTheRest()
        {
            var t = new LogTranslator(new[] { new KeyValuePair<string, string>("Installation complete!", "Xong!") });

            Assert.Equal("[ok] Xong! (1)", t.Translate("[ok] installation COMPLETE! (1)"));
        }

        [Fact]
        public void Translator_AppliesRulesInOrderAndTreatsKeysAsLiteralText()
        {
            var t = new LogTranslator(new[]
            {
                new KeyValuePair<string, string>("a.b", "X$1"),
                new KeyValuePair<string, string>("X$1", "Y")
            });

            Assert.Equal("Y axb", t.Translate("a.b axb"));
        }

        // ---- runner ----

        [Fact]
        public void Runner_ThrowsWhenExeIsMissing()
        {
            using (var dir = new TempDir())
            {
                Assert.Throws<FileNotFoundException>(() =>
                    new InstallerRunner(null).Run(dir.Combine("none.exe"), new string[0], dir.Path, null, CancellationToken.None));
            }
        }
    }
}
