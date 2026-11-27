using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Cmp40Hx.Core
{
    /// <summary>
    /// Port of New-DrvRequest, Save-DrvResponse, Save-DrvUrl and Save-GoogleDriveFile.
    /// Downloads go to "path.part" and are renamed when complete.
    /// </summary>
    public sealed class HttpDownloader : IDownloader
    {
        private const int ProgressIntervalMs = 250;
        private const int BufferSize = 262144;

        static HttpDownloader()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        }

        public string GetString(string url, CancellationToken ct)
        {
            HttpWebRequest request = CreateRequest(url, null);
            using (HttpWebResponse response = GetResponse(request, ct))
            using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }

        /// <summary>True when the server answers a HEAD request; false on an HTTP or network error.</summary>
        public bool HeadExists(string url, CancellationToken ct)
        {
            HttpWebRequest request = CreateRequest(url, null);
            request.Method = "HEAD";
            try
            {
                using (GetResponse(request, ct)) { return true; }
            }
            catch (WebException)
            {
                return false;
            }
        }

        public void DownloadFile(string url, string path, string label, IPrepareReporter reporter, CancellationToken ct)
        {
            EnsureDirectoryOf(path);
            HttpWebResponse response = GetResponse(CreateRequest(url, null), ct);
            if (HasSameSize(path, response.ContentLength))
            {
                response.Close();
                reporter.Log(DrvMsg.FileAlreadyInDownloadsSkipping, label);
                return;
            }
            SaveResponse(response, path, label, reporter, ct);
        }

        public string DownloadGoogleDriveFile(string fileId, string destDir, string label, IPrepareReporter reporter, CancellationToken ct)
        {
            var cookies = new CookieContainer();
            string url = "https://drive.usercontent.google.com/download?id=" + fileId + "&export=download&confirm=t";

            for (int attempt = 0; attempt < 3; attempt++)
            {
                HttpWebResponse response = GetResponse(CreateRequest(url, cookies), ct);
                string contentType = response.ContentType ?? string.Empty;

                if (contentType.IndexOf("text/html", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    string name = label + ".bin";
                    string disposition = response.Headers["Content-Disposition"];
                    if (!string.IsNullOrEmpty(disposition))
                    {
                        Match fileName = Regex.Match(disposition, "filename=\"([^\"]+)\"");
                        if (fileName.Success) name = fileName.Groups[1].Value;
                    }
                    name = Regex.Replace(name, "[\\\\/:*?\"<>|]", "_");

                    Directory.CreateDirectory(destDir);
                    string dest = Path.Combine(destDir, name);
                    if (HasSameSize(dest, response.ContentLength))
                    {
                        response.Close();
                        reporter.Log(DrvMsg.FileAlreadyInDownloadsSkipping, name);
                    }
                    else
                    {
                        SaveResponse(response, dest, name, reporter, ct);
                    }
                    return dest;
                }

                // Google's "can't scan for viruses" confirmation page: follow its form
                string html;
                using (response)
                using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                {
                    html = reader.ReadToEnd();
                }

                Match form = Regex.Match(html, "<form[^>]+action=\"([^\"]+)\"", RegexOptions.IgnoreCase);
                if (!form.Success) throw new PrepareException(DrvMsg.ErrorGoogleDriveDirectDownloadFailed);

                string action = WebUtility.HtmlDecode(form.Groups[1].Value);
                var pairs = new List<string>();
                foreach (Match m in Regex.Matches(html, "<input[^>]+type=\"hidden\"[^>]+name=\"([^\"]+)\"[^>]+value=\"([^\"]*)\"", RegexOptions.IgnoreCase))
                {
                    pairs.Add(m.Groups[1].Value + "=" + Uri.EscapeDataString(WebUtility.HtmlDecode(m.Groups[2].Value)));
                }
                url = action + "?" + string.Join("&", pairs);
            }

            throw new PrepareException(DrvMsg.ErrorGoogleDriveConfirmLoop);
        }

        private static HttpWebRequest CreateRequest(string url, CookieContainer cookies)
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "Mozilla/5.0 " + DownloadConstants.UserAgent;
            request.AllowAutoRedirect = true;
            request.Timeout = 30000;
            request.ReadWriteTimeout = 60000;
            if (cookies != null) request.CookieContainer = cookies;
            return request;
        }

        private static HttpWebResponse GetResponse(HttpWebRequest request, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            using (ct.Register(request.Abort))
            {
                try
                {
                    return (HttpWebResponse)request.GetResponse();
                }
                catch (WebException)
                {
                    if (ct.IsCancellationRequested) throw new OperationCanceledException(ct);
                    throw;
                }
            }
        }

        private static void EnsureDirectoryOf(string path)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        }

        private static bool HasSameSize(string path, long contentLength)
        {
            return contentLength > 0 && File.Exists(path) && new FileInfo(path).Length == contentLength;
        }

        private static void SaveResponse(HttpWebResponse response, string path, string label, IPrepareReporter reporter, CancellationToken ct)
        {
            long total = response.ContentLength;
            string part = path + ".part";

            using (response)
            using (Stream input = response.GetResponseStream())
            using (FileStream output = File.Create(part))
            {
                var buffer = new byte[BufferSize];
                long done = 0;
                long lastReport = 0;
                var watch = System.Diagnostics.Stopwatch.StartNew();
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    ct.ThrowIfCancellationRequested();
                    output.Write(buffer, 0, read);
                    done += read;

                    if (watch.ElapsedMilliseconds - lastReport < ProgressIntervalMs) continue;
                    lastReport = watch.ElapsedMilliseconds;

                    string doneMb = Megabytes(done);
                    if (total > 0)
                    {
                        reporter.Progress((int)(100 * done / total), DrvMsg.DownloadingLabel, label, doneMb, Megabytes(total));
                    }
                    else
                    {
                        reporter.Progress(-1, DrvMsg.DownloadingLabelIndeterminate, label, doneMb);
                    }
                }
            }

            if (File.Exists(path)) File.Delete(path);
            File.Move(part, path);
        }

        private static string Megabytes(long bytes)
        {
            return Math.Round(bytes / 1048576.0, 1).ToString("0.0", CultureInfo.InvariantCulture);
        }
    }
}
