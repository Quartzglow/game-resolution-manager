using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GameResolutionManager
{
    public static class SteamScanner
    {
        public static int MergeSteamGames(AppConfig config)
        {
            List<GameProfile> found = ScanSteamGames();
            int added = 0;
            foreach (GameProfile game in found)
            {
                if (config.RemovedSteamAppIds.Contains(game.SteamAppId)) continue;
                GameProfile existing = config.Games.FirstOrDefault(delegate(GameProfile g) { return g.Id == game.Id; });
                if (existing == null)
                {
                    if (game.SteamAppId == "4262460")
                    {
                        game.Width = 1440;
                        game.Height = 1080;
                        game.Refresh = 180;
                        game.Enabled = true;
                    }
                    config.Games.Add(game);
                    added++;
                }
                else
                {
                    existing.Name = game.Name;
                    if (string.IsNullOrEmpty(existing.InstallDir) || !Directory.Exists(existing.InstallDir))
                        existing.InstallDir = game.InstallDir;
                    if (string.IsNullOrEmpty(existing.ExecutablePath) || !File.Exists(existing.ExecutablePath))
                        existing.ExecutablePath = game.ExecutablePath;
                    if (string.IsNullOrEmpty(existing.ProcessNames))
                        existing.ProcessNames = game.ProcessNames;
                    if (string.IsNullOrEmpty(existing.Source))
                        existing.Source = "Steam";
                    if (string.IsNullOrEmpty(existing.SteamAppId))
                        existing.SteamAppId = game.SteamAppId;
                }
            }
            return added;
        }

        public static List<GameProfile> ScanSteamGames()
        {
            List<GameProfile> result = new List<GameProfile>();
            List<string> libraries = FindLibraries();
            HashSet<string> seenApps = new HashSet<string>();
            foreach (string library in libraries)
            {
                string steamApps = Path.Combine(library, "steamapps");
                if (!Directory.Exists(steamApps)) continue;
                string[] manifests;
                try { manifests = Directory.GetFiles(steamApps, "appmanifest_*.acf"); }
                catch { continue; }
                foreach (string manifest in manifests)
                {
                    try
                    {
                        string content = File.ReadAllText(manifest);
                        string appId = GetValue(content, "appid");
                        if (string.IsNullOrEmpty(appId))
                            appId = Path.GetFileNameWithoutExtension(manifest).Replace("appmanifest_", "");
                        if (string.IsNullOrEmpty(appId) || !seenApps.Add(appId)) continue;
                        if (appId == "228980") continue;
                        string name = GetValue(content, "name");
                        string installDir = GetValue(content, "installdir");
                        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(installDir)) continue;
                        if (name.IndexOf("Steamworks", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                        string gameDir = Path.Combine(steamApps, "common", installDir);
                        if (!Directory.Exists(gameDir)) continue;
                        string exe = PickExecutable(gameDir, name, installDir);
                        string processes = "";
                        if (!string.IsNullOrEmpty(exe))
                        {
                            processes = Path.GetFileNameWithoutExtension(exe);
                            string protectedGame = Path.Combine(gameDir, "start_protected_game.exe");
                            if (File.Exists(protectedGame))
                                processes += ", start_protected_game";
                        }
                        GameProfile profile = new GameProfile();
                        profile.Id = "steam:" + appId;
                        profile.Name = name;
                        profile.Source = "Steam";
                        profile.SteamAppId = appId;
                        profile.InstallDir = gameDir;
                        profile.ExecutablePath = exe;
                        profile.ProcessNames = processes;
                        profile.Enabled = false;
                        result.Add(profile);
                    }
                    catch { }
                }
            }
            result.Sort(delegate(GameProfile a, GameProfile b)
            {
                return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            });
            return result;
        }

        private static List<string> FindLibraries()
        {
            List<string> libraries = new List<string>();
            string steamPath = "";
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                    if (key != null) steamPath = key.GetValue("SteamPath") as string;
                if (string.IsNullOrEmpty(steamPath))
                {
                    using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam"))
                        if (key != null) steamPath = key.GetValue("InstallPath") as string;
                }
            }
            catch { }
            if (string.IsNullOrEmpty(steamPath)) steamPath = @"C:\Program Files (x86)\Steam";
            steamPath = steamPath.Replace('/', '\\').TrimEnd('\\');
            if (Directory.Exists(steamPath)) libraries.Add(steamPath);

            string foldersFile = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
            if (File.Exists(foldersFile))
            {
                try
                {
                    string content = File.ReadAllText(foldersFile);
                    foreach (Match match in Regex.Matches(content, "\"path\"\\s+\"([^\"]+)\""))
                    {
                        string path = Unescape(match.Groups[1].Value).Replace('/', '\\').TrimEnd('\\');
                        if (Directory.Exists(path) && !libraries.Contains(path, StringComparer.OrdinalIgnoreCase))
                            libraries.Add(path);
                    }
                }
                catch { }
            }
            return libraries;
        }

        private static string GetValue(string content, string key)
        {
            Match match = Regex.Match(content, "\"" + Regex.Escape(key) + "\"\\s+\"([^\"]*)\"", RegexOptions.IgnoreCase);
            return match.Success ? Unescape(match.Groups[1].Value) : "";
        }

        private static string Unescape(string value)
        {
            return value.Replace("\\\\", "\\").Replace("\\\"", "\"");
        }

        private static string PickExecutable(string dir, string gameName, string installDir)
        {
            string[] exes;
            try { exes = Directory.GetFiles(dir, "*.exe", SearchOption.TopDirectoryOnly); }
            catch { return ""; }
            string normName = Normalize(gameName);
            string normDir = Normalize(installDir);
            string best = null;
            int bestScore = int.MinValue;
            foreach (string exe in exes)
            {
                string file = Path.GetFileNameWithoutExtension(exe);
                string norm = Normalize(file);
                if (IsHelper(norm)) continue;
                int score = 0;
                if (norm == normName || norm == normDir) score += 1000;
                else if (norm.StartsWith(normName) || norm.StartsWith(normDir) ||
                         normName.StartsWith(norm) || normDir.StartsWith(norm)) score += 500;
                else if (norm.IndexOf(normName, StringComparison.Ordinal) >= 0 ||
                         norm.IndexOf(normDir, StringComparison.Ordinal) >= 0) score += 250;
                if (norm.IndexOf("launcher", StringComparison.Ordinal) >= 0) score -= 400;
                if (norm.IndexOf("x64", StringComparison.Ordinal) >= 0 ||
                    norm.IndexOf("win64", StringComparison.Ordinal) >= 0) score += 60;
                try { score += (int)Math.Min(new FileInfo(exe).Length / (1024 * 1024), 30); }
                catch { }
                if (score > bestScore)
                {
                    bestScore = score;
                    best = exe;
                }
            }
            return best ?? "";
        }

        private static bool IsHelper(string norm)
        {
            string[] helpers = new string[]
            {
                "unins", "setup", "install", "crash", "crashpad", "easyanticheat", "eac",
                "dxsetup", "vcredist", "redist", "unitycrashhandler", "notification",
                "helper", "report", "upload", "diagnostic"
            };
            foreach (string helper in helpers)
                if (norm.IndexOf(helper, StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        private static string Normalize(string value)
        {
            if (value == null) return "";
            char[] chars = new char[value.Length];
            int count = 0;
            foreach (char c in value)
                if (char.IsLetterOrDigit(c)) chars[count++] = char.ToLowerInvariant(c);
            return new string(chars, 0, count);
        }
    }
}
