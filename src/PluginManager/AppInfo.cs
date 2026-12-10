namespace PluginManager
{
    public static class AppInfo
    {
        public const string Version = "1.1.0";
        public const string Repo = "XuehangXu0907/lol-plugin-manager";
        public const string CatalogUrl = "https://raw.githubusercontent.com/XuehangXu0907/lol-plugin-manager/main/catalog.json";
        /// <summary>The installed file's name; kept from 1.0.0 so installs upgrade in place.</summary>
        public const string ExeName = "PluginManager.exe";
        /// <summary>What a person sees: window title, shortcuts, file properties.</summary>
        public const string ProductName = "Leagueforge";
        /// <summary>The release asset friends download (1.0.0 installs look for PluginManager.exe instead).</summary>
        public const string DownloadName = "Leagueforge.exe";
        /// <summary>Folder under %LOCALAPPDATA%\Programs; kept from 1.0.0 (the product was "LoL Plugin Manager").</summary>
        public const string InstallFolderName = "LoL Plugin Manager";
        /// <summary>Settings and logs under %LOCALAPPDATA%; kept from 1.0.0.</summary>
        public const string DataFolderName = "LoL Plugin Manager";
        public const string UserAgent = "leagueforge/1.1.0";
        public const int CatalogSchema = 1;
    }
}
