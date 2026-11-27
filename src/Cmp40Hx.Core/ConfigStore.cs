using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Cmp40Hx.Core
{
    /// <summary>Content of cmp40hx-profiles.json. Field names match the PowerShell version.</summary>
    public sealed class AppConfig
    {
        public AppConfig()
        {
            HardwareId = Cmp40HxConstants.HardwareId;
            WorkInf = WorkVersion = WorkDirectory = string.Empty;
            GameInf = GameVersion = GameDirectory = GameModel = string.Empty;
        }

        public string HardwareId { get; set; }
        public string WorkInf { get; set; }
        public string WorkVersion { get; set; }
        public string WorkDirectory { get; set; }
        public string GameDirectory { get; set; }
        public string GameInf { get; set; }
        public string GameVersion { get; set; }
        public string GameModel { get; set; }

        public static AppConfig CreateDefault()
        {
            return new AppConfig();
        }
    }

    /// <summary>
    /// Loads and saves cmp40hx-profiles.json. Port of Get-Config / Save-Config / New-DefaultConfig:
    /// a missing file is created, an invalid one is moved to "*.invalid-yyyyMMdd-HHmmss" and replaced by
    /// defaults, and files from older versions are migrated (missing folder fields are derived from the INF paths).
    /// </summary>
    public sealed class ConfigStore
    {
        private static readonly Encoding Utf8WithBom = new UTF8Encoding(true);
        private readonly ILog _log;

        public ConfigStore(string filePath, ILog log = null)
        {
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("filePath is empty.", "filePath");
            FilePath = filePath;
            _log = log ?? NullLog.Instance;
        }

        public string FilePath { get; private set; }

        /// <summary>Reads a profile snapshot without creating, replacing, or migrating its file.</summary>
        public AppConfig ReadSnapshot()
        {
            string json;
            try { json = File.ReadAllText(FilePath, Encoding.UTF8); }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
            try { return Parse(json, out _); }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                throw new FormatException(ex.Message, ex);
            }
        }

        public AppConfig Load()
        {
            if (!File.Exists(FilePath))
            {
                AppConfig fresh = AppConfig.CreateDefault();
                Save(fresh);
                return fresh;
            }

            AppConfig config;
            bool migrated;
            try
            {
                config = Parse(File.ReadAllText(FilePath, Encoding.UTF8), out migrated);
            }
            catch (Exception ex)
            {
                string backup = FilePath + ".invalid-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
                try { File.Move(FilePath, backup); }
                catch (IOException) { }
                _log.Write("Invalid config (" + ex.Message + ") moved to " + backup);

                AppConfig fresh = AppConfig.CreateDefault();
                Save(fresh);
                return fresh;
            }

            if (migrated) Save(config);
            return config;
        }

        /// <summary>
        /// Writes the config. Like the PowerShell version, it first re-reads WorkVersion / GameVersion
        /// from the INF files, so saved versions always match what is on disk (empty if the INF is gone).
        /// </summary>
        public void Save(AppConfig config)
        {
            if (config == null) throw new ArgumentNullException("config");

            config.GameModel = (config.GameModel ?? string.Empty).Trim();
            config.WorkVersion = InfFile.GetDriverVersion(config.WorkInf);
            config.GameVersion = InfFile.GetDriverVersion(config.GameInf);

            var items = new List<KeyValuePair<string, string>>
            {
                Pair("HardwareId", config.HardwareId),
                Pair("WorkInf", config.WorkInf),
                Pair("WorkVersion", config.WorkVersion),
                Pair("WorkDirectory", config.WorkDirectory),
                Pair("GameDirectory", config.GameDirectory),
                Pair("GameInf", config.GameInf),
                Pair("GameVersion", config.GameVersion),
                Pair("GameModel", config.GameModel)
            };

            WriteAtomically(FilePath, FlatJson.Format(items));
        }

        private static AppConfig Parse(string json, out bool migrated)
        {
            Dictionary<string, string> map = FlatJson.Parse(json);

            string hardwareId = Get(map, "HardwareId");
            if (!string.Equals(hardwareId, Cmp40HxConstants.HardwareId, StringComparison.OrdinalIgnoreCase))
            {
                throw new FormatException("HardwareId in the config is missing or wrong.");
            }

            var config = new AppConfig
            {
                HardwareId = hardwareId,
                WorkInf = Get(map, "WorkInf"),
                WorkVersion = Get(map, "WorkVersion"),
                WorkDirectory = Get(map, "WorkDirectory"),
                GameDirectory = Get(map, "GameDirectory"),
                GameInf = Get(map, "GameInf"),
                GameVersion = Get(map, "GameVersion"),
                GameModel = Get(map, "GameModel")
            };

            migrated = false;
            if (!map.ContainsKey("GameModel")) migrated = true;
            if (!map.ContainsKey("WorkDirectory"))
            {
                config.WorkDirectory = DriverFolderResolver.GetFolderFromInf(config.WorkInf);
                migrated = true;
            }
            if (!map.ContainsKey("GameDirectory"))
            {
                config.GameDirectory = DriverFolderResolver.GetFolderFromInf(config.GameInf);
                migrated = true;
            }
            return config;
        }

        private static string Get(IDictionary<string, string> map, string key)
        {
            string value;
            return map.TryGetValue(key, out value) ? value : string.Empty;
        }

        private static KeyValuePair<string, string> Pair(string key, string value)
        {
            return new KeyValuePair<string, string>(key, value ?? string.Empty);
        }

        internal static void WriteAtomically(string path, string text)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            string temp = path + ".tmp";
            File.WriteAllText(temp, text, Utf8WithBom);
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }

    /// <summary>Content of cmp40hx-updates.json.</summary>
    public sealed class UpdateState
    {
        public UpdateState() { UnlockerTag = string.Empty; }
        public string UnlockerTag { get; set; }
    }

    /// <summary>Port of Get-UpdateState / Save-UpdateState. A missing or unreadable file gives an empty state.</summary>
    public sealed class UpdateStateStore
    {
        private readonly string _path;

        public UpdateStateStore(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("filePath is empty.", "filePath");
            _path = filePath;
        }

        public UpdateState Load()
        {
            var state = new UpdateState();
            if (!File.Exists(_path)) return state;

            try
            {
                Dictionary<string, string> map = FlatJson.Parse(File.ReadAllText(_path, Encoding.UTF8));
                string tag;
                if (map.TryGetValue("UnlockerTag", out tag)) state.UnlockerTag = tag;
            }
            catch (Exception) { }
            return state;
        }

        public void Save(UpdateState state)
        {
            if (state == null) throw new ArgumentNullException("state");
            var items = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("UnlockerTag", state.UnlockerTag ?? string.Empty)
            };
            ConfigStore.WriteAtomically(_path, FlatJson.Format(items));
        }
    }
}
