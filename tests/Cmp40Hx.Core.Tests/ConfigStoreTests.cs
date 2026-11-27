using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Xunit;

namespace Cmp40Hx.Core.Tests
{
    public class ConfigStoreTests
    {
        // A profiles file as written by the PowerShell version (BOM, \u0026 for '&', doubled backslashes).
        private static string PowerShellStyleJson(string workInf, string gameInf, bool withDirectories)
        {
            var sb = new StringBuilder();
            sb.Append("{\r\n");
            sb.Append("    \"HardwareId\":  \"PCI\\\\VEN_10DE\\u0026DEV_1F0B\",\r\n");
            sb.Append("    \"WorkInf\":  \"" + workInf.Replace("\\", "\\\\") + "\",\r\n");
            sb.Append("    \"WorkVersion\":  \"32.0.16.2101\",\r\n");
            if (withDirectories)
            {
                sb.Append("    \"WorkDirectory\":  \"C:\\\\pkg\\\\work\",\r\n");
                sb.Append("    \"GameDirectory\":  \"C:\\\\pkg\\\\game\",\r\n");
            }
            sb.Append("    \"GameInf\":  \"" + gameInf.Replace("\\", "\\\\") + "\",\r\n");
            sb.Append("    \"GameVersion\":  \"27.21.14.6089\"");
            if (withDirectories) sb.Append(",\r\n    \"GameModel\":  \"\"");
            sb.Append("\r\n}");
            return sb.ToString();
        }

        private static void WriteWithBom(string path, string text)
        {
            File.WriteAllText(path, text, new UTF8Encoding(true));
        }

        [Fact]
        public void ReadSnapshot_DoesNotWriteMissingLegacyOrInvalidFiles()
        {
            using (var dir = new TempDir())
            {
                string path = dir.Combine("cmp40hx-profiles.json");
                var store = new ConfigStore(path);
                Assert.Null(store.ReadSnapshot());
                Assert.False(File.Exists(path));

                WriteWithBom(path, PowerShellStyleJson(@"C:\pkg\work\Display.Driver\nvaci.inf", @"C:\pkg\game\x.inf", false));
                byte[] before = File.ReadAllBytes(path);
                Assert.Equal(@"C:\pkg\work", store.ReadSnapshot().WorkDirectory);
                Assert.Equal(before, File.ReadAllBytes(path));

                File.WriteAllText(path, "{\"HardwareId\":\"invalid\"}");
                before = File.ReadAllBytes(path);
                Assert.Throws<FormatException>(() => store.ReadSnapshot());
                Assert.Equal(before, File.ReadAllBytes(path));

                File.WriteAllText(path, "{\"HardwareId\":");
                before = File.ReadAllBytes(path);
                Assert.Throws<FormatException>(() => store.ReadSnapshot());
                Assert.Equal(before, File.ReadAllBytes(path));
                Assert.Single(Directory.GetFiles(Path.GetDirectoryName(path)));
            }
        }

        [Fact]
        public void Load_MissingFile_CreatesDefaultFile()
        {
            using (var dir = new TempDir())
            {
                string path = dir.Combine("cmp40hx-profiles.json");
                AppConfig config = new ConfigStore(path).Load();

                Assert.True(File.Exists(path));
                Assert.Equal(Cmp40HxConstants.HardwareId, config.HardwareId);
                Assert.Equal(string.Empty, config.WorkInf);
                Assert.Equal(string.Empty, config.GameModel);
            }
        }

        [Fact]
        public void Load_PowerShellFile_ReadsEveryFieldAndLeavesTheFileAlone()
        {
            using (var dir = new TempDir())
            {
                string path = dir.Combine("cmp40hx-profiles.json");
                string json = PowerShellStyleJson(@"C:\pkg\work\Display.Driver\nvaci.inf", @"C:\pkg\game\Display.Driver\nvaci.inf", true);
                WriteWithBom(path, json);
                byte[] before = File.ReadAllBytes(path);

                AppConfig config = new ConfigStore(path).Load();

                Assert.Equal(Cmp40HxConstants.HardwareId, config.HardwareId);
                Assert.Equal(@"C:\pkg\work\Display.Driver\nvaci.inf", config.WorkInf);
                Assert.Equal("32.0.16.2101", config.WorkVersion);
                Assert.Equal(@"C:\pkg\work", config.WorkDirectory);
                Assert.Equal(@"C:\pkg\game", config.GameDirectory);
                Assert.Equal("27.21.14.6089", config.GameVersion);
                Assert.Equal(string.Empty, config.GameModel);
                Assert.Equal(before, File.ReadAllBytes(path));
            }
        }

        [Fact]
        public void Load_OldFileWithoutFolderFields_MigratesAndSaves()
        {
            using (var dir = new TempDir())
            {
                string path = dir.Combine("cmp40hx-profiles.json");
                WriteWithBom(path, PowerShellStyleJson(@"C:\pkg\work\Display.Driver\nvaci.inf", @"C:\pkg\game\other\x.inf", false));

                AppConfig config = new ConfigStore(path).Load();

                Assert.Equal(@"C:\pkg\work", config.WorkDirectory);
                Assert.Equal(@"C:\pkg\game\other", config.GameDirectory);
                Assert.Equal(string.Empty, config.GameModel);

                string rewritten = File.ReadAllText(path, Encoding.UTF8);
                Assert.Contains("\"WorkDirectory\"", rewritten);
                Assert.Contains("\"GameDirectory\"", rewritten);
                Assert.Contains("\"GameModel\"", rewritten);
            }
        }

        [Theory]
        [InlineData("this is not json")]
        [InlineData("[1, 2, 3]")]
        [InlineData("{ \"HardwareId\": \"PCI\\\\VEN_10DE&DEV_9999\" }")]
        [InlineData("{ \"WorkInf\": \"x\" }")]
        public void Load_InvalidFile_IsMovedAsideAndReplacedByDefaults(string content)
        {
            using (var dir = new TempDir())
            {
                string path = dir.Combine("cmp40hx-profiles.json");
                File.WriteAllText(path, content);

                AppConfig config = new ConfigStore(path).Load();

                Assert.Equal(Cmp40HxConstants.HardwareId, config.HardwareId);
                Assert.Equal(string.Empty, config.WorkInf);
                Assert.Single(Directory.GetFiles(dir.Path, "cmp40hx-profiles.json.invalid-*"));
                Assert.Equal(content, File.ReadAllText(Directory.GetFiles(dir.Path, "*.invalid-*")[0]));
                // The new file is valid and loads again without another backup.
                new ConfigStore(path).Load();
                Assert.Single(Directory.GetFiles(dir.Path, "*.invalid-*"));
            }
        }

        [Fact]
        public void Save_RereadsVersionsFromTheInfFilesAndTrimsModel()
        {
            using (var dir = new TempDir())
            {
                string work = dir.Write(SampleInf.Build(SampleInf.Cmp40HxModelLine), "work", "Display.Driver", "nvaci.inf");
                string game = dir.Write(SampleInf.BuildWith("DriverVer = 12/11/2020, 27.21.14.6089", SampleInf.DisplayClass,
                    SampleInf.Amd64Section, SampleInf.Cmp40HxModelLine), "game", "Display.Driver", "nvaci.inf");
                string path = dir.Combine("cmp40hx-profiles.json");
                var store = new ConfigStore(path);

                var config = new AppConfig { WorkInf = work, GameInf = game, GameModel = "  NVIDIA GeForce GTX 1660 SUPER  ", WorkVersion = "stale" };
                store.Save(config);
                AppConfig loaded = store.Load();

                Assert.Equal("32.0.16.2101", config.WorkVersion);
                Assert.Equal("32.0.16.2101", loaded.WorkVersion);
                Assert.Equal("27.21.14.6089", loaded.GameVersion);
                Assert.Equal("NVIDIA GeForce GTX 1660 SUPER", loaded.GameModel);
                Assert.Equal(work, loaded.WorkInf);
            }
        }

        [Fact]
        public void Save_MatchesPowerShellFormat()
        {
            using (var dir = new TempDir())
            {
                string path = dir.Combine("cmp40hx-profiles.json");
                new ConfigStore(path).Save(new AppConfig());

                byte[] bytes = File.ReadAllBytes(path);
                Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, new[] { bytes[0], bytes[1], bytes[2] });

                string text = File.ReadAllText(path, Encoding.UTF8);
                Assert.StartsWith("{\r\n    \"HardwareId\":  \"PCI\\\\VEN_10DE\\u0026DEV_1F0B\",\r\n", text);
                Assert.EndsWith("\"GameModel\":  \"\"\r\n}", text);
                Assert.False(File.Exists(path + ".tmp"));
            }
        }

        [Fact]
        public void Save_ThenLoad_RoundTripsPathsWithBackslashesAndUnicode()
        {
            using (var dir = new TempDir())
            {
                string path = dir.Combine("cmp40hx-profiles.json");
                var store = new ConfigStore(path);
                var config = new AppConfig { WorkDirectory = @"C:\Thư mục\driver & more", GameModel = "Model \"X\"" };

                store.Save(config);
                AppConfig loaded = store.Load();

                Assert.Equal(@"C:\Thư mục\driver & more", loaded.WorkDirectory);
                Assert.Equal("Model \"X\"", loaded.GameModel);
            }
        }
    }

    public class UpdateStateStoreTests
    {
        [Fact]
        public void MissingOrInvalidFile_GivesEmptyState()
        {
            using (var dir = new TempDir())
            {
                string path = dir.Combine("cmp40hx-updates.json");
                Assert.Equal(string.Empty, new UpdateStateStore(path).Load().UnlockerTag);

                File.WriteAllText(path, "garbage");
                Assert.Equal(string.Empty, new UpdateStateStore(path).Load().UnlockerTag);
            }
        }

        [Fact]
        public void SaveThenLoad_RoundTrips()
        {
            using (var dir = new TempDir())
            {
                var store = new UpdateStateStore(dir.Combine("cmp40hx-updates.json"));
                store.Save(new UpdateState { UnlockerTag = "v2.0.2" });
                Assert.Equal("v2.0.2", store.Load().UnlockerTag);
            }
        }

        [Fact]
        public void ReadsThePowerShellFile()
        {
            using (var dir = new TempDir())
            {
                string path = dir.Combine("cmp40hx-updates.json");
                File.WriteAllText(path, "{\r\n    \"UnlockerTag\":  \"v2.0.2\"\r\n}", new UTF8Encoding(true));
                Assert.Equal("v2.0.2", new UpdateStateStore(path).Load().UnlockerTag);
            }
        }
    }

    public class FileLogTests
    {
        [Fact]
        public void Write_AppendsTimestampedLinesWithASingleBom()
        {
            using (var dir = new TempDir())
            {
                string path = dir.Combine("logs", "cmp40hx-switch.log");
                var log = new FileLog(path);

                log.Write("first");
                log.Write("Tiếng Việt");

                string text = File.ReadAllText(path, Encoding.UTF8);
                string[] lines = text.Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
                Assert.Equal(2, lines.Length);
                Assert.Matches(new Regex(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}  first$"), lines[0]);
                Assert.EndsWith("  Tiếng Việt", lines[1]);

                // Count the UTF-8 BOM byte sequence (EF BB BF) in the raw bytes: exactly one, at the very start.
                // Do not use a string Assert here: culture-sensitive comparison treats U+FEFF as ignorable.
                byte[] bytes = File.ReadAllBytes(path);
                int boms = 0;
                for (int i = 0; i + 2 < bytes.Length; i++)
                {
                    if (bytes[i] == 0xEF && bytes[i + 1] == 0xBB && bytes[i + 2] == 0xBF) boms++;
                }
                Assert.Equal(1, boms);
                Assert.Equal(0xEF, bytes[0]);
                Assert.DoesNotContain("\uFEFF", text, StringComparison.Ordinal);
            }
        }

        [Fact]
        public void Write_NeverThrowsWhenThePathIsUnusable()
        {
            using (var dir = new TempDir())
            {
                // A file where a folder is needed: creating the log folder must fail.
                string blocker = dir.Write("x", "blocker");
                var log = new FileLog(Path.Combine(blocker, "sub", "log.txt"));
                log.Write("ignored");
            }
        }
    }
}
