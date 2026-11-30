using System;
using System.IO;
using Xunit;

namespace LongTimer.Core.Tests
{
    public class UpdateCheckerTests
    {
        [Fact]
        public void TryParseGitHubRepository_ValidatesHostSlugsAndPlaceholders()
        {
            string owner, repo;

            Assert.True(UpdateChecker.TryParseGitHubRepository("https://github.com/devang/long-timer", out owner, out repo));
            Assert.Equal("devang", owner);
            Assert.Equal("long-timer", repo);

            Assert.True(UpdateChecker.TryParseGitHubRepository("https://github.com/devang/long-timer.git/", out owner, out repo));
            Assert.Equal("devang", owner);
            Assert.Equal("long-timer", repo);

            Assert.False(UpdateChecker.TryParseGitHubRepository("https://github.com/<your-github-username>/long-timer", out owner, out repo));
            Assert.False(UpdateChecker.TryParseGitHubRepository("http://github.com/devang/long-timer", out owner, out repo));
            Assert.False(UpdateChecker.TryParseGitHubRepository("https://example.com/devang/long-timer", out owner, out repo));
            Assert.False(UpdateChecker.TryParseGitHubRepository("", out owner, out repo));
        }

        [Fact]
        public void IsNewerVersion_ComparesSemanticVersionsCorrectly()
        {
            Assert.True(UpdateChecker.IsNewerVersion("1.0.0", "v1.0.1"));
            Assert.True(UpdateChecker.IsNewerVersion("1.0.0", "v2.0.0-beta.1"));
            Assert.False(UpdateChecker.IsNewerVersion("1.0.0", "v1.0.0"));
            Assert.False(UpdateChecker.IsNewerVersion("1.2.0", "v1.1.9"));
            Assert.False(UpdateChecker.IsNewerVersion("1.0.0", "invalid-tag"));
        }

        [Fact]
        public void ParseReleaseJson_DetectsUpdatesAndEnforcesTrustedGitHubUrls()
        {
            string availableJson = @"{
  ""tag_name"": ""v1.2.0"",
  ""html_url"": ""https://github.com/devang/long-timer/releases/tag/v1.2.0"",
  ""draft"": false,
  ""prerelease"": false
}";
            var available = UpdateChecker.ParseReleaseJson(availableJson, "1.0.0", "devang", "long-timer");
            Assert.Equal(UpdateCheckStatus.UpdateAvailable, available.Status);
            Assert.Equal("1.2.0", available.LatestVersion);
            Assert.Equal("v1.2.0", available.ReleaseTag);
            Assert.Equal("https://github.com/devang/long-timer/releases/tag/v1.2.0", available.ReleaseUrl);

            string currentJson = @"{
  ""tag_name"": ""v1.0.0"",
  ""html_url"": ""https://github.com/devang/long-timer/releases/tag/v1.0.0"",
  ""draft"": false,
  ""prerelease"": false
}";
            var upToDate = UpdateChecker.ParseReleaseJson(currentJson, "1.0.0", "devang", "long-timer");
            Assert.Equal(UpdateCheckStatus.UpToDate, upToDate.Status);

            string untrustedUrlJson = @"{
  ""tag_name"": ""v1.5.0"",
  ""html_url"": ""https://evil.example.com/download.exe"",
  ""draft"": false,
  ""prerelease"": false
}";
            var sanitized = UpdateChecker.ParseReleaseJson(untrustedUrlJson, "1.0.0", "devang", "long-timer");
            Assert.Equal(UpdateCheckStatus.UpdateAvailable, sanitized.Status);
            Assert.Equal("https://github.com/devang/long-timer/releases/latest", sanitized.ReleaseUrl);
        }

        [Fact]
        public void AppState_DefaultsUpdateChecksToOffline()
        {
            var initial = new AppState();
            Assert.False(initial.CheckForUpdatesOnStartup);

            string path = Path.Combine(Path.GetTempPath(), "LongTimer-UpdatePref-" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                initial.CheckForUpdatesOnStartup = true;
                Store.Save(path, initial);
                var loaded = Store.Load(path);
                Assert.True(loaded.CheckForUpdatesOnStartup);
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
                if (File.Exists(path + ".bak"))
                    File.Delete(path + ".bak");
            }
        }
    }
}
