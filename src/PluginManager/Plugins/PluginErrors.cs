using System;

namespace PluginManager.Plugins
{
    /// <summary>The plugin is a link (junction or symlink) the manager must not modify.</summary>
    public class LinkedPluginException : Exception
    {
        public string Path { get; }
        public LinkedPluginException(string path) : base("Plugin is a linked folder: " + path) { Path = path; }
    }

    /// <summary>A file is in use, most likely because the game client is running.</summary>
    public class PluginBusyException : Exception
    {
        public string Path { get; }
        public PluginBusyException(string path, Exception inner) : base("Plugin files are in use: " + path, inner) { Path = path; }
    }

    /// <summary>The plugins folder cannot be written to.</summary>
    public class PluginAccessDeniedException : Exception
    {
        public string Path { get; }
        public PluginAccessDeniedException(string path, Exception inner) : base("Access denied: " + path, inner) { Path = path; }
    }

    /// <summary>The downloaded zip does not hold a usable plugin.</summary>
    public class BadPluginZipException : Exception
    {
        public string Reason { get; }
        public BadPluginZipException(string reason) : base(reason) { Reason = reason; }
    }
}
