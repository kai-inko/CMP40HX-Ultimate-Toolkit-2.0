using System;
using Xunit;

namespace Cmp40Hx.Core.Tests
{
    public class ProfileDetectorTests
    {
        private static CmpDeviceInfo DeviceWithDriver(string version)
        {
            return new CmpDeviceInfo
            {
                InstanceId = @"PCI\VEN_10DE&DEV_1F0B&SUBSYS_88041043&REV_A1\4&1234&0&0008",
                Description = "NVIDIA CMP 40HX",
                HasDriver = true,
                Version = version,
                PublishedName = "oem2.inf",
                Signer = "Test Signer"
            };
        }

        private static AppConfig Config(string workVersion, string gameVersion)
        {
            return new AppConfig { WorkVersion = workVersion, GameVersion = gameVersion };
        }

        [Fact]
        public void NoDevice_IsDeviceNotFound()
        {
            DriverStatus status = ProfileDetector.Evaluate(null, Config("32.0.16.2101", "27.21.14.6089"));
            Assert.Equal(DriverSituation.DeviceNotFound, status.Situation);
            Assert.Equal(DriverProfile.None, status.Next);
            Assert.Null(status.Device);
        }

        [Fact]
        public void FreshInstall_DeviceWithoutDriver_IsNoDriver_EvenWithEmptyConfig()
        {
            var device = new CmpDeviceInfo { InstanceId = "x", Description = "Video Controller", HasDriver = false };
            DriverStatus status = ProfileDetector.Evaluate(device, new AppConfig());
            Assert.Equal(DriverSituation.NoDriver, status.Situation);
            Assert.Same(device, status.Device);
            Assert.Equal(DriverProfile.None, status.Next);
        }

        [Fact]
        public void MatchingWorkVersion_IsWorkProfile_AndNextIsGame()
        {
            DriverStatus status = ProfileDetector.Evaluate(DeviceWithDriver("32.0.16.2101"), Config("32.0.16.2101", "27.21.14.6089"));
            Assert.Equal(DriverSituation.WorkProfile, status.Situation);
            Assert.Equal(DriverProfile.Work, status.Current);
            Assert.Equal(DriverProfile.Game, status.Next);
        }

        [Fact]
        public void MatchingGameVersion_IsGameProfile_AndNextIsWork()
        {
            DriverStatus status = ProfileDetector.Evaluate(DeviceWithDriver("27.21.14.6089"), Config("32.0.16.2101", "27.21.14.6089"));
            Assert.Equal(DriverSituation.GameProfile, status.Situation);
            Assert.Equal(DriverProfile.Game, status.Current);
            Assert.Equal(DriverProfile.Work, status.Next);
        }

        [Fact]
        public void VersionWithDatePrefix_StillMatches()
        {
            DriverStatus status = ProfileDetector.Evaluate(DeviceWithDriver("10/19/2026 32.0.16.2101"), Config("32.0.16.2101", ""));
            Assert.Equal(DriverSituation.WorkProfile, status.Situation);
        }

        [Fact]
        public void ExistingDriverThatMatchesNothing_IsUnknown_ButKeepsTheDeviceDetails()
        {
            DriverStatus status = ProfileDetector.Evaluate(DeviceWithDriver("32.0.16.2101"), new AppConfig());
            Assert.Equal(DriverSituation.UnknownProfile, status.Situation);
            Assert.Equal(DriverProfile.None, status.Next);
            Assert.Equal("oem2.inf", status.Device.PublishedName);
            Assert.Equal("32.0.16.2101", status.Device.Version);
        }

        [Fact]
        public void EmptySavedVersions_NeverMatch()
        {
            DriverStatus status = ProfileDetector.Evaluate(DeviceWithDriver("32.0.16.2101"), Config("", ""));
            Assert.Equal(DriverSituation.UnknownProfile, status.Situation);
        }

        [Fact]
        public void SameVersionInBothProfiles_GameWins()
        {
            DriverStatus status = ProfileDetector.Evaluate(DeviceWithDriver("1.2.3.4"), Config("1.2.3.4", "1.2.3.4"));
            Assert.Equal(DriverSituation.GameProfile, status.Situation);
        }

        [Fact]
        public void NullConfig_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ProfileDetector.Evaluate(DeviceWithDriver("1.2.3.4"), null));
        }
    }
}
