using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace LongTimer
{
    /// <summary>Outcome of checking GitHub Releases for a newer Long Timer release.</summary>
    public enum UpdateCheckStatus
    {
        UpToDate,
        UpdateAvailable,
        NotConfigured,
        Failed
    }

    /// <summary>Result payload returned by <see cref="UpdateChecker"/>.</summary>
    public sealed class UpdateCheckResult
    {
        public UpdateCheckStatus Status
        {
            get; init;
        }
        public string CurrentVersion
        {
            get; init;
        }
        public string LatestVersion
        {
            get; init;
        }
        public string ReleaseTag
        {
            get; init;
        }
        public string ReleaseUrl
        {
            get; init;
        }
        public string Message
        {
            get; init;
        }
    }

    /// <summary>
    /// Opt-in, read-only GitHub Releases update checker with strict repository and release-URL validation.
    /// Never automatically downloads or executes installers.
    /// </summary>
    public static class UpdateChecker
    {
        static readonly HttpClient Client = CreateClient();

        static HttpClient CreateClient()
        {
            var http = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(8)
            };
            http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            return http;
        }

        /// <summary>Returns the normalized semantic version string embedded in <paramref name="assembly"/>.</summary>
        public static string GetCurrentVersion(Assembly assembly)
        {
            if (assembly == null)
                return "1.0.0";
            var info = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            if (info != null && !String.IsNullOrWhiteSpace(info.InformationalVersion))
            {
                string raw = info.InformationalVersion.Trim();
                int plus = raw.IndexOf('+');
                return plus > 0 ? raw.Substring(0, plus) : raw;
            }
            Version version = assembly.GetName().Version;
            return version == null ? "1.0.0" : version.ToString(3);
        }

        /// <summary>Returns the configured <c>RepositoryUrl</c> assembly metadata value, if present.</summary>
        public static string GetRepositoryUrl(Assembly assembly)
        {
            if (assembly == null)
                return "";
            foreach (var item in assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
                if (String.Equals(item.Key, "RepositoryUrl", StringComparison.OrdinalIgnoreCase) && item.Value != null)
                    return item.Value.Trim();
            return "";
        }

        /// <summary>Parses a clean <c>https://github.com/{owner}/{repo}</c> repository URL.</summary>
        public static bool TryParseGitHubRepository(string repositoryUrl, out string owner, out string repo)
        {
            owner = "";
            repo = "";
            if (String.IsNullOrWhiteSpace(repositoryUrl))
                return false;

            string trimmed = repositoryUrl.Trim();
            if (trimmed.IndexOf('<') >= 0 || trimmed.IndexOf('>') >= 0)
                return false;

            Uri uri;
            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out uri))
                return false;
            if (!String.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
                !String.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase))
                return false;

            string[] segments = uri.AbsolutePath.Trim('/').Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length != 2)
                return false;

            string rawOwner = segments[0];
            string rawRepo = segments[1].EndsWith(".git", StringComparison.OrdinalIgnoreCase)
                ? segments[1].Substring(0, segments[1].Length - 4)
                : segments[1];

            if (!IsValidSlug(rawOwner) || !IsValidSlug(rawRepo))
                return false;

            owner = rawOwner;
            repo = rawRepo;
            return true;
        }

        static bool IsValidSlug(string value)
        {
            if (String.IsNullOrWhiteSpace(value))
                return false;
            foreach (char ch in value)
            {
                bool allowed = (ch >= 'A' && ch <= 'Z') ||
                               (ch >= 'a' && ch <= 'z') ||
                               (ch >= '0' && ch <= '9') ||
                               ch == '.' || ch == '_' || ch == '-';
                if (!allowed)
                    return false;
            }
            return true;
        }

        /// <summary>Parses a release tag or version string (e.g., <c>v1.2.3-beta.1</c>) into a normalized 3-part <see cref="Version"/>.</summary>
        public static bool TryParseVersion(string text, out Version version)
        {
            version = null;
            if (String.IsNullOrWhiteSpace(text))
                return false;

            string clean = text.Trim();
            if (clean[0] == 'v' || clean[0] == 'V')
                clean = clean.Substring(1);

            int suffix = clean.IndexOfAny(new[] { '-', '+' });
            if (suffix >= 0)
                clean = clean.Substring(0, suffix);

            Version parsed;
            if (!Version.TryParse(clean, out parsed))
                return false;

            version = new Version(
                Math.Max(0, parsed.Major),
                Math.Max(0, parsed.Minor),
                Math.Max(0, parsed.Build));
            return true;
        }

        /// <summary>Returns <see langword="true"/> when <paramref name="latestTag"/> represents a newer release than <paramref name="currentVersion"/>.</summary>
        public static bool IsNewerVersion(string currentVersion, string latestTag)
        {
            Version current, latest;
            if (!TryParseVersion(currentVersion, out current) || !TryParseVersion(latestTag, out latest))
                return false;
            return latest > current;
        }

        /// <summary>Verifies that <paramref name="url"/> stays on the expected GitHub repository's HTTPS releases path.</summary>
        public static bool IsTrustedReleaseUrl(string url, string expectedOwner, string expectedRepo)
        {
            if (String.IsNullOrWhiteSpace(url) || String.IsNullOrWhiteSpace(expectedOwner) || String.IsNullOrWhiteSpace(expectedRepo))
                return false;

            Uri uri;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out uri))
                return false;
            if (!String.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
                !String.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase))
                return false;

            string expectedPrefix = "/" + expectedOwner + "/" + expectedRepo + "/releases";
            return uri.AbsolutePath.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Parses a GitHub Releases API JSON payload into a validated <see cref="UpdateCheckResult"/>.</summary>
        public static UpdateCheckResult ParseReleaseJson(string json, string currentVersion, string owner, string repo)
        {
            string fallbackUrl = "https://github.com/" + owner + "/" + repo + "/releases/latest";
            if (String.IsNullOrWhiteSpace(json))
            {
                return new UpdateCheckResult
                {
                    Status = UpdateCheckStatus.Failed,
                    CurrentVersion = currentVersion,
                    ReleaseUrl = fallbackUrl,
                    Message = "Could not check for updates (empty response)."
                };
            }

            try
            {
                using (JsonDocument doc = JsonDocument.Parse(json))
                {
                    JsonElement root = doc.RootElement;
                    if (root.ValueKind != JsonValueKind.Object)
                    {
                        return new UpdateCheckResult
                        {
                            Status = UpdateCheckStatus.Failed,
                            CurrentVersion = currentVersion,
                            ReleaseUrl = fallbackUrl,
                            Message = "Could not check for updates (unexpected response)."
                        };
                    }

                    bool isDraft = root.TryGetProperty("draft", out JsonElement draftProp) && draftProp.ValueKind == JsonValueKind.True;
                    bool isPrerelease = root.TryGetProperty("prerelease", out JsonElement preProp) && preProp.ValueKind == JsonValueKind.True;
                    if (isDraft || isPrerelease)
                    {
                        return new UpdateCheckResult
                        {
                            Status = UpdateCheckStatus.UpToDate,
                            CurrentVersion = currentVersion,
                            LatestVersion = currentVersion,
                            ReleaseUrl = fallbackUrl,
                            Message = "You are up to date (v" + currentVersion + ")."
                        };
                    }

                    string tag = root.TryGetProperty("tag_name", out JsonElement tagProp) && tagProp.ValueKind == JsonValueKind.String
                        ? tagProp.GetString().Trim()
                        : "";
                    string htmlUrl = root.TryGetProperty("html_url", out JsonElement urlProp) && urlProp.ValueKind == JsonValueKind.String
                        ? urlProp.GetString()
                        : "";

                    string trustedUrl = IsTrustedReleaseUrl(htmlUrl, owner, repo) ? htmlUrl.Trim() : fallbackUrl;
                    Version parsedLatest;
                    string normalizedLatest = TryParseVersion(tag, out parsedLatest) ? parsedLatest.ToString(3) : "";

                    if (IsNewerVersion(currentVersion, tag))
                    {
                        return new UpdateCheckResult
                        {
                            Status = UpdateCheckStatus.UpdateAvailable,
                            CurrentVersion = currentVersion,
                            LatestVersion = normalizedLatest,
                            ReleaseTag = tag,
                            ReleaseUrl = trustedUrl,
                            Message = "Update available: " + tag
                        };
                    }

                    return new UpdateCheckResult
                    {
                        Status = UpdateCheckStatus.UpToDate,
                        CurrentVersion = currentVersion,
                        LatestVersion = String.IsNullOrEmpty(normalizedLatest) ? currentVersion : normalizedLatest,
                        ReleaseTag = tag,
                        ReleaseUrl = trustedUrl,
                        Message = "You are up to date (v" + currentVersion + ")."
                    };
                }
            }
            catch (JsonException)
            {
                return new UpdateCheckResult
                {
                    Status = UpdateCheckStatus.Failed,
                    CurrentVersion = currentVersion,
                    ReleaseUrl = fallbackUrl,
                    Message = "Could not check for updates (invalid response format)."
                };
            }
        }

        /// <summary>Queries the GitHub Releases API for the configured repository using a strict read-only HTTPS request.</summary>
        public static async Task<UpdateCheckResult> CheckLatestAsync(string currentVersion, string repositoryUrl, CancellationToken cancellationToken = default)
        {
            string normalizedCurrent = String.IsNullOrWhiteSpace(currentVersion) ? "1.0.0" : currentVersion.Trim();
            string owner, repo;
            if (!TryParseGitHubRepository(repositoryUrl, out owner, out repo))
            {
                return new UpdateCheckResult
                {
                    Status = UpdateCheckStatus.NotConfigured,
                    CurrentVersion = normalizedCurrent,
                    Message = "Update feed is not configured in this local build."
                };
            }

            string apiUrl = "https://api.github.com/repos/" + owner + "/" + repo + "/releases/latest";
            try
            {
                using (var request = new HttpRequestMessage(HttpMethod.Get, apiUrl))
                {
                    request.Headers.UserAgent.Clear();
                    request.Headers.UserAgent.Add(new ProductInfoHeaderValue("LongTimer", normalizedCurrent));
                    using (HttpResponseMessage response = await Client.SendAsync(request, cancellationToken).ConfigureAwait(false))
                    {
                        if (response.StatusCode == HttpStatusCode.NotFound)
                        {
                            return new UpdateCheckResult
                            {
                                Status = UpdateCheckStatus.UpToDate,
                                CurrentVersion = normalizedCurrent,
                                LatestVersion = normalizedCurrent,
                                ReleaseUrl = "https://github.com/" + owner + "/" + repo + "/releases",
                                Message = "No published releases found yet (v" + normalizedCurrent + ")."
                            };
                        }

                        if (!response.IsSuccessStatusCode)
                        {
                            return new UpdateCheckResult
                            {
                                Status = UpdateCheckStatus.Failed,
                                CurrentVersion = normalizedCurrent,
                                Message = "Could not check for updates (HTTP " + (int)response.StatusCode + ")."
                            };
                        }

                        string json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                        return ParseReleaseJson(json, normalizedCurrent, owner, repo);
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception)
            {
                return new UpdateCheckResult
                {
                    Status = UpdateCheckStatus.Failed,
                    CurrentVersion = normalizedCurrent,
                    Message = "Could not check for updates (offline or unreachable)."
                };
            }
        }
    }
}
