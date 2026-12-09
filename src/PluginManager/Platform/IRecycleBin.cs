using Microsoft.VisualBasic.FileIO;
using System.IO;

namespace PluginManager.Platform
{
    public interface IRecycleBin
    {
        void Send(string path);
    }

    public sealed class WindowsRecycleBin : IRecycleBin
    {
        public void Send(string path)
        {
            if (Directory.Exists(path))
                FileSystem.DeleteDirectory(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
            else
                FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
        }
    }
}
