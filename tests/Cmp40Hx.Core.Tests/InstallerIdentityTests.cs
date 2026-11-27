using Xunit;

namespace Cmp40Hx.Core.Tests
{
    public class InstallerIdentityTests
    {
        [Fact]
        public void ReadsOnlyTheConfiguredSidecarAndDetectsDifferentBytes()
        {
            using (var dir = new TempDir())
            {
                var paths = new AppPaths(dir.Path);
                var locations = new UnlockerLocations(paths);
                dir.Write("abc", UnlockerLocations.InstallerFileName);
                Assert.Null(InstallerIdentity.ReadSha256(locations));

                dir.Write("abc", Cmp40HxConstants.UnlockerDirectoryName, UnlockerLocations.InstallerFileName);
                var hash = InstallerIdentity.ReadSha256(locations);
                Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", hash);
                Assert.NotEqual(InstallerIdentity.InspectedSha256, hash);
            }
        }
    }
}
