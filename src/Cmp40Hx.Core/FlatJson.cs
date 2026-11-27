using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Web.Script.Serialization;

namespace Cmp40Hx.Core
{
    /// <summary>
    /// Reads and writes the flat string-only JSON objects used by cmp40hx-profiles.json and
    /// cmp40hx-updates.json. The output imitates PowerShell 5.1's ConvertTo-Json (4-space indent,
    /// two spaces after the colon, \u0026 for '&amp;'), so both versions can share the same files.
    /// </summary>
    internal static class FlatJson
    {
        /// <summary>Keys are case-insensitive, like PowerShell property access. Throws on invalid JSON.</summary>
        public static Dictionary<string, string> Parse(string json)
        {
            var serializer = new JavaScriptSerializer();
            var raw = serializer.DeserializeObject(json) as IDictionary<string, object>;
            if (raw == null) throw new FormatException("The JSON root is not an object.");

            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, object> pair in raw)
            {
                result[pair.Key] = pair.Value == null
                    ? string.Empty
                    : Convert.ToString(pair.Value, CultureInfo.InvariantCulture);
            }
            return result;
        }

        public static string Format(IEnumerable<KeyValuePair<string, string>> items)
        {
            var sb = new StringBuilder();
            sb.Append("{\r\n");
            bool first = true;
            foreach (KeyValuePair<string, string> item in items)
            {
                if (!first) sb.Append(",\r\n");
                first = false;
                sb.Append("    \"").Append(Escape(item.Key)).Append("\":  \"").Append(Escape(item.Value ?? string.Empty)).Append('"');
            }
            sb.Append("\r\n}");
            return sb.ToString();
        }

        private static string Escape(string s)
        {
            var sb = new StringBuilder(s.Length + 8);
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '&':
                    case '<':
                    case '>':
                    case '\'':
                        sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }
    }
}
