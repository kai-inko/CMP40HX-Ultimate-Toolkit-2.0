using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Cmp40Hx.Core
{
    /// <summary>
    /// Pure functions that pick a release from GitHub API JSON. Ports of Get-DartraidenRelease and
    /// the selection half of Get-UnlockerRelease.
    /// </summary>
    public static class ReleaseSelector
    {
        private static readonly Regex TwoPartTag = new Regex(@"^(\d+\.\d+)$");
        private static readonly Regex ArchiveName = new Regex(@"\.(zip|7z|rar)$", RegexOptions.IgnoreCase);

        /// <exception cref="PrepareException">No Windows release at or above <paramref name="min"/>, or it has no archive.</exception>
        public static DartraidenRelease SelectDartraiden(string releasesJson, bool preferNvenc, Version min)
        {
            object root = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(releasesJson);

            Version bestVersion = null;
            Dictionary<string, object> best = null;
            foreach (object item in Items(root))
            {
                var release = item as Dictionary<string, object>;
                if (release == null) continue;
                if (Get(release, "draft") is bool && (bool)Get(release, "draft")) continue;

                // Windows releases have a 2-part tag; Linux ones have 3 parts
                Match tag = TwoPartTag.Match(Text(release, "tag_name"));
                if (!tag.Success) continue;

                string name = Text(release, "name");
                if (name.Length > 0 && name.IndexOf("windows", StringComparison.OrdinalIgnoreCase) < 0) continue;

                Version version;
                if (!Version.TryParse(tag.Groups[1].Value, out version)) continue;
                if (version < min) continue;

                if (bestVersion == null || version > bestVersion)
                {
                    bestVersion = version;
                    best = release;
                }
            }

            if (best == null)
            {
                throw new PrepareException(DrvMsg.ErrorDartraidenNoReleaseFound, min.ToString());
            }

            string bestTag = Text(best, "tag_name");
            List<Dictionary<string, object>> assets = Items(Get(best, "assets"))
                .OfType<Dictionary<string, object>>()
                .Where(a => ArchiveName.IsMatch(Text(a, "name")))
                .ToList();
            if (assets.Count == 0)
            {
                throw new PrepareException(DrvMsg.ErrorDartraidenReleaseNoAssets, bestTag);
            }

            List<Dictionary<string, object>> nvenc = assets.Where(a => IsNvenc(Text(a, "name"))).ToList();
            List<Dictionary<string, object>> plain = assets.Where(a => !IsNvenc(Text(a, "name"))).ToList();
            Dictionary<string, object> pick = preferNvenc && nvenc.Count > 0 ? nvenc[0]
                : plain.Count > 0 ? plain[0]
                : assets[0];

            return new DartraidenRelease(
                bestTag,
                Text(pick, "name"),
                Text(pick, "browser_download_url"),
                IsNvenc(Text(pick, "name")),
                string.Join(", ", assets.Select(a => Text(a, "name"))));
        }

        /// <exception cref="PrepareException">
        /// The release has no CMP40HXWindowsUnlock.zip (code UnlockerReleaseNoZipFallback, arg = tag).
        /// The caller decides on the fallback release.
        /// </exception>
        public static UnlockerRelease SelectUnlocker(string latestJson)
        {
            var release = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }
                .DeserializeObject(latestJson) as Dictionary<string, object>;
            string tag = release == null ? string.Empty : Text(release, "tag_name");

            if (release != null)
            {
                foreach (Dictionary<string, object> asset in Items(Get(release, "assets")).OfType<Dictionary<string, object>>())
                {
                    if (string.Equals(Text(asset, "name"), DownloadConstants.UnlockerZipName, StringComparison.OrdinalIgnoreCase))
                    {
                        return new UnlockerRelease(tag, Text(asset, "browser_download_url"));
                    }
                }
            }
            throw new PrepareException(DrvMsg.UnlockerReleaseNoZipFallback, tag);
        }

        private static bool IsNvenc(string name)
        {
            return name.IndexOf("nvenc", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static IEnumerable<object> Items(object value)
        {
            var list = value as System.Collections.IEnumerable;
            if (list == null || value is string) return new object[0];
            return list.Cast<object>();
        }

        private static object Get(Dictionary<string, object> map, string key)
        {
            object value;
            return map.TryGetValue(key, out value) ? value : null;
        }

        private static string Text(Dictionary<string, object> map, string key)
        {
            object value = Get(map, key);
            return value == null ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture);
        }
    }
}
