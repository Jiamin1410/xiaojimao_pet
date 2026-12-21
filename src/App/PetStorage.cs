using System;
using System.Diagnostics;
using System.IO;

namespace XiaoJiMaoDesktopPet
{
    internal static class PetStorage
    {
        private const string StateFileName = "pet-state.txt";
        private const string AppFolderName = "XiaoJiMao";

        internal static string ResolveStatePath()
        {
            return ResolveStatePath(
                AppDomain.CurrentDomain.BaseDirectory,
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
        }

        // Preserve portable mode when a save already sits beside the executable.
        // Fresh installs store progress under %AppData%\XiaoJiMao so updates never lose data.
        internal static string ResolveStatePath(string appDir, string appDataDir)
        {
            string local = Path.Combine(appDir, StateFileName);
            if (File.Exists(local) || string.IsNullOrEmpty(appDataDir)) return local;
            return Path.Combine(Path.Combine(appDataDir, AppFolderName), StateFileName);
        }

        internal static string CrashLogPath(string stateFile)
        {
            string dir = Path.GetDirectoryName(stateFile);
            if (string.IsNullOrEmpty(dir)) dir = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(dir, "crash.log");
        }

        internal static bool OpenFolder(string stateFile)
        {
            try
            {
                string folder = Path.GetDirectoryName(stateFile);
                if (string.IsNullOrEmpty(folder)) folder = AppDomain.CurrentDomain.BaseDirectory;
                Directory.CreateDirectory(folder);
                if (File.Exists(stateFile))
                {
                    Process.Start("explorer.exe", "/select,\"" + stateFile + "\"");
                }
                else
                {
                    Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
                }
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
