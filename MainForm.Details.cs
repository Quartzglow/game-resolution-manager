using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace GameResolutionManager
{
    public partial class MainForm
    {
        private void BuildDetails()
        {
            _detail = new Panel();
            _detail.BackColor = Theme.Bg;
            _detail.Visible = false;
            _detail.Resize += delegate { LayoutDetails(); };
            _content.Controls.Add(_detail);

            _picIcon = new PictureBox();
            _picIcon.SizeMode = PictureBoxSizeMode.Zoom;
            _picIcon.BackColor = Theme.Bg;
            _detail.Controls.Add(_picIcon);

            _lblGameName = Theme.MakeLabel("", Theme.GameTitle, Theme.Text);
            _lblGameName.AutoSize = false;
            _lblGameName.TextAlign = ContentAlignment.MiddleLeft;
            _detail.Controls.Add(_lblGameName);

            _lblGameSub = Theme.MakeLabel("", Theme.BodySmall, Theme.Muted);
            _lblGameSub.AutoSize = false;
            _lblGameSub.TextAlign = ContentAlignment.MiddleLeft;
            _detail.Controls.Add(_lblGameSub);

            _lblGameEnabled = Theme.MakeLabel("Включено", Theme.BodySmall, Theme.Muted);
            _lblGameEnabled.AutoSize = false;
            _lblGameEnabled.TextAlign = ContentAlignment.MiddleRight;
            _detail.Controls.Add(_lblGameEnabled);

            _toggleGame = new ToggleSwitch();
            _toggleGame.CheckedChanged += GameEnabledChanged;
            _detail.Controls.Add(_toggleGame);

            BuildModeCard();
            BuildProcessCard();
            BuildBehaviorCard();

            LayoutDetails();
        }

        private void BuildModeCard()
        {
            _modeCard = new RoundedPanel();
            _modeCard.FillColor = Theme.Card;
            _modeCard.BorderColor = Theme.Border;
            _detail.Controls.Add(_modeCard);

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.BackColor = Theme.Card;
            grid.Padding = new Padding(20, 12, 20, 12);
            grid.ColumnCount = 3;
            grid.RowCount = 5;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 29));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 23));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _modeCard.Controls.Add(grid);

            Label title = Theme.MakeLabel("ЦЕЛЕВОЙ РЕЖИМ", Theme.Section, Theme.MutedDark);
            grid.Controls.Add(title, 0, 0);
            grid.SetColumnSpan(title, 3);

            Label monitorLabel = Theme.MakeLabel("Монитор", Theme.BodySmall, Theme.Muted);
            grid.Controls.Add(monitorLabel, 0, 1);
            Label resolutionLabel = Theme.MakeLabel("Разрешение", Theme.BodySmall, Theme.Muted);
            grid.Controls.Add(resolutionLabel, 1, 1);
            Label refreshLabel = Theme.MakeLabel("Частота", Theme.BodySmall, Theme.Muted);
            grid.Controls.Add(refreshLabel, 2, 1);

            _cmbMonitor = new DarkComboBox();
            _cmbMonitor.Dock = DockStyle.Fill;
            _cmbMonitor.Margin = new Padding(0, 0, 12, 0);
            _cmbMonitor.SelectedIndexChanged += MonitorChanged;
            grid.Controls.Add(_cmbMonitor, 0, 2);

            _cmbResolution = new DarkComboBox();
            _cmbResolution.Dock = DockStyle.Fill;
            _cmbResolution.Margin = new Padding(0, 0, 12, 0);
            _cmbResolution.SelectedIndexChanged += ResolutionChanged;
            grid.Controls.Add(_cmbResolution, 1, 2);

            _cmbRefresh = new DarkComboBox();
            _cmbRefresh.Dock = DockStyle.Fill;
            _cmbRefresh.Margin = new Padding(0);
            _cmbRefresh.SelectedIndexChanged += RefreshChanged;
            grid.Controls.Add(_cmbRefresh, 2, 2);

            Panel buttons = new Panel();
            buttons.Dock = DockStyle.Fill;
            buttons.BackColor = Theme.Card;
            buttons.Margin = new Padding(0);
            grid.Controls.Add(buttons, 0, 3);
            grid.SetColumnSpan(buttons, 3);

            _btnApply = new RoundedButton();
            _btnApply.Text = "Применить сейчас";
            _btnApply.AccentStyle = true;
            _btnApply.Bounds = new Rectangle(0, 4, 160, 36);
            _btnApply.Click += ApplyModeClick;
            buttons.Controls.Add(_btnApply);

            _btnRestore = new RoundedButton();
            _btnRestore.Text = "Вернуть";
            _btnRestore.Bounds = new Rectangle(170, 4, 110, 36);
            _btnRestore.Enabled = false;
            _btnRestore.Click += RestoreModeClick;
            buttons.Controls.Add(_btnRestore);

            Label hint = Theme.MakeLabel("Режим включится при запуске игры и вернётся после выхода.", Theme.BodySmall, Theme.MutedDark);
            hint.AutoSize = false;
            hint.TextAlign = ContentAlignment.MiddleLeft;
            hint.Bounds = new Rectangle(296, 4, Math.Max(120, buttons.Width - 296), 36);
            hint.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            buttons.Controls.Add(hint);
            buttons.Resize += delegate
            {
                hint.Width = Math.Max(100, buttons.ClientSize.Width - 296);
            };

            Label note = Theme.MakeLabel("Применение вручную меняет режим сразу — удобно для проверки.", Theme.BodySmall, Theme.MutedDark);
            note.AutoSize = false;
            note.Dock = DockStyle.Fill;
            note.TextAlign = ContentAlignment.MiddleLeft;
            grid.Controls.Add(note, 0, 4);
            grid.SetColumnSpan(note, 3);
        }

        private void BuildProcessCard()
        {
            _procCard = new RoundedPanel();
            _procCard.FillColor = Theme.Card;
            _procCard.BorderColor = Theme.Border;
            _detail.Controls.Add(_procCard);

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.BackColor = Theme.Card;
            grid.Padding = new Padding(20, 12, 20, 12);
            grid.ColumnCount = 2;
            grid.RowCount = 6;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 98));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _procCard.Controls.Add(grid);

            Label title = Theme.MakeLabel("ЗАПУСК И ПРОЦЕССЫ", Theme.Section, Theme.MutedDark);
            grid.Controls.Add(title, 0, 0);
            grid.SetColumnSpan(title, 2);

            Label exeLabel = Theme.MakeLabel("Исполняемый файл", Theme.BodySmall, Theme.Muted);
            grid.Controls.Add(exeLabel, 0, 1);
            grid.SetColumnSpan(exeLabel, 2);

            _txtExe = Theme.MakeTextBox(true);
            _txtExe.Dock = DockStyle.Fill;
            _txtExe.Margin = new Padding(0, 0, 10, 0);
            grid.Controls.Add(_txtExe, 0, 2);

            _btnBrowse = new RoundedButton();
            _btnBrowse.Text = "Обзор…";
            _btnBrowse.Font = Theme.BodySmall;
            _btnBrowse.Dock = DockStyle.Fill;
            _btnBrowse.Margin = new Padding(0);
            _btnBrowse.Click += BrowseGameClick;
            grid.Controls.Add(_btnBrowse, 1, 2);

            Label processesLabel = Theme.MakeLabel("Процессы (через запятую)", Theme.BodySmall, Theme.Muted);
            grid.Controls.Add(processesLabel, 0, 3);
            grid.SetColumnSpan(processesLabel, 2);

            _txtProcesses = Theme.MakeTextBox(false);
            _txtProcesses.Dock = DockStyle.Fill;
            _txtProcesses.Margin = new Padding(0);
            _txtProcesses.Leave += ProcessesLeave;
            grid.Controls.Add(_txtProcesses, 0, 4);
            grid.SetColumnSpan(_txtProcesses, 2);

            Label hint = Theme.MakeLabel("Для Steam-игр с Easy Anti-Cheat автоматически добавлен процесс start_protected_game.", Theme.BodySmall, Theme.MutedDark);
            hint.AutoSize = false;
            hint.Dock = DockStyle.Fill;
            hint.TextAlign = ContentAlignment.BottomLeft;
            grid.Controls.Add(hint, 0, 5);
            grid.SetColumnSpan(hint, 2);
        }

        private void BuildBehaviorCard()
        {
            _behaviorCard = new RoundedPanel();
            _behaviorCard.FillColor = Theme.Card;
            _behaviorCard.BorderColor = Theme.Border;
            _detail.Controls.Add(_behaviorCard);

            Label title = Theme.MakeLabel("Запускать при входе в Windows", Theme.Semibold, Theme.Text);
            title.Location = new Point(20, 16);
            _behaviorCard.Controls.Add(title);

            Label subtitle = Theme.MakeLabel("Приложение будет работать в трее и автоматически следить за играми.", Theme.BodySmall, Theme.Muted);
            subtitle.Location = new Point(20, 40);
            _behaviorCard.Controls.Add(subtitle);

            _toggleAutoStart = new ToggleSwitch();
            _toggleAutoStart.Location = new Point(420, 31);
            _toggleAutoStart.CheckedChanged += AutoStartChanged;
            _behaviorCard.Controls.Add(_toggleAutoStart);

            _btnDelete = new RoundedButton();
            _btnDelete.Text = "Удалить из списка";
            _btnDelete.DangerStyle = true;
            _btnDelete.Font = Theme.BodySmall;
            _btnDelete.Click += DeleteGameClick;
            _behaviorCard.Controls.Add(_btnDelete);

            _behaviorCard.Resize += delegate { LayoutBehaviorCard(); };
            LayoutBehaviorCard();
        }

        private void LayoutBehaviorCard()
        {
            if (_behaviorCard == null || _toggleAutoStart == null) return;
            int width = _behaviorCard.Width;
            _toggleAutoStart.Location = new Point(Math.Max(330, width - 300), 31);
            _btnDelete.Bounds = new Rectangle(width - 170, 25, 150, 36);
        }

        private void LayoutContent()
        {
            if (_content == null || _detail == null) return;
            int width = Math.Max(680, _content.ClientSize.Width - 54);
            _detail.Bounds = new Rectangle(26, 14, width, 618);
            if (_emptyState != null)
                _emptyState.Bounds = new Rectangle(0, 0, _content.ClientSize.Width, _content.ClientSize.Height);
        }

        private void LayoutDetails()
        {
            if (_detail == null || _detail.Width <= 0) return;
            int width = _detail.ClientSize.Width;
            _picIcon.Bounds = new Rectangle(0, 0, 58, 58);
            _lblGameName.Location = new Point(72, 0);
            _lblGameName.Size = new Size(width - 300, 34);
            _lblGameSub.Location = new Point(74, 37);
            _lblGameSub.Size = new Size(width - 300, 20);
            _lblGameEnabled.Location = new Point(width - 230, 8);
            _lblGameEnabled.Size = new Size(160, 24);
            _toggleGame.Location = new Point(width - 56, 9);

            _modeCard.Bounds = new Rectangle(0, 78, width, 202);
            _procCard.Bounds = new Rectangle(0, 294, width, 194);
            _behaviorCard.Bounds = new Rectangle(0, 502, width, 86);
        }

        private void PopulateDetails(GameProfile game)
        {
            _loadingUi = true;
            try
            {
                _lblGameName.Text = game.Name;
                _lblGameSub.Text = BuildGameSub(game);
                _picIcon.Image = GetGameIcon(game);
                _toggleGame.Checked = game.Enabled;
                _lblGameEnabled.Text = game.Enabled ? "Включено" : "Выключено";
                _txtExe.Text = game.ExecutablePath;
                _txtProcesses.Text = game.ProcessNames;
                _toggleAutoStart.Checked = _config.AutoStart;

                _cmbMonitor.Items.Clear();
                foreach (DisplayDeviceInfo info in _displays) _cmbMonitor.Items.Add(info);
                string device = game.MonitorDevice;
                if (string.IsNullOrEmpty(device))
                {
                    device = _display.GetPrimaryDevice();
                    game.MonitorDevice = device;
                    ConfigStore.Save(_config);
                }
                int monitorIndex = 0;
                for (int i = 0; i < _cmbMonitor.Items.Count; i++)
                {
                    DisplayDeviceInfo info = _cmbMonitor.Items[i] as DisplayDeviceInfo;
                    if (info != null && info.DeviceName == device) { monitorIndex = i; break; }
                }
                _cmbMonitor.SelectedIndex = monitorIndex;
                FillResolutions(game);
            }
            finally
            {
                _loadingUi = false;
            }
        }

        private string BuildGameSub(GameProfile game)
        {
            string exe = string.IsNullOrEmpty(game.ExecutablePath)
                ? "файл не выбран"
                : Path.GetFileName(game.ExecutablePath);
            int processCount = game.GetProcessNames().Count;
            return string.Format("{0}   ·   {1}   ·   процессов: {2}", game.SourceText, exe, processCount);
        }

        private void FillResolutions(GameProfile game)
        {
            string device = game.MonitorDevice;
            if (string.IsNullOrEmpty(device)) device = _display.GetPrimaryDevice();
            List<DisplayMode> modes = _display.GetModes(device);
            DisplayMode current = _display.GetCurrent(device);

            List<ModeOption> options = new List<ModeOption>();
            HashSet<string> seen = new HashSet<string>();
            foreach (DisplayMode mode in modes)
            {
                string key = mode.Width + "x" + mode.Height;
                if (!seen.Add(key)) continue;
                ModeOption option = new ModeOption();
                option.Width = mode.Width;
                option.Height = mode.Height;
                options.Add(option);
            }
            options.Sort(delegate(ModeOption a, ModeOption b)
            {
                int c = a.Width.CompareTo(b.Width);
                if (c != 0) return c;
                return a.Height.CompareTo(b.Height);
            });

            _cmbResolution.Items.Clear();
            int selectedIndex = 0;
            int targetW = game.Width > 0 ? game.Width : (current != null ? current.Width : 0);
            int targetH = game.Height > 0 ? game.Height : (current != null ? current.Height : 0);
            for (int i = 0; i < options.Count; i++)
            {
                _cmbResolution.Items.Add(options[i]);
                if (options[i].Width == targetW && options[i].Height == targetH) selectedIndex = i;
            }
            if (_cmbResolution.Items.Count > 0) _cmbResolution.SelectedIndex = selectedIndex;
            FillRefreshes(game);
        }

        private void FillRefreshes(GameProfile game)
        {
            ModeOption option = _cmbResolution.SelectedItem as ModeOption;
            if (option == null) return;
            string device = game.MonitorDevice;
            if (string.IsNullOrEmpty(device)) device = _display.GetPrimaryDevice();
            List<DisplayMode> modes = _display.GetModes(device);
            DisplayMode current = _display.GetCurrent(device);

            List<int> rates = new List<int>();
            foreach (DisplayMode mode in modes)
            {
                if (mode.Width != option.Width || mode.Height != option.Height) continue;
                if (!rates.Contains(mode.Refresh)) rates.Add(mode.Refresh);
            }
            rates.Sort(delegate(int a, int b) { return b.CompareTo(a); });

            int target = game.Refresh > 0 ? game.Refresh : (current != null ? current.Refresh : 60);
            _cmbRefresh.Items.Clear();
            int selectedIndex = 0;
            int bestDiff = int.MaxValue;
            for (int i = 0; i < rates.Count; i++)
            {
                _cmbRefresh.Items.Add(rates[i]);
                int diff = Math.Abs(rates[i] - target);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    selectedIndex = i;
                }
            }
            if (_cmbRefresh.Items.Count > 0)
            {
                _cmbRefresh.SelectedIndex = selectedIndex;
                if (game.HasTarget) game.Refresh = rates[selectedIndex];
            }
        }

        private void MonitorChanged(object sender, EventArgs e)
        {
            if (_loadingUi || _selected == null) return;
            DisplayDeviceInfo info = _cmbMonitor.SelectedItem as DisplayDeviceInfo;
            if (info == null) return;
            _selected.MonitorDevice = info.DeviceName;
            _loadingUi = true;
            FillResolutions(_selected);
            _loadingUi = false;
            ConfigStore.Save(_config);
            UpdateGameSub();
        }

        private void ResolutionChanged(object sender, EventArgs e)
        {
            if (_loadingUi || _selected == null) return;
            ModeOption option = _cmbResolution.SelectedItem as ModeOption;
            if (option == null) return;
            _selected.Width = option.Width;
            _selected.Height = option.Height;
            _loadingUi = true;
            FillRefreshes(_selected);
            _loadingUi = false;
            ConfigStore.Save(_config);
            UpdateGameSub();
            _gameList.Invalidate();
        }

        private void RefreshChanged(object sender, EventArgs e)
        {
            if (_loadingUi || _selected == null) return;
            if (_cmbRefresh.SelectedItem == null) return;
            _selected.Refresh = (int)_cmbRefresh.SelectedItem;
            ConfigStore.Save(_config);
            UpdateGameSub();
            _gameList.Invalidate();
        }

        private void UpdateGameSub()
        {
            if (_selected != null) _lblGameSub.Text = BuildGameSub(_selected);
        }

        private void GameEnabledChanged(object sender, EventArgs e)
        {
            if (_loadingUi || _selected == null) return;
            _selected.Enabled = _toggleGame.Checked;

            if (_selected.Enabled && !_selected.HasTarget)
            {
                ModeOption option = _cmbResolution.SelectedItem as ModeOption;
                if (option == null || _cmbRefresh.SelectedItem == null)
                {
                    _selected.Enabled = false;
                    _loadingUi = true;
                    _toggleGame.Checked = false;
                    _loadingUi = false;
                    SetLastEvent("Сначала выберите разрешение и частоту");
                }
                else
                {
                    _selected.Width = option.Width;
                    _selected.Height = option.Height;
                    _selected.Refresh = (int)_cmbRefresh.SelectedItem;
                }
            }

            _lblGameEnabled.Text = _selected.Enabled ? "Включено" : "Выключено";
            ConfigStore.Save(_config);
            _gameList.Invalidate();
            UpdateWatcherUi();
        }

        private void AutoStartChanged(object sender, EventArgs e)
        {
            if (_loadingUi) return;
            _config.AutoStart = _toggleAutoStart.Checked;
            ConfigStore.SetAutoStart(_config.AutoStart, Application.ExecutablePath);
            ConfigStore.Save(_config);
            SetLastEvent(_config.AutoStart ? "Автозапуск включён" : "Автозапуск выключен");
        }

        private void BrowseGameClick(object sender, EventArgs e)
        {
            if (_selected == null) return;
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Выберите исполняемый файл игры";
                dialog.Filter = "Программы (*.exe)|*.exe";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                _selected.ExecutablePath = dialog.FileName;
                _selected.InstallDir = Path.GetDirectoryName(dialog.FileName);
                string processes = Path.GetFileNameWithoutExtension(dialog.FileName);
                string protectedGame = Path.Combine(_selected.InstallDir, "start_protected_game.exe");
                if (File.Exists(protectedGame)) processes += ", start_protected_game";
                _selected.ProcessNames = processes;
                _iconCache.Clear();
                _loadingUi = true;
                _txtExe.Text = _selected.ExecutablePath;
                _txtProcesses.Text = _selected.ProcessNames;
                _picIcon.Image = GetGameIcon(_selected);
                _loadingUi = false;
                UpdateGameSub();
                ConfigStore.Save(_config);
                _gameList.Invalidate();
                SetLastEvent("Выбран файл: " + Path.GetFileName(dialog.FileName));
            }
        }

        private void ProcessesLeave(object sender, EventArgs e)
        {
            if (_loadingUi || _selected == null) return;
            _selected.ProcessNames = _txtProcesses.Text.Trim();
            UpdateGameSub();
            ConfigStore.Save(_config);
        }

        private void ApplyModeClick(object sender, EventArgs e)
        {
            if (_selected == null) return;
            ModeOption option = _cmbResolution.SelectedItem as ModeOption;
            if (option == null || _cmbRefresh.SelectedItem == null)
            {
                SetLastEvent("Сначала выберите разрешение и частоту");
                return;
            }
            string device = _selected.MonitorDevice;
            if (string.IsNullOrEmpty(device)) device = _display.GetPrimaryDevice();
            DisplayMode original = _display.GetCurrent(device);
            int refresh = (int)_cmbRefresh.SelectedItem;
            string result = _display.SetMode(device, option.Width, option.Height, refresh);
            if (result == "OK")
            {
                _manualOriginal = original;
                _btnRestore.Enabled = true;
                _selected.Width = option.Width;
                _selected.Height = option.Height;
                _selected.Refresh = refresh;
                ConfigStore.Save(_config);
                UpdateGameSub();
                _gameList.Invalidate();
                SetLastEvent(string.Format("Применено: {0} × {1} @ {2} Гц", option.Width, option.Height, refresh));
            }
            else
            {
                SetLastEvent("Не удалось применить режим: " + result);
                MessageBox.Show(this, "Не удалось применить режим:\n" + result, "Game Resolution Manager",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void RestoreModeClick(object sender, EventArgs e)
        {
            RestoreManualMode();
        }

        private void RestoreManualMode()
        {
            if (_manualOriginal == null) return;
            DisplayMode original = _manualOriginal;
            _manualOriginal = null;
            _btnRestore.Enabled = false;
            string result = _display.SetMode(original.Device, original.Width, original.Height, original.Refresh);
            SetLastEvent(string.Format("Возвращён режим {0} × {1} @ {2} Гц — {3}",
                original.Width, original.Height, original.Refresh, result));
        }

        private void AddGameClick(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Добавить игру";
                dialog.Filter = "Программы (*.exe)|*.exe";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                GameProfile game = new GameProfile();
                game.Id = "manual:" + Guid.NewGuid().ToString("N");
                game.Name = Path.GetFileNameWithoutExtension(dialog.FileName);
                try
                {
                    FileVersionInfo info = FileVersionInfo.GetVersionInfo(dialog.FileName);
                    if (!string.IsNullOrEmpty(info.FileDescription)) game.Name = info.FileDescription.Trim();
                }
                catch { }
                game.Source = "Manual";
                game.InstallDir = Path.GetDirectoryName(dialog.FileName);
                game.ExecutablePath = dialog.FileName;
                string processes = Path.GetFileNameWithoutExtension(dialog.FileName);
                string protectedGame = Path.Combine(game.InstallDir, "start_protected_game.exe");
                if (File.Exists(protectedGame)) processes += ", start_protected_game";
                game.ProcessNames = processes;
                game.Enabled = false;
                game.MonitorDevice = _display.GetPrimaryDevice();
                _config.Games.Add(game);
                ConfigStore.Save(_config);
                RefreshGameList();
                int index = _gameList.Items.IndexOf(game);
                if (index >= 0) _gameList.SelectedIndex = index;
                SetLastEvent("Добавлена игра: " + game.Name);
            }
        }

        private void RescanSteamClick(object sender, EventArgs e)
        {
            int added = SteamScanner.MergeSteamGames(_config);
            ConfigStore.Save(_config);
            RefreshGameList();
            SetLastEvent(added > 0 ? "Добавлено игр из Steam: " + added : "Новых игр Steam не найдено");
        }

        private void DeleteGameClick(object sender, EventArgs e)
        {
            if (_selected == null) return;
            string question = string.Format("Удалить «{0}» из списка?\nНастройки этой игры будут удалены.", _selected.Name);
            if (MessageBox.Show(this, question, "Game Resolution Manager",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            GameProfile game = _selected;
            if (!string.IsNullOrEmpty(game.SteamAppId) && !_config.RemovedSteamAppIds.Contains(game.SteamAppId))
                _config.RemovedSteamAppIds.Add(game.SteamAppId);
            _config.Games.Remove(game);
            _config.SelectedGameId = "";
            _selected = null;
            ConfigStore.Save(_config);
            RefreshGameList();
            SelectInitialGame();
            SetLastEvent("Игра удалена: " + game.Name);
        }
    }
}
