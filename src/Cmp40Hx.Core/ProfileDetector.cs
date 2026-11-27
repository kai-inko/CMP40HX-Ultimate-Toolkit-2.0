using System;
using System.IO;

namespace Cmp40Hx.Core
{
    public enum DriverProfile
    {
        None,
        /// <summary>"GPU công suất tối đa": full-power graphics / AI profile.</summary>
        Work,
        /// <summary>"GPU chơi LOL / Valorant": profile that passes the anti-cheat.</summary>
        Game
    }

    public enum DriverSituation
    {
        /// <summary>No device with the CMP 40HX hardware ID exists.</summary>
        DeviceNotFound,
        /// <summary>Fresh install: the card is present but has no driver.</summary>
        NoDriver,
        /// <summary>A driver is installed and it is the saved Work driver.</summary>
        WorkProfile,
        /// <summary>A driver is installed and it is the saved Game driver.</summary>
        GameProfile,
        /// <summary>A driver is installed but it matches neither saved profile (or none is saved yet).</summary>
        UnknownProfile
    }

    public sealed class DriverStatus
    {
        public DriverSituation Situation { get; set; }
        public CmpDeviceInfo Device { get; set; }

        public DriverProfile Current { get; set; }

        /// <summary>The profile the toggle button would switch to; None when switching is not possible yet.</summary>
        public DriverProfile Next { get; set; }
    }

    public static class ProfileDetector
    {
        /// <summary>
        /// Decides which profile the installed driver belongs to by comparing versions with the saved config.
        /// The Game version is checked first, as in the PowerShell Update-UiState. A device with a driver
        /// that matches nothing, which is also what a new user sees, reports UnknownProfile but still carries
        /// the full device details for display.
        /// </summary>
        public static DriverStatus Evaluate(CmpDeviceInfo device, AppConfig config)
        {
            if (config == null) throw new ArgumentNullException("config");

            if (device == null)
            {
                return new DriverStatus { Situation = DriverSituation.DeviceNotFound, Current = DriverProfile.None, Next = DriverProfile.None };
            }
            if (!device.HasDriver)
            {
                return new DriverStatus { Situation = DriverSituation.NoDriver, Device = device, Current = DriverProfile.None, Next = DriverProfile.None };
            }

            if (DriverVersions.AreSame(device.Version, config.GameVersion))
            {
                return new DriverStatus { Situation = DriverSituation.GameProfile, Device = device, Current = DriverProfile.Game, Next = DriverProfile.Work };
            }
            if (DriverVersions.AreSame(device.Version, config.WorkVersion))
            {
                return new DriverStatus { Situation = DriverSituation.WorkProfile, Device = device, Current = DriverProfile.Work, Next = DriverProfile.Game };
            }
            return new DriverStatus { Situation = DriverSituation.UnknownProfile, Device = device, Current = DriverProfile.None, Next = DriverProfile.None };
        }
    }

    public enum InstallMode
    {
        /// <summary>The INF already lists the CMP 40HX hardware ID: install it as it is.</summary>
        Compatible,
        /// <summary>The INF only lists another model: install that model on the CMP 40HX.</summary>
        ForcedModel
    }

    public sealed class GameInstallPlan
    {
        public InstallMode Mode { get; set; }
        public string ModelName { get; set; }
    }

    public static class GameInstallPlanner
    {
        /// <summary>
        /// Port of Get-GameInstallSelection without the SetupAPI model check: the caller still asks
        /// ForcedModelDriverApi.ContainsModel before a real install.
        /// </summary>
        /// <exception cref="ToolkitException">GameInfMissing or GameModelNotInInf.</exception>
        public static GameInstallPlan Plan(string infPath, string modelName)
        {
            if (string.IsNullOrWhiteSpace(infPath) || !File.Exists(infPath))
            {
                throw new ToolkitException(ToolkitError.GameInfMissing, "No valid INF selected for the Game profile.");
            }
            if (InfFile.SupportsCmp40Hx(infPath))
            {
                return new GameInstallPlan { Mode = InstallMode.Compatible, ModelName = string.Empty };
            }
            if (!InfFile.ContainsText(infPath, modelName))
            {
                throw new ToolkitException(ToolkitError.GameModelNotInInf,
                    "The Game INF does not contain DEV_1F0B and does not contain the model name.");
            }
            return new GameInstallPlan { Mode = InstallMode.ForcedModel, ModelName = modelName };
        }
    }
}
