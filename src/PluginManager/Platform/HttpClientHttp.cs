using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace PluginManager.Platform
{
    // Real HTTP client. Every failure surfaces as HttpFailureException (0 = no response).
    public sealed class HttpClientHttp : IHttp
    {
        private static readonly TimeSpan StringTimeout = TimeSpan.FromSeconds(15);
        private static readonly HttpClient Client;

        // A download fails when no data arrives for this long. There is no limit on the whole download: an app exe is
        // about 80 MB, which takes many minutes on a slow line.
        private readonly TimeSpan _stallTimeout;

        static HttpClientHttp()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            Client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
            Client.DefaultRequestHeaders.UserAgent.ParseAdd(AppInfo.UserAgent);
        }

        public HttpClientHttp() : this(TimeSpan.FromSeconds(60)) { }

        internal HttpClientHttp(TimeSpan stallTimeout)
        {
            _stallTimeout = stallTimeout;
        }

        public async Task<string> GetStringAsync(string url)
        {
            try
            {
                using (var cts = new CancellationTokenSource(StringTimeout))
                using (HttpRequestMessage request = CreateRequest(url))
                using (HttpResponseMessage response = await Client.SendAsync(request, cts.Token).ConfigureAwait(false))
                {
                    EnsureSuccess(response, url);
                    return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (IsNetworkError(ex))
            {
                throw Wrap(ex, url);
            }
        }

        public async Task DownloadAsync(string url, string destinationPath)
        {
            string part = destinationPath + ".part";
            using (var cts = new CancellationTokenSource(_stallTimeout))
            {
                try
                {
                    string dir = Path.GetDirectoryName(destinationPath);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    using (HttpRequestMessage request = CreateRequest(url))
                    using (HttpResponseMessage response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false))
                    {
                        EnsureSuccess(response, url);
                        using (Stream source = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                        using (var target = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None))
                        // On .NET Framework the token is only checked between reads: a stalled read would wait
                        // forever. Closing the response when the timer fires breaks the read that is waiting.
                        using (cts.Token.Register(() => { source.Dispose(); response.Dispose(); }))
                        {
                            cts.CancelAfter(_stallTimeout);
                            var buffer = new byte[81920];
                            int read;
                            while ((read = await source.ReadAsync(buffer, 0, buffer.Length, cts.Token).ConfigureAwait(false)) > 0)
                            {
                                await target.WriteAsync(buffer, 0, read, cts.Token).ConfigureAwait(false);
                                cts.CancelAfter(_stallTimeout); // data came: the timer starts again
                            }
                            // A closed stream may also just end early: never keep a cut-off file.
                            cts.Token.ThrowIfCancellationRequested();
                        }
                    }
                    if (File.Exists(destinationPath)) File.Delete(destinationPath);
                    File.Move(part, destinationPath);
                }
                catch (Exception ex) when (cts.IsCancellationRequested && (IsNetworkError(ex) || ex is ObjectDisposedException))
                {
                    TryDelete(part);
                    throw new HttpFailureException(0, "Download timed out: no data for " + _stallTimeout.TotalSeconds + " s from " + url + ".", ex);
                }
                catch (Exception ex) when (IsNetworkError(ex) || ex is UnauthorizedAccessException)
                {
                    TryDelete(part);
                    throw Wrap(ex, url);
                }
                catch
                {
                    TryDelete(part);
                    throw;
                }
            }
        }

        private static HttpRequestMessage CreateRequest(string url)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            var uri = new Uri(url);
            if (string.Equals(uri.Host, "api.github.com", StringComparison.OrdinalIgnoreCase))
                request.Headers.Accept.ParseAdd("application/vnd.github+json");
            return request;
        }

        private static void EnsureSuccess(HttpResponseMessage response, string url)
        {
            if (!response.IsSuccessStatusCode)
                throw new HttpFailureException((int)response.StatusCode, "HTTP " + (int)response.StatusCode + " for " + url);
        }

        private static bool IsNetworkError(Exception ex)
        {
            return ex is HttpFailureException || ex is HttpRequestException || ex is OperationCanceledException
                || ex is IOException || ex is WebException || ex is SocketException || ex is UriFormatException;
        }

        private static HttpFailureException Wrap(Exception ex, string url)
        {
            var failure = ex as HttpFailureException;
            if (failure != null) return failure;
            return new HttpFailureException(0, "Request failed for " + url + ": " + ex.Message, ex);
        }

        private static void TryDelete(string path)
        {
            try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
