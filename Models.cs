using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GameResolutionManager
{
    [DataContract]
    public class GameProfile
    {
        [DataMember] public string Id;
        [DataMember] public string Name;
        [DataMember] public string Source;
        [DataMember] public string SteamAppId;
        [DataMember] public string InstallDir;
        [DataMember] public string ExecutablePath;
        [DataMember] public string ProcessNames;
        [DataMember] public bool Enabled;
        [DataMember] public string MonitorDevice;
        [DataMember] public int Width;
        [DataMember] public int Height;
        [DataMember] public int Refresh;

        public bool HasTarget
        {
            get { return Width > 0 && Height > 0 && Refresh > 0; }
        }

        public string TargetText
        {
            get
            {
                return HasTarget
                    ? string.Format("{0} × {1} @ {2} Гц", Width, Height, Refresh)
                    : "Режим не выбран";
            }
        }

        public string SourceText
        {
            get
            {
                if (Source == "Steam") return "Steam";
                if (Source == "Manual") return "Вручную";
                return Source;
            }
        }

        public List<string> GetProcessNames()
        {
            var result = new List<string>();
            if (string.IsNullOrEmpty(ProcessNames)) return result;
            string[] parts = ProcessNames.Split(new char[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string part in parts)
            {
                string name = part.Trim();
                if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    name = name.Substring(0, name.Length - 4);
                if (name.Length > 0 && !result.Contains(name))
                    result.Add(name);
            }
            return result;
        }
    }

    [DataContract]
    public class AppConfig
    {
        [DataMember] public List<GameProfile> Games = new List<GameProfile>();
        [DataMember] public bool WatcherEnabled = true;
        [DataMember] public string SelectedGameId = "";
        [DataMember] public bool TrayHintShown = false;
        [DataMember] public List<string> RemovedSteamAppIds = new List<string>();
        [DataMember] public bool AutoStart = true;
        [DataMember] public bool Initialized = false;
    }

    public class DisplayMode
    {
        public string Device;
        public int Width;
        public int Height;
        public int Refresh;
        public int Bits;

        public string SizeText
        {
            get { return string.Format("{0} × {1}", Width, Height); }
        }

        public string FullText
        {
            get { return string.Format("{0} × {1} @ {2} Гц", Width, Height, Refresh); }
        }
    }

    public class DisplayDeviceInfo
    {
        public string DeviceName;
        public string Description;
        public bool Primary;

        public override string ToString()
        {
            string suffix = Primary ? " · основной" : "";
            return string.Format("Экран {0}{1}", Description, suffix);
        }
    }

    public class ModeOption
    {
        public int Width;
        public int Height;

        public override string ToString()
        {
            return string.Format("{0} × {1}", Width, Height);
        }
    }

    [DataContract]
    public class WatchState
    {
        [DataMember] public string ProfileId;
        [DataMember] public string Device;
        [DataMember] public int Width;
        [DataMember] public int Height;
        [DataMember] public int Refresh;
        [DataMember] public int Bits;
    }
}
