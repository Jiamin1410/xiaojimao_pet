using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace XiaoJiMaoDesktopPet
{
    internal static class AutoStart
    {
        internal const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        internal const string ValueName = "XiaoJiMaoDesktopPet";

        internal static string CurrentExecutable()
        {
            try
            {
                string path = Process.GetCurrentProcess().MainModule.FileName;
                if (!string.IsNullOrEmpty(path)) return Path.GetFullPath(path);
            }
            catch { }
            string location = Assembly.GetExecutingAssembly().Location;
            return string.IsNullOrEmpty(location) ? "" : Path.GetFullPath(location);
        }

        internal static string FormatCommand(string exePath)
        {
            return "\"" + Path.GetFullPath(exePath) + "\"";
        }

        internal static bool MatchesPath(string command, string exePath)
        {
            if (string.IsNullOrEmpty(command) || string.IsNullOrEmpty(exePath)) return false;
            string cleaned = command.Trim();
            if (cleaned.Length >= 2 && cleaned[0] == '"' && cleaned[cleaned.Length - 1] == '"')
                cleaned = cleaned.Substring(1, cleaned.Length - 2);
            try
            {
                return string.Equals(Path.GetFullPath(cleaned), Path.GetFullPath(exePath), StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return string.Equals(cleaned, exePath, StringComparison.OrdinalIgnoreCase);
            }
        }

        internal static bool IsEnabled(string exePath = null, string registryKey = RunKey)
        {
            string target = string.IsNullOrEmpty(exePath) ? CurrentExecutable() : exePath;
            if (string.IsNullOrEmpty(target)) return false;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(registryKey, false))
                {
                    if (key == null) return false;
                    object value = key.GetValue(ValueName);
                    return value is string && MatchesPath((string)value, target);
                }
            }
            catch
            {
                return false;
            }
        }

        internal static bool SetEnabled(bool enabled, string exePath = null, string registryKey = RunKey)
        {
            string target = string.IsNullOrEmpty(exePath) ? CurrentExecutable() : exePath;
            if (enabled && string.IsNullOrEmpty(target)) return false;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(registryKey))
                {
                    if (key == null) return false;
                    if (enabled) key.SetValue(ValueName, FormatCommand(target), RegistryValueKind.String);
                    else key.DeleteValue(ValueName, false);
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
