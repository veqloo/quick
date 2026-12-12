using System;
using Microsoft.Win32;

namespace VeqloQuick
{
    // Remembers the last choices per action in HKCU. Local only, no account,
    // no sync, nothing leaves the machine. Every access is best-effort:
    // a broken registry value must never break the tool.
    public static class UserSettings
    {
        private const string KeyPath = @"Software\Veqlo\Quick";

        public static string GetString(string name, string fallback)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath))
                {
                    if (key != null)
                    {
                        object value = key.GetValue(name);
                        if (value is string && !string.IsNullOrEmpty((string)value))
                            return (string)value;
                    }
                }
            }
            catch { }
            return fallback;
        }

        public static int GetInt(string name, int fallback, int min, int max)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath))
                {
                    if (key != null)
                    {
                        object value = key.GetValue(name);
                        if (value is int)
                        {
                            int v = (int)value;
                            if (v >= min && v <= max) return v;
                        }
                    }
                }
            }
            catch { }
            return fallback;
        }

        public static bool GetBool(string name, bool fallback)
        {
            return GetInt(name, fallback ? 1 : 0, 0, 1) == 1;
        }

        public static void SetString(string name, string value)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(KeyPath))
                {
                    if (key != null) key.SetValue(name, value ?? "");
                }
            }
            catch { }
        }

        public static void SetInt(string name, int value)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(KeyPath))
                {
                    if (key != null) key.SetValue(name, value, RegistryValueKind.DWord);
                }
            }
            catch { }
        }

        public static void SetBool(string name, bool value)
        {
            SetInt(name, value ? 1 : 0);
        }
    }
}
