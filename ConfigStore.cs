using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using Microsoft.Win32;

namespace GameResolutionManager
{
    public static class ConfigStore
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValue = "GameResolutionManager";
        private static readonly object LogLock = new object();

        public static string DataDir
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GameResolutionManager");
            }
        }

        public static string ConfigPath { get { return Path.Combine(DataDir, "config.json"); } }
        public static string StatePath { get { return Path.Combine(DataDir, "state.json"); } }
        public static string LogPath { get { return Path.Combine(DataDir, "app.log"); } }

        public static AppConfig Load()
        {
            try
            {
                if (!File.Exists(ConfigPath)) return new AppConfig();
                byte[] bytes = File.ReadAllBytes(ConfigPath);
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppConfig));
                using (MemoryStream stream = new MemoryStream(bytes))
                {
                    AppConfig config = serializer.ReadObject(stream) as AppConfig;
                    if (config == null) return new AppConfig();
                    if (config.Games == null) config.Games = new List<GameProfile>();
                    if (config.RemovedSteamAppIds == null) config.RemovedSteamAppIds = new List<string>();
                    if (config.SelectedGameId == null) config.SelectedGameId = "";
                    return config;
                }
            }
            catch (Exception ex)
            {
                Log("Ошибка чтения конфигурации: " + ex.Message);
                return new AppConfig();
            }
        }

        public static void Save(AppConfig config)
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppConfig));
                using (MemoryStream stream = new MemoryStream())
                {
                    serializer.WriteObject(stream, config);
                    string temp = ConfigPath + ".tmp";
                    File.WriteAllBytes(temp, stream.ToArray());
                    if (File.Exists(ConfigPath)) File.Delete(ConfigPath);
                    File.Move(temp, ConfigPath);
                }
            }
            catch (Exception ex)
            {
                Log("Ошибка сохранения конфигурации: " + ex.Message);
            }
        }

        public static WatchState LoadState()
        {
            try
            {
                if (!File.Exists(StatePath)) return null;
                byte[] bytes = File.ReadAllBytes(StatePath);
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(WatchState));
                using (MemoryStream stream = new MemoryStream(bytes))
                    return serializer.ReadObject(stream) as WatchState;
            }
            catch { return null; }
        }

        public static void SaveState(WatchState state)
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(WatchState));
                using (MemoryStream stream = new MemoryStream())
                {
                    serializer.WriteObject(stream, state);
                    File.WriteAllBytes(StatePath, stream.ToArray());
                }
            }
            catch (Exception ex) { Log("Ошибка сохранения состояния: " + ex.Message); }
        }

        public static void DeleteState()
        {
            try { if (File.Exists(StatePath)) File.Delete(StatePath); } catch { }
        }

        public static void Log(string message)
        {
            try
            {
                lock (LogLock)
                {
                    Directory.CreateDirectory(DataDir);
                    if (File.Exists(LogPath) && new FileInfo(LogPath).Length > 512 * 1024)
                    {
                        string[] lines = File.ReadAllLines(LogPath);
                        int start = Math.Max(0, lines.Length - 300);
                        List<string> tail = new List<string>();
                        for (int i = start; i < lines.Length; i++) tail.Add(lines[i]);
                        File.WriteAllLines(LogPath, tail.ToArray(), Encoding.UTF8);
                    }
                    File.AppendAllText(LogPath,
                        string.Format("{0:yyyy-MM-dd HH:mm:ss} {1}{2}", DateTime.Now, message, Environment.NewLine),
                        Encoding.UTF8);
                }
            }
            catch { }
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
                    return key != null && key.GetValue(RunValue) != null;
            }
            catch { return false; }
        }

        public static void SetAutoStart(bool enabled, string exePath)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (key == null) return;
                    if (enabled)
                        key.SetValue(RunValue, "\"" + exePath + "\" --minimized");
                    else
                        key.DeleteValue(RunValue, false);
                }
            }
            catch (Exception ex) { Log("Ошибка автозапуска: " + ex.Message); }
        }
    }
}
