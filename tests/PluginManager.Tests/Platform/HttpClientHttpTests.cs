using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using PluginManager.Platform;
using Xunit;

namespace PluginManager.Tests.Platform
{
    // Uses a loopback-only TCP server; no internet access.
    public class HttpClientHttpTests
    {
        // Answers one request with headers and the first part of the body, then stays silent until released.
        private static async Task ServeStalledAsync(TcpListener listener, CancellationToken release)
        {
            using (TcpClient client = await listener.AcceptTcpClientAsync())
            using (NetworkStream stream = client.GetStream())
            {
                var request = new byte[8192];
                await stream.ReadAsync(request, 0, request.Length);
                byte[] head = Encoding.ASCII.GetBytes(
                    "HTTP/1.1 200 OK\r\nContent-Type: application/octet-stream\r\nContent-Length: 1000000\r\n\r\n");
                await stream.WriteAsync(head, 0, head.Length);
                await stream.WriteAsync(new byte[4096], 0, 4096);
                await stream.FlushAsync();
                try { await Task.Delay(TimeSpan.FromSeconds(20), release); }
                catch (OperationCanceledException) { }
            }
        }

        // Sends the body in small parts with pauses: slower in total than the timeout, but never silent that long.
        private static async Task ServeSlowlyAsync(TcpListener listener, int parts, int partSize, TimeSpan pause)
        {
            using (TcpClient client = await listener.AcceptTcpClientAsync())
            using (NetworkStream stream = client.GetStream())
            {
                var request = new byte[8192];
                await stream.ReadAsync(request, 0, request.Length);
                byte[] head = Encoding.ASCII.GetBytes(
                    "HTTP/1.1 200 OK\r\nContent-Type: application/octet-stream\r\nContent-Length: " + parts * partSize + "\r\n\r\n");
                await stream.WriteAsync(head, 0, head.Length);
                for (int i = 0; i < parts; i++)
                {
                    await stream.WriteAsync(new byte[partSize], 0, partSize);
                    await stream.FlushAsync();
                    await Task.Delay(pause);
                }
            }
        }

        // An app exe is about 80 MB: on a slow line the download takes long, which is fine while data keeps coming.
        [Fact]
        public async Task SlowDownloadThatKeepsGoingFinishes()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            Task server = ServeSlowlyAsync(listener, 8, 1000, TimeSpan.FromMilliseconds(400));
            try
            {
                using (var t = new TempDir())
                {
                    int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                    string destination = Path.Combine(t.Path, "LobbyBuddy.exe");
                    var http = new HttpClientHttp(TimeSpan.FromSeconds(1.5));

                    await http.DownloadAsync("http://127.0.0.1:" + port + "/LobbyBuddy.exe", destination);

                    Assert.Equal(8000, new FileInfo(destination).Length);
                    Assert.False(File.Exists(destination + ".part"));
                }
            }
            finally
            {
                listener.Stop();
                try { await server; } catch (Exception) { }
            }
        }

        [Fact]
        public async Task StalledDownloadTimesOutAndLeavesNoPartFile()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var release = new CancellationTokenSource();
            Task server = ServeStalledAsync(listener, release.Token);
            try
            {
                using (var t = new TempDir())
                {
                    int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                    string destination = Path.Combine(t.Path, "setup.exe");
                    var http = new HttpClientHttp(TimeSpan.FromSeconds(2));

                    Stopwatch watch = Stopwatch.StartNew();
                    HttpFailureException ex = await Assert.ThrowsAsync<HttpFailureException>(
                        () => http.DownloadAsync("http://127.0.0.1:" + port + "/setup.exe", destination));
                    watch.Stop();

                    Assert.Equal(0, ex.StatusCode);
                    Assert.Contains("timed out", ex.Message);
                    Assert.True(watch.Elapsed < TimeSpan.FromSeconds(12), "took " + watch.Elapsed);
                    Assert.False(File.Exists(destination + ".part"));
                    Assert.False(File.Exists(destination));
                }
            }
            finally
            {
                release.Cancel();
                listener.Stop();
                try { await server; } catch (Exception) { }
            }
        }
    }
}
