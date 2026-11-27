using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Cmp40Hx.Core;
using Xunit;

namespace Cmp40Hx.Core.Tests
{
    public class ReleaseSelectorTests
    {
        private const string Releases = @"[
          { ""tag_name"": ""572.83"", ""name"": ""Windows 572.83"", ""draft"": false, ""assets"": [
              { ""name"": ""patch-572.83.zip"", ""browser_download_url"": ""https://x/plain572.zip"" } ] },
          { ""tag_name"": ""576.02"", ""name"": ""Windows 576.02"", ""draft"": true, ""assets"": [
              { ""name"": ""draft.zip"", ""browser_download_url"": ""https://x/draft.zip"" } ] },
          { ""tag_name"": ""580.97.1"", ""name"": ""Linux 580.97.1"", ""draft"": false, ""assets"": [
              { ""name"": ""linux.zip"", ""browser_download_url"": ""https://x/linux.zip"" } ] },
          { ""tag_name"": ""581.15"", ""name"": ""Linux 581.15"", ""draft"": false, ""assets"": [
              { ""name"": ""notwin.zip"", ""browser_download_url"": ""https://x/notwin.zip"" } ] },
          { ""tag_name"": ""580.88"", ""name"": ""Windows 580.88"", ""draft"": false, ""assets"": [
              { ""name"": ""notes.txt"", ""browser_download_url"": ""https://x/notes.txt"" },
              { ""name"": ""patch-580.88.7z"", ""browser_download_url"": ""https://x/plain.7z"" },
              { ""name"": ""patch-580.88-NVENC.7z"", ""browser_download_url"": ""https://x/nvenc.7z"" } ] }
        ]";

        [Fact]
        public void Picks_highest_windows_release_and_prefers_nvenc()
        {
            DartraidenRelease r = ReleaseSelector.SelectDartraiden(Releases, true, new Version(0, 0));

            Assert.Equal("580.88", r.Tag);
            Assert.Equal("patch-580.88-NVENC.7z", r.AssetName);
            Assert.Equal("https://x/nvenc.7z", r.Url);
            Assert.True(r.IsNvenc);
            Assert.Equal("patch-580.88.7z, patch-580.88-NVENC.7z", r.AllNames);
        }

        [Fact]
        public void Falls_back_to_plain_asset_when_nvenc_not_preferred()
        {
            DartraidenRelease r = ReleaseSelector.SelectDartraiden(Releases, false, new Version(0, 0));
            Assert.Equal("patch-580.88.7z", r.AssetName);
            Assert.False(r.IsNvenc);
        }

        [Fact]
        public void Uses_nvenc_asset_when_it_is_the_only_one()
        {
            const string json = @"[{ ""tag_name"": ""600.10"", ""name"": ""Windows"", ""assets"": [
                { ""name"": ""only-nvenc.zip"", ""browser_download_url"": ""https://x/a.zip"" } ] }]";
            DartraidenRelease r = ReleaseSelector.SelectDartraiden(json, false, new Version(0, 0));
            Assert.Equal("only-nvenc.zip", r.AssetName);
        }

        [Fact]
        public void Throws_when_nothing_reaches_minimum_version()
        {
            var ex = Assert.Throws<PrepareException>(() =>
                ReleaseSelector.SelectDartraiden(Releases, true, new Version(999, 0)));
            Assert.Equal(DrvMsg.ErrorDartraidenNoReleaseFound, ex.Code);
        }

        [Fact]
        public void Throws_when_best_release_has_no_archive()
        {
            const string json = @"[{ ""tag_name"": ""600.10"", ""name"": ""Windows"", ""assets"": [
                { ""name"": ""readme.txt"", ""browser_download_url"": ""https://x/r.txt"" } ] }]";
            var ex = Assert.Throws<PrepareException>(() =>
                ReleaseSelector.SelectDartraiden(json, true, new Version(0, 0)));
            Assert.Equal(DrvMsg.ErrorDartraidenReleaseNoAssets, ex.Code);
            Assert.Equal("600.10", ex.Args[0]);
        }

        [Fact]
        public void Unlocker_zip_is_found_case_insensitively()
        {
            const string json = @"{ ""tag_name"": ""v2.1.0"", ""assets"": [
                { ""name"": ""other.zip"", ""browser_download_url"": ""https://x/o.zip"" },
                { ""name"": ""cmp40hxwindowsunlock.ZIP"", ""browser_download_url"": ""https://x/u.zip"" } ] }";
            UnlockerRelease r = ReleaseSelector.SelectUnlocker(json);
            Assert.Equal("v2.1.0", r.Tag);
            Assert.Equal("https://x/u.zip", r.Url);
        }

        [Fact]
        public void Unlocker_without_zip_throws_with_tag()
        {
            const string json = @"{ ""tag_name"": ""v3.0.0"", ""assets"": [] }";
            var ex = Assert.Throws<PrepareException>(() => ReleaseSelector.SelectUnlocker(json));
            Assert.Equal(DrvMsg.UnlockerReleaseNoZipFallback, ex.Code);
            Assert.Equal("v3.0.0", ex.Args[0]);
        }
    }

    public class ArchiveDetectorTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "cmp40hx-test-" + Guid.NewGuid().ToString("N"));

        public ArchiveDetectorTests() { Directory.CreateDirectory(_dir); }
        public void Dispose() { Directory.Delete(_dir, true); }

        private ArchiveKind Detect(params byte[] bytes)
        {
            string path = Path.Combine(_dir, Guid.NewGuid().ToString("N") + ".bin");
            File.WriteAllBytes(path, bytes);
            return ArchiveDetector.Detect(path);
        }

        [Fact]
        public void Recognizes_signatures_not_extensions()
        {
            Assert.Equal(ArchiveKind.Zip, Detect(0x50, 0x4B, 3, 4));
            Assert.Equal(ArchiveKind.SevenZip, Detect(0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C));
            Assert.Equal(ArchiveKind.Rar, Detect(0x52, 0x61, 0x72, 0x21, 0x1A, 7));
            Assert.Equal(ArchiveKind.Exe, Detect(0x4D, 0x5A, 0x90, 0));
            Assert.Equal(ArchiveKind.Unknown, Detect(1, 2, 3, 4));
        }

        [Fact]
        public void Short_or_empty_file_is_unknown()
        {
            Assert.Equal(ArchiveKind.Unknown, Detect());
            Assert.Equal(ArchiveKind.Unknown, Detect(0x50));
        }
    }

    public class PatchMergerTests : IDisposable
    {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "cmp40hx-test-" + Guid.NewGuid().ToString("N"));
        private readonly string _patch;
        private readonly string _driver;
        private readonly Recorder _reporter = new Recorder();

        public PatchMergerTests()
        {
            _patch = Path.Combine(_root, "patch");
            _driver = Path.Combine(_root, "driver");
            Directory.CreateDirectory(_patch);
            Directory.CreateDirectory(_driver);
        }

        public void Dispose() { Directory.Delete(_root, true); }

        private static void Write(string root, string relative, string text)
        {
            string path = Path.Combine(root, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);
        }

        private string Read(string relative) { return File.ReadAllText(Path.Combine(_driver, relative)); }

        private PatchMerger Merger(IArchiveExtractor extractor = null)
        {
            return new PatchMerger(extractor ?? new FakeExtractor(), _reporter);
        }

        [Fact]
        public void Matches_by_relative_path_below_a_wrapper_folder()
        {
            Write(_driver, @"Display.Driver\nv.sys", "old");
            Write(_driver, @"Display.Driver\keep.dll", "keep");
            Write(_patch, @"wrapper\Display.Driver\nv.sys", "new");
            Write(_patch, @"wrapper\Display.Driver\extra.bin", "extra");

            MergeResult r = Merger().Merge(_patch, _driver, CancellationToken.None);

            Assert.Equal(1, r.Overwritten);
            Assert.Equal(1, r.Added);
            Assert.Equal("new", Read(@"Display.Driver\nv.sys"));
            Assert.Equal("extra", Read(@"Display.Driver\extra.bin"));
            Assert.Equal("keep", Read(@"Display.Driver\keep.dll"));
        }

        [Fact]
        public void Manual_apply_overwrites_matching_files_in_extracted_package()
        {
            Write(_driver, "setup.exe", "placeholder");
            Write(_driver, @"Display.Driver\nv.inf", "old");
            Write(_driver, @"Display.Driver\keep.dll", "keep");
            Write(_patch, @"wrapper\Display.Driver\nv.inf", "new");

            MergeResult result = Merger().MergeExtracted(_patch, _driver, CancellationToken.None);

            Assert.Equal(1, result.Overwritten);
            Assert.Equal("new", Read(@"Display.Driver\nv.inf"));
            Assert.Equal("keep", Read(@"Display.Driver\keep.dll"));
            Assert.Equal("new", File.ReadAllText(Path.Combine(_patch, @"wrapper\Display.Driver\nv.inf")));
        }

        [Fact]
        public void Manual_apply_rejects_non_package_before_copying()
        {
            Write(_driver, "nv.inf", "old");
            Write(_patch, "nv.inf", "new");

            Assert.Throws<IOException>(() => Merger().MergeExtracted(_patch, _driver, CancellationToken.None));
            Assert.Equal("old", Read("nv.inf"));
        }

        [Fact]
        public void Falls_back_to_file_name_matching_and_prefers_longest_common_suffix()
        {
            Write(_driver, @"A\x\nv.sys", "a");
            Write(_driver, @"B\y\nv.sys", "b");
            Write(_patch, @"loose\y\nv.sys", "patched");
            Write(_patch, @"unrelated.txt", "ignored");

            MergeResult r = Merger().Merge(_patch, _driver, CancellationToken.None);

            Assert.Equal(1, r.Overwritten);
            Assert.Equal("a", Read(@"A\x\nv.sys"));
            Assert.Equal("patched", Read(@"B\y\nv.sys"));
            Assert.Contains(_reporter.Messages, m => m.Msg == DrvMsg.FileNameMatchingFallback);
            Assert.Contains(_reporter.Messages, m => m.Msg == DrvMsg.FileSkippedNotInDriver);
        }

        [Fact]
        public void Name_matching_overwrites_all_candidates_on_a_tie()
        {
            Write(_driver, @"A\nv.sys", "a");
            Write(_driver, @"B\nv.sys", "b");
            Write(_patch, @"nv.sys", "patched");

            MergeResult r = Merger().Merge(_patch, _driver, CancellationToken.None);

            Assert.Equal(2, r.Overwritten);
            Assert.Equal("patched", Read(@"A\nv.sys"));
            Assert.Equal("patched", Read(@"B\nv.sys"));
        }

        [Fact]
        public void Empty_patch_throws()
        {
            var ex = Assert.Throws<PrepareException>(() => Merger().Merge(_patch, _driver, CancellationToken.None));
            Assert.Equal(DrvMsg.ErrorEmptyPatchFolder, ex.Code);
        }

        [Fact]
        public void No_overlap_at_all_throws()
        {
            Write(_driver, "nv.sys", "old");
            Write(_patch, "other.sys", "new");

            var ex = Assert.Throws<PrepareException>(() => Merger().Merge(_patch, _driver, CancellationToken.None));
            Assert.Equal(DrvMsg.ErrorPatchNoFileNameMatch, ex.Code);
            Assert.Equal("old", Read("nv.sys"));
        }

        [Fact]
        public void Patch_made_only_of_archives_is_unpacked_first()
        {
            Write(_driver, "nv.sys", "old");
            Write(_patch, "inner.zip", "pretend archive");

            MergeResult r = Merger(new FakeExtractor { Content = { { "nv.sys", "from-zip" } } })
                .Merge(_patch, _driver, CancellationToken.None);

            Assert.Equal(1, r.Overwritten);
            Assert.Equal("from-zip", Read("nv.sys"));
            Assert.False(File.Exists(Path.Combine(_patch, "inner.zip")));
        }

        [Fact]
        public void Lists_only_the_first_forty_files()
        {
            for (int i = 0; i < 45; i++) Write(_patch, "f" + i.ToString("00") + ".bin", "x");
            Write(_driver, "f00.bin", "old");

            Merger().Merge(_patch, _driver, CancellationToken.None);

            Assert.Equal(40, _reporter.Messages.FindAll(m => m.Msg == DrvMsg.PatchFileListEntry).Count);
            Assert.Contains(_reporter.Messages, m => m.Msg == DrvMsg.PatchFileListMore && m.Args[0] == "5");
        }

        private sealed class Recorder : IPrepareReporter
        {
            public readonly List<Entry> Messages = new List<Entry>();
            public void Log(DrvMsg msg, params string[] args) { Messages.Add(new Entry { Msg = msg, Args = args }); }
            public void Progress(int percent, DrvMsg status, params string[] args) { }
        }

        private sealed class Entry
        {
            public DrvMsg Msg;
            public string[] Args;
        }

        /// <summary>Writes <see cref="Content"/> into the destination instead of unpacking a real archive.</summary>
        private sealed class FakeExtractor : IArchiveExtractor
        {
            public readonly Dictionary<string, string> Content = new Dictionary<string, string>();

            public void Extract(string archivePath, string destDir, IPrepareReporter reporter, CancellationToken ct)
            {
                foreach (KeyValuePair<string, string> item in Content)
                {
                    string path = Path.Combine(destDir, item.Key);
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllText(path, item.Value);
                }
            }
        }
    }
}
