using System.Threading.Tasks;

namespace PluginManager.Releases
{
    public interface IReleaseSource
    {
        // Null when no asset matches or the tag is not a version; network problems throw HttpFailureException.
        Task<ReleaseInfo> GetLatestAsync(string repo, string assetPattern);
    }
}
