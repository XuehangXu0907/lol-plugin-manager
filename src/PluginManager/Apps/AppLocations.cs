namespace PluginManager.Apps
{
    /// <summary>Where apps and their shortcuts go: %LOCALAPPDATA%\Programs, the Start menu and the Startup folder in
    /// real runs; one test folder with --apps-dir.</summary>
    public class AppLocations
    {
        public string AppsDir { get; set; }
        public string StartMenuDir { get; set; }
        public string StartupDir { get; set; }
    }
}
