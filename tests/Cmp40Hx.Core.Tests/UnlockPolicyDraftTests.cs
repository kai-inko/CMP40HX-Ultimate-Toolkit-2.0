using System.IO;
using Xunit;

namespace Cmp40Hx.Core.Tests
{
    public class UnlockPolicyDraftTests
    {
        [Fact]
        public void MissingDraftUsesDefaultsWithoutCreatingFiles()
        {
            using (var dir = new TempDir())
            {
                var draft = new UnlockPolicyDraftStore(new AppPaths(dir.Path)).Load();
                Assert.Equal(DriverStrategy.Unload, draft.Strategy);
                Assert.False(draft.Gen2AutoHard);
                Assert.Equal(3, draft.RetryCount);
                Assert.Equal(1, draft.RetryIntervalMinutes);
                Assert.Empty(Directory.GetFileSystemEntries(dir.Path));
            }
        }

        [Fact]
        public void SavesAndReplacesOnlyTheDraftWithinLegacyLimits()
        {
            using (var dir = new TempDir())
            {
                var paths = new AppPaths(dir.Path);
                var store = new UnlockPolicyDraftStore(paths);
                store.Save(UnlockPolicy.Default());
                store.Save(new UnlockPolicy
                {
                    Strategy = DriverStrategy.Retry,
                    Gen2AutoHard = true,
                    RetryCount = 13,
                    RetryIntervalMinutes = 0
                });

                var draft = new UnlockPolicyDraftStore(paths).Load();
                Assert.Equal(DriverStrategy.Retry, draft.Strategy);
                Assert.True(draft.Gen2AutoHard);
                Assert.Equal(12, draft.RetryCount);
                Assert.Equal(1, draft.RetryIntervalMinutes);
                Assert.Equal(dir.Combine("cmp40hx-gen2-policy-draft.json"), Assert.Single(Directory.GetFiles(dir.Path)));
            }
        }
    }
}
