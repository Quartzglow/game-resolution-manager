using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace GameResolutionManager
{
    public class GameWatcher
    {
        private readonly AppConfig _config;
        private readonly DisplayService _display;
        private readonly Timer _timer;
        private bool _enabled;
        private GameProfile _active;
        private DisplayMode _original;
        private bool _ticking;

        public event Action<string> Activity;
        public event Action StateChanged;

        public GameProfile ActiveProfile { get { return _active; } }
        public bool Enabled
        {
            get { return _enabled; }
            set
            {
                if (_enabled == value) return;
                _enabled = value;
                if (!_enabled) Restore("Наблюдатель поставлен на паузу");
            }
        }

        public GameWatcher(AppConfig config, DisplayService display)
        {
            _config = config;
            _display = display;
            _timer = new Timer();
            _timer.Interval = 400;
            _timer.Tick += TimerTick;
        }

        public void Start()
        {
            _timer.Start();
            Tick();
        }

        public void Stop()
        {
            _timer.Stop();
            if (_active != null) Restore("Приложение закрыто");
        }

        public void Recover()
        {
            WatchState state = ConfigStore.LoadState();
            if (state == null) return;
            GameProfile profile = null;
            foreach (GameProfile game in _config.Games)
                if (game.Id == state.ProfileId) { profile = game; break; }
            bool running = profile != null && profile.Enabled && IsProfileRunning(profile);
            if (running)
            {
                _active = profile;
                _original = new DisplayMode();
                _original.Device = state.Device;
                _original.Width = state.Width;
                _original.Height = state.Height;
                _original.Refresh = state.Refresh;
                _original.Bits = state.Bits;
                ConfigStore.Log("Восстановлено состояние: игра " + profile.Name + " всё ещё запущена");
            }
            else
            {
                if (state.Width > 0 && state.Height > 0)
                {
                    string result = _display.SetMode(state.Device, state.Width, state.Height, state.Refresh);
                    ConfigStore.Log("Восстановлен режим после сбоя: " + result);
                }
                ConfigStore.DeleteState();
            }
        }

        private void TimerTick(object sender, EventArgs e)
        {
            Tick();
        }

        private void Tick()
        {
            if (!_enabled || _ticking) return;
            _ticking = true;
            try
            {
                List<GameProfile> running = FindRunningProfiles();
                if (running.Count == 0)
                {
                    if (_active != null) Restore("Игра закрыта");
                    return;
                }

                GameProfile target = null;
                if (_active != null)
                {
                    foreach (GameProfile game in running)
                        if (game.Id == _active.Id) { target = game; break; }
                }
                if (target == null) target = running[running.Count - 1];
                if (_active != null && _active.Id == target.Id) return;

                if (_active == null)
                {
                    _original = _display.GetCurrent(target.MonitorDevice);
                    if (_original == null) _original = _display.GetCurrent(_display.GetPrimaryDevice());
                }
                _active = target;
                SaveState();
                string result = _display.SetMode(target.MonitorDevice, target.Width, target.Height, target.Refresh);
                string message = string.Format("{0}: {1} × {2} @ {3} Гц — {4}",
                    target.Name, target.Width, target.Height, target.Refresh, result);
                ConfigStore.Log("Запуск игры. " + message);
                Raise(message);
            }
            catch (Exception ex)
            {
                ConfigStore.Log("Ошибка наблюдателя: " + ex.Message);
            }
            finally
            {
                _ticking = false;
            }
        }

        private List<GameProfile> FindRunningProfiles()
        {
            List<GameProfile> running = new List<GameProfile>();
            Dictionary<string, Process[]> processMap = new Dictionary<string, Process[]>(StringComparer.OrdinalIgnoreCase);
            List<Process> all = new List<Process>();
            try
            {
                foreach (GameProfile profile in _config.Games)
                {
                    if (!profile.Enabled || !profile.HasTarget) continue;
                    bool found = false;
                    foreach (string name in profile.GetProcessNames())
                    {
                        Process[] processes;
                        if (!processMap.TryGetValue(name, out processes))
                        {
                            processes = Process.GetProcessesByName(name);
                            processMap[name] = processes;
                            foreach (Process p in processes) all.Add(p);
                        }
                        foreach (Process p in processes)
                        {
                            if (ProcessMatches(p, profile))
                            {
                                found = true;
                                break;
                            }
                        }
                        if (found) break;
                    }
                    if (found) running.Add(profile);
                }
            }
            finally
            {
                foreach (Process p in all)
                {
                    try { p.Dispose(); } catch { }
                }
            }
            return running;
        }

        private bool IsProfileRunning(GameProfile profile)
        {
            List<Process> all = new List<Process>();
            try
            {
                foreach (string name in profile.GetProcessNames())
                {
                    Process[] processes = Process.GetProcessesByName(name);
                    foreach (Process p in processes)
                    {
                        all.Add(p);
                        if (ProcessMatches(p, profile)) return true;
                    }
                }
                return false;
            }
            finally
            {
                foreach (Process p in all)
                {
                    try { p.Dispose(); } catch { }
                }
            }
        }

        private bool ProcessMatches(Process process, GameProfile profile)
        {
            if (string.IsNullOrEmpty(profile.InstallDir)) return true;
            try
            {
                string file = process.MainModule.FileName;
                string dir = Path.GetFullPath(profile.InstallDir).TrimEnd('\\') + "\\";
                return file.StartsWith(dir, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return true;
            }
        }

        private void SaveState()
        {
            if (_active == null || _original == null) return;
            WatchState state = new WatchState();
            state.ProfileId = _active.Id;
            state.Device = _original.Device;
            state.Width = _original.Width;
            state.Height = _original.Height;
            state.Refresh = _original.Refresh;
            state.Bits = _original.Bits;
            ConfigStore.SaveState(state);
        }

        private void Restore(string reason)
        {
            if (_original != null)
            {
                string result = _display.SetMode(_original.Device, _original.Width, _original.Height, _original.Refresh);
                string message = string.Format("{0}. Восстановлен режим {1} × {2} @ {3} Гц — {4}",
                    reason, _original.Width, _original.Height, _original.Refresh, result);
                ConfigStore.Log(message);
                Raise(message);
            }
            _active = null;
            _original = null;
            ConfigStore.DeleteState();
            if (StateChanged != null) StateChanged();
        }

        private void Raise(string message)
        {
            if (Activity != null) Activity(message);
            if (StateChanged != null) StateChanged();
        }
    }
}
