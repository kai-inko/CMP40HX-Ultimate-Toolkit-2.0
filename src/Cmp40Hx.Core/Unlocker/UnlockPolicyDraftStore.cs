using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Cmp40Hx.Core
{
    /// <summary>Toolkit-only draft, deliberately separate from the live Unlocker registry policy.</summary>
    public sealed class UnlockPolicyDraftStore
    {
        private readonly string _path;

        public UnlockPolicyDraftStore(AppPaths paths)
        {
            _path = Path.Combine(paths.Root, "cmp40hx-gen2-policy-draft.json");
        }

        public UnlockPolicy Load()
        {
            Dictionary<string, string> values;
            try { values = FlatJson.Parse(File.ReadAllText(_path)); }
            catch (FileNotFoundException) { return UnlockPolicy.Default(); }
            catch (DirectoryNotFoundException) { return UnlockPolicy.Default(); }

            var defaults = UnlockPolicy.Default();
            int strategy = ReadInt(values, "Strategy", (int)defaults.Strategy);
            return new UnlockPolicy
            {
                Strategy = NormalizeStrategy((DriverStrategy)strategy),
                Gen2AutoHard = ReadInt(values, "Stage2Fallback", 0) == 1,
                RetryCount = UnlockPolicy.ClampRetryCount(ReadInt(values, "RetryCount", defaults.RetryCount)),
                RetryIntervalMinutes = UnlockPolicy.ClampInterval(ReadInt(values, "RetryIntervalMinutes", defaults.RetryIntervalMinutes))
            };
        }

        public void Save(UnlockPolicy draft)
        {
            if (draft == null) throw new ArgumentNullException(nameof(draft));
            ConfigStore.WriteAtomically(_path, FlatJson.Format(new[]
            {
                Value("Strategy", (int)NormalizeStrategy(draft.Strategy)),
                Value("Stage2Fallback", draft.Gen2AutoHard ? 1 : 0),
                Value("RetryCount", UnlockPolicy.ClampRetryCount(draft.RetryCount)),
                Value("RetryIntervalMinutes", UnlockPolicy.ClampInterval(draft.RetryIntervalMinutes))
            }));
        }

        private static int ReadInt(IDictionary<string, string> values, string key, int fallback)
        {
            string value;
            int parsed;
            return values.TryGetValue(key, out value) &&
                int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) ? parsed : fallback;
        }

        private static DriverStrategy NormalizeStrategy(DriverStrategy value) =>
            value == DriverStrategy.Retry || value == DriverStrategy.Watchdog ? value : DriverStrategy.Unload;

        private static KeyValuePair<string, string> Value(string key, int value) =>
            new KeyValuePair<string, string>(key, value.ToString(CultureInfo.InvariantCulture));
    }
}
