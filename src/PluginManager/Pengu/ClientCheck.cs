namespace PluginManager.Pengu
{
    /// <summary>Whether the running League client loaded Pengu Loader; Unknown when its modules cannot be read.</summary>
    public enum ClientLoadState { NotRunning, Loaded, NotLoaded, Unknown }
}
