using System;
using System.Threading.Tasks;

namespace PluginManager.Platform
{
    public interface IHttp
    {
        Task<string> GetStringAsync(string url);
        Task DownloadAsync(string url, string destinationPath);
    }

    public class HttpFailureException : Exception
    {
        // HTTP status code; 0 means no response was received.
        public int StatusCode { get; }

        public HttpFailureException(int statusCode, string message, Exception inner = null)
            : base(message, inner)
        {
            StatusCode = statusCode;
        }
    }
}