using System;
using System.Globalization;
using System.IO;
using System.Text;
using Cmp40Hx.Core;

namespace Cmp40Hx.App
{
    /// <summary>
    /// Builds the read-only report of "what is installed and which profile it is".
    /// Reads a profile snapshot without saving changes and asks WMI about the card.
    /// Blocking: call it from a background thread.
    /// </summary>
    internal static class StatusReport
    {
        public static string Build(AppPaths paths)
        {
            CmpDeviceInfo device = new WmiCmpDeviceProvider().Find();

            var sb = new StringBuilder();
            Line(sb, Strings.FolderLabel, paths.Root);

            sb.AppendLine();
            sb.AppendLine("== " + Strings.DeviceHeader + " ==");
            AppendDevice(sb, device);

            sb.AppendLine();
            AppConfig config;
            try { config = new ConfigStore(paths.ConfigFile).ReadSnapshot(); }
            catch (Exception ex) when (ex is FormatException || ex is IOException || ex is UnauthorizedAccessException)
            {
                Line(sb, Strings.ConfigLabel, Strings.ReadError + ex.Message);
                return sb.ToString();
            }
            Line(sb, Strings.ConfigLabel, Path.GetFileName(paths.ConfigFile) + " ("
                + (config == null ? Strings.NotSet : Strings.ConfigExisting) + ")");
            config = config ?? AppConfig.CreateDefault();

            sb.AppendLine();
            sb.AppendLine("== " + Strings.ProfilesHeader + " ==");
            Line(sb, Strings.LabelWork, Profile(config.WorkVersion, config.WorkInf));
            Line(sb, Strings.LabelGame, Profile(config.GameVersion, config.GameInf));
            Line(sb, Strings.LabelModel, string.IsNullOrWhiteSpace(config.GameModel) ? Strings.NotSet : config.GameModel);

            sb.AppendLine();
            sb.AppendLine("== " + Strings.ResultHeader + " ==");
            sb.AppendLine(Describe(ProfileDetector.Evaluate(device, config).Situation));
            return sb.ToString();
        }

        private static void AppendDevice(StringBuilder sb, CmpDeviceInfo device)
        {
            if (device == null)
            {
                sb.AppendLine(Strings.DeviceNotFound);
                return;
            }

            Line(sb, Strings.LabelDescription, device.Description);
            Line(sb, Strings.LabelInstanceId, device.InstanceId);
            Line(sb, Strings.LabelState, device.ProblemCode == 0 ? Strings.DeviceStatusOk : Strings.DeviceStatusProblem + device.ProblemCode);

            if (!device.HasDriver)
            {
                Line(sb, Strings.LabelDriver, Strings.NoDriver);
                return;
            }

            Line(sb, Strings.LabelVersion, device.Version);
            Line(sb, Strings.LabelDate, device.DriverDate.HasValue
                ? device.DriverDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : "-");
            Line(sb, Strings.LabelPublished, device.PublishedName);
            Line(sb, Strings.LabelProvider, device.Provider);
            Line(sb, Strings.LabelSigner, device.Signer);
        }

        private static string Profile(string version, string infPath)
        {
            if (string.IsNullOrWhiteSpace(infPath)) return Strings.NotSet;
            return (string.IsNullOrWhiteSpace(version) ? "?" : version) + "  |  " + infPath;
        }

        private static string Describe(DriverSituation situation)
        {
            switch (situation)
            {
                case DriverSituation.DeviceNotFound: return Strings.SituationNotFound;
                case DriverSituation.NoDriver: return Strings.SituationNoDriver;
                case DriverSituation.WorkProfile: return Strings.SituationWork;
                case DriverSituation.GameProfile: return Strings.SituationGame;
                default: return Strings.SituationUnknown;
            }
        }

        private static void Line(StringBuilder sb, string label, string value)
        {
            sb.AppendLine(label.PadRight(18) + ": " + (string.IsNullOrWhiteSpace(value) ? "-" : value));
        }
    }
}
