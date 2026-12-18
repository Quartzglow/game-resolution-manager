using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GameResolutionManager
{
    public partial class MainForm : Form
    {
        private readonly AppConfig _config;
        private readonly DisplayService _display;
        private readonly bool _minimizedStart;
        private readonly List<DisplayDeviceInfo> _displays;
        private readonly Dictionary<string, Image> _iconCache = new Dictionary<string, Image>();

        private GameWatcher _watcher;
        private GameProfile _selected;
        private bool _loadingUi;
        private bool _reallyExit;
        private NotifyIcon _tray;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _trayToggle;
        private Timer _statusTimer;
        private DisplayMode _manualOriginal;
        private int _hoverIndex = -1;

        private TableLayoutPanel _root;
        private Panel _header;
        private Label _lblTitle;
        private Label _lblSubtitle;
        private Label _lblCurrentMode;
        private Label _lblWatcherStatus;
        private Panel _headerDot;
        private ToggleSwitch _toggleWatcher;

        private Panel _sidebar;
        private Label _lblGamesCaption;
        private ListBox _gameList;
        private Label _lblEmptyList;
        private RoundedButton _btnAddGame;
        private RoundedButton _btnRescan;

        private Panel _content;
        private Panel _detail;
        private Panel _emptyState;
        private PictureBox _picIcon;
        private Label _lblGameName;
        private Label _lblGameSub;
        private ToggleSwitch _toggleGame;
        private Label _lblGameEnabled;
        private RoundedPanel _modeCard;
        private RoundedPanel _procCard;
        private RoundedPanel _behaviorCard;
        private DarkComboBox _cmbMonitor;
        private DarkComboBox _cmbResolution;
        private DarkComboBox _cmbRefresh;
        private RoundedButton _btnApply;
        private RoundedButton _btnRestore;
        private RoundedButton _btnBrowse;
        private RoundedButton _btnDelete;
        private TextBox _txtExe;
        private TextBox _txtProcesses;
        private ToggleSwitch _toggleAutoStart;
        private Label _lblLastEvent;
        private Label _lblFooterState;
        private Label _lblFooterCurrent;
        private Panel _footerDot;

        public MainForm(bool minimizedStart)
        {
            _minimizedStart = minimizedStart;
            _display = new DisplayService();
            _displays = _display.GetDisplays();
            _config = ConfigStore.Load();
            int added = SteamScanner.MergeSteamGames(_config);
            if (!_config.Initialized)
            {
                _config.Initialized = true;
                _config.AutoStart = true;
            }
            ConfigStore.SetAutoStart(_config.AutoStart, Application.ExecutablePath);
            ConfigStore.Save(_config);

            InitializeWindow();
            BuildUi();
            SetupWatcher();
            SetupTray();
            RefreshGameList();
            SelectInitialGame();
            UpdateWatcherUi();
            ConfigStore.Log("Приложение запущено");

            if (added > 0) SetLastEvent("Добавлено игр из Steam: " + added);
            else SetLastEvent("Наблюдатель запущен — профили загружены");

            _statusTimer = new Timer();
            _statusTimer.Interval = 1000;
            _statusTimer.Tick += StatusTimerTick;
            _statusTimer.Start();

            if (_minimizedStart)
                Shown += delegate { BeginInvoke(new Action(HideToTray)); };
        }

        private void InitializeWindow()
        {
            Text = "Game Resolution Manager";
            ClientSize = new Size(1160, 780);
            MinimumSize = new Size(1060, 700);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            AutoScaleMode = AutoScaleMode.Dpi;
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { Icon = SystemIcons.Application; }
            FormClosing += MainFormClosing;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(Handle, 20, ref dark, 4);
                int caption = ColorTranslator.ToWin32(Color.FromArgb(16, 19, 27));
                DwmSetWindowAttribute(Handle, 35, ref caption, 4);
                int border = ColorTranslator.ToWin32(Color.FromArgb(35, 42, 58));
                DwmSetWindowAttribute(Handle, 34, ref border, 4);
            }
            catch { }
        }

        private void BuildUi()
        {
            _root = new TableLayoutPanel();
            _root.Dock = DockStyle.Fill;
            _root.BackColor = Theme.Bg;
            _root.ColumnCount = 2;
            _root.RowCount = 3;
            _root.Margin = new Padding(0);
            _root.Padding = new Padding(0);
            _root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));
            _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
            _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            Controls.Add(_root);

            BuildHeader();
            BuildSidebar();
            BuildStatusBar();
            BuildContent();

            _root.Controls.Add(_header, 0, 0);
            _root.SetColumnSpan(_header, 2);
            _root.Controls.Add(_sidebar, 0, 1);
            _root.Controls.Add(_content, 1, 1);
            _root.Controls.Add(_statusPanel, 0, 2);
            _root.SetColumnSpan(_statusPanel, 2);
        }

        private void BuildHeader()
        {
            _header = new Panel();
            _header.Dock = DockStyle.Fill;
            _header.BackColor = Theme.Bg;

            _lblTitle = Theme.MakeLabel("Game Resolution Manager", Theme.Title, Theme.Text);
            _lblTitle.Location = new Point(24, 14);
            _header.Controls.Add(_lblTitle);

            _lblSubtitle = Theme.MakeLabel("Автопереключение разрешения для игр", Theme.BodySmall, Theme.Muted);
            _lblSubtitle.Location = new Point(26, 46);
            _header.Controls.Add(_lblSubtitle);

            _lblCurrentMode = Theme.MakeLabel("Сейчас: —", Theme.BodyMedium, Theme.Text);
            _lblCurrentMode.AutoSize = false;
            _lblCurrentMode.TextAlign = ContentAlignment.MiddleRight;
            _header.Controls.Add(_lblCurrentMode);

            _lblWatcherStatus = Theme.MakeLabel("Наблюдатель включён", Theme.BodySmall, Theme.Muted);
            _lblWatcherStatus.AutoSize = false;
            _lblWatcherStatus.TextAlign = ContentAlignment.MiddleRight;
            _header.Controls.Add(_lblWatcherStatus);

            _headerDot = new Panel();
            _headerDot.Size = new Size(8, 8);
            _headerDot.BackColor = Theme.Green;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(0, 0, 8, 8);
                _headerDot.Region = new Region(path);
            }
            _header.Controls.Add(_headerDot);

            _toggleWatcher = new ToggleSwitch();
            _toggleWatcher.Size = new Size(46, 24);
            _header.Controls.Add(_toggleWatcher);

            _header.Resize += delegate { LayoutHeader(); };
            LayoutHeader();
        }

        private void LayoutHeader()
        {
            int right = _header.ClientSize.Width - 24;
            _lblCurrentMode.Location = new Point(right - 460, 16);
            _lblCurrentMode.Size = new Size(460, 24);
            _lblWatcherStatus.Location = new Point(right - 280, 49);
            _lblWatcherStatus.Size = new Size(220, 20);
            _headerDot.Location = new Point(right - 308, 55);
            _toggleWatcher.Location = new Point(right - 46, 47);
        }

        private void BuildSidebar()
        {
            _sidebar = new Panel();
            _sidebar.Dock = DockStyle.Fill;
            _sidebar.BackColor = Theme.Sidebar;

            _lblGamesCaption = Theme.MakeLabel("ИГРЫ", Theme.Section, Theme.MutedDark);
            _lblGamesCaption.Location = new Point(18, 18);
            _sidebar.Controls.Add(_lblGamesCaption);

            _gameList = new ListBox();
            _gameList.DrawMode = DrawMode.OwnerDrawFixed;
            _gameList.ItemHeight = 68;
            _gameList.BorderStyle = BorderStyle.None;
            _gameList.BackColor = Theme.Sidebar;
            _gameList.ForeColor = Theme.Text;
            _gameList.Font = Theme.Body;
            _gameList.IntegralHeight = false;
            _gameList.SelectedIndexChanged += GameListSelected;
            _gameList.DrawItem += GameListDrawItem;
            _gameList.MouseMove += GameListMouseMove;
            _gameList.MouseLeave += delegate { if (_hoverIndex != -1) { _hoverIndex = -1; _gameList.Invalidate(); } };
            _sidebar.Controls.Add(_gameList);

            _lblEmptyList = Theme.MakeLabel("Игр пока нет.\r\nДобавьте игру кнопкой ниже.", Theme.Body, Theme.Muted);
            _lblEmptyList.AutoSize = false;
            _lblEmptyList.TextAlign = ContentAlignment.MiddleCenter;
            _lblEmptyList.Visible = false;
            _sidebar.Controls.Add(_lblEmptyList);

            _btnAddGame = new RoundedButton();
            _btnAddGame.Text = "+   Добавить игру";
            _btnAddGame.AccentStyle = true;
            _btnAddGame.Font = Theme.BodyMedium;
            _btnAddGame.Click += AddGameClick;
            _sidebar.Controls.Add(_btnAddGame);

            _btnRescan = new RoundedButton();
            _btnRescan.Text = "Обновить список Steam";
            _btnRescan.Font = Theme.BodySmall;
            _btnRescan.Click += RescanSteamClick;
            _sidebar.Controls.Add(_btnRescan);

            _sidebar.Resize += delegate { LayoutSidebar(); };
            LayoutSidebar();
        }

        private void LayoutSidebar()
        {
            int width = _sidebar.ClientSize.Width;
            int height = _sidebar.ClientSize.Height;
            _gameList.Bounds = new Rectangle(8, 44, width - 16, Math.Max(40, height - 134));
            _lblEmptyList.Bounds = _gameList.Bounds;
            _btnAddGame.Bounds = new Rectangle(14, height - 82, width - 28, 36);
            _btnRescan.Bounds = new Rectangle(14, height - 40, width - 28, 30);
        }

        private Panel _statusPanel;

        private void BuildStatusBar()
        {
            _statusPanel = new Panel();
            _statusPanel.Dock = DockStyle.Fill;
            _statusPanel.BackColor = Color.FromArgb(14, 17, 24);

            _footerDot = new Panel();
            _footerDot.Size = new Size(7, 7);
            _footerDot.BackColor = Theme.Green;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(0, 0, 7, 7);
                _footerDot.Region = new Region(path);
            }
            _footerDot.Location = new Point(18, 18);
            _statusPanel.Controls.Add(_footerDot);

            _lblFooterState = Theme.MakeLabel("Наблюдатель работает", Theme.BodySmall, Theme.Muted);
            _lblFooterState.Location = new Point(32, 12);
            _statusPanel.Controls.Add(_lblFooterState);

            _lblLastEvent = Theme.MakeLabel("", Theme.BodySmall, Theme.MutedDark);
            _lblLastEvent.AutoSize = false;
            _lblLastEvent.TextAlign = ContentAlignment.MiddleLeft;
            _lblLastEvent.Location = new Point(200, 11);
            _lblLastEvent.Size = new Size(500, 20);
            _statusPanel.Controls.Add(_lblLastEvent);

            _lblFooterCurrent = Theme.MakeLabel("Сейчас: —", Theme.BodySmall, Theme.Muted);
            _lblFooterCurrent.AutoSize = false;
            _lblFooterCurrent.TextAlign = ContentAlignment.MiddleRight;
            _statusPanel.Controls.Add(_lblFooterCurrent);

            _statusPanel.Resize += delegate
            {
                _lblFooterCurrent.Location = new Point(_statusPanel.ClientSize.Width - 284, 11);
                _lblFooterCurrent.Size = new Size(260, 20);
                _lblLastEvent.Width = Math.Max(100, _statusPanel.ClientSize.Width - 500);
            };
        }

        private void BuildContent()
        {
            _content = new Panel();
            _content.Dock = DockStyle.Fill;
            _content.BackColor = Theme.Bg;
            _content.AutoScroll = true;
            _content.Padding = new Padding(26, 14, 26, 14);
            _content.Resize += delegate { LayoutContent(); };

            BuildEmptyState();
            BuildDetails();
        }

        private void BuildEmptyState()
        {
            _emptyState = new Panel();
            _emptyState.Dock = DockStyle.Fill;
            _emptyState.BackColor = Theme.Bg;
            _emptyState.Visible = false;

            Label icon = Theme.MakeLabel("▣", new Font("Segoe UI", 42f, FontStyle.Regular), Color.FromArgb(45, 53, 72));
            icon.AutoSize = false;
            icon.TextAlign = ContentAlignment.MiddleCenter;
            icon.Size = new Size(120, 80);
            _emptyState.Controls.Add(icon);

            Label title = Theme.MakeLabel("Выберите игру", Theme.GameTitle, Theme.Text);
            title.AutoSize = false;
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.Size = new Size(420, 38);
            _emptyState.Controls.Add(title);

            Label hint = Theme.MakeLabel("Слева — список найденных игр. Для каждой можно задать своё разрешение и частоту.", Theme.Body, Theme.Muted);
            hint.AutoSize = false;
            hint.TextAlign = ContentAlignment.MiddleCenter;
            hint.Size = new Size(540, 26);
            _emptyState.Controls.Add(hint);

            _emptyState.Resize += delegate
            {
                int cx = _emptyState.ClientSize.Width / 2;
                int cy = _emptyState.ClientSize.Height / 2;
                icon.Location = new Point(cx - 60, cy - 130);
                title.Location = new Point(cx - 210, cy - 40);
                hint.Location = new Point(cx - 270, cy + 6);
            };

            _content.Controls.Add(_emptyState);
        }

        private void SetupWatcher()
        {
            _watcher = new GameWatcher(_config, _display);
            _watcher.Activity += delegate(string message) { SetLastEvent(message); UpdateWatcherUi(); };
            _watcher.StateChanged += delegate { UpdateWatcherUi(); };
            _watcher.Recover();
            _watcher.Enabled = _config.WatcherEnabled;
            _watcher.Start();
        }

        private void SetupTray()
        {
            _trayMenu = new ContextMenuStrip();
            ToolStripMenuItem open = new ToolStripMenuItem("Открыть");
            open.Click += delegate { ShowFromTray(); };
            _trayMenu.Items.Add(open);

            _trayToggle = new ToolStripMenuItem("Наблюдатель включён");
            _trayToggle.Click += delegate
            {
                _config.WatcherEnabled = !_config.WatcherEnabled;
                _watcher.Enabled = _config.WatcherEnabled;
                if (_config.WatcherEnabled) _watcher.Start();
                ConfigStore.Save(_config);
                UpdateWatcherUi();
            };
            _trayMenu.Items.Add(_trayToggle);
            _trayMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exit = new ToolStripMenuItem("Выход");
            exit.Click += delegate { _reallyExit = true; Close(); };
            _trayMenu.Items.Add(exit);

            _tray = new NotifyIcon();
            _tray.Icon = Icon ?? SystemIcons.Application;
            _tray.Text = "Game Resolution Manager";
            _tray.Visible = true;
            _tray.ContextMenuStrip = _trayMenu;
            _tray.DoubleClick += delegate { ShowFromTray(); };
        }

        private void GameListSelected(object sender, EventArgs e)
        {
            if (_loadingUi) return;
            GameProfile game = _gameList.SelectedItem as GameProfile;
            SelectGame(game);
        }

        private void SelectInitialGame()
        {
            if (_config.Games.Count == 0)
            {
                SelectGame(null);
                return;
            }
            GameProfile game = _config.Games.Find(delegate(GameProfile g) { return g.Id == _config.SelectedGameId; });
            if (game == null) game = _config.Games[0];
            int index = _gameList.Items.IndexOf(game);
            _loadingUi = true;
            _gameList.SelectedIndex = index;
            _loadingUi = false;
            SelectGame(game);
        }

        private void RefreshGameList()
        {
            string selectedId = _selected != null ? _selected.Id : _config.SelectedGameId;
            _config.Games.Sort(delegate(GameProfile a, GameProfile b)
            {
                return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            });

            _loadingUi = true;
            _gameList.BeginUpdate();
            _gameList.Items.Clear();
            foreach (GameProfile game in _config.Games) _gameList.Items.Add(game);
            _gameList.EndUpdate();

            int index = -1;
            for (int i = 0; i < _gameList.Items.Count; i++)
            {
                GameProfile game = _gameList.Items[i] as GameProfile;
                if (game != null && game.Id == selectedId) { index = i; break; }
            }
            if (index >= 0) _gameList.SelectedIndex = index;
            _loadingUi = false;

            _lblGamesCaption.Text = "ИГРЫ  ·  " + _config.Games.Count;
            _lblEmptyList.Visible = _config.Games.Count == 0;
            if (_config.Games.Count == 0) SelectGame(null);
            _gameList.Invalidate();
        }

        private void SelectGame(GameProfile game)
        {
            if (_selected != null && game != null && _selected.Id != game.Id)
                RestoreManualMode();
            _selected = game;
            _config.SelectedGameId = game != null ? game.Id : "";
            ConfigStore.Save(_config);

            _detail.Visible = game != null;
            _emptyState.Visible = game == null;
            if (game != null) PopulateDetails(game);
            _gameList.Invalidate();
        }

        private void GameListDrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _gameList.Items.Count) return;
            GameProfile game = _gameList.Items[e.Index] as GameProfile;
            if (game == null) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            bool hover = e.Index == _hoverIndex;

            using (SolidBrush bg = new SolidBrush(Theme.Sidebar)) g.FillRectangle(bg, e.Bounds);

            Rectangle card = new Rectangle(e.Bounds.X + 6, e.Bounds.Y + 3, e.Bounds.Width - 12, e.Bounds.Height - 6);
            if (selected || hover)
            {
                Color fill = selected ? Color.FromArgb(35, 29, 56) : Color.FromArgb(24, 28, 40);
                using (GraphicsPath path = Theme.RoundRect(card, 10))
                using (SolidBrush brush = new SolidBrush(fill)) g.FillPath(brush, path);
            }
            if (selected)
            {
                Rectangle bar = new Rectangle(card.X, card.Y + 12, 3, card.Height - 24);
                using (SolidBrush brush = new SolidBrush(Theme.Accent)) g.FillRectangle(brush, bar);
            }

            Rectangle iconRect = new Rectangle(e.Bounds.X + 16, e.Bounds.Y + 15, 38, 38);
            Image icon = GetGameIcon(game);
            if (icon != null)
            {
                g.DrawImage(icon, iconRect);
            }
            else
            {
                using (GraphicsPath path = Theme.RoundRect(iconRect, 9))
                using (SolidBrush brush = new SolidBrush(Theme.AccentDark)) g.FillPath(brush, path);
                string letter = string.IsNullOrEmpty(game.Name) ? "?" : game.Name.Substring(0, 1).ToUpperInvariant();
                TextRenderer.DrawText(g, letter, new Font("Segoe UI", 14f, FontStyle.Bold), iconRect,
                    Theme.Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            Color nameColor = selected ? Color.White : Theme.Text;
            TextRenderer.DrawText(g, game.Name, Theme.Semibold,
                new Rectangle(e.Bounds.X + 64, e.Bounds.Y + 11, e.Bounds.Width - 100, 21),
                nameColor, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);

            Color targetColor = game.HasTarget ? Theme.Muted : Theme.MutedDark;
            TextRenderer.DrawText(g, game.TargetText, Theme.BodySmall,
                new Rectangle(e.Bounds.X + 64, e.Bounds.Y + 33, e.Bounds.Width - 100, 18),
                targetColor, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);

            Color dot = game.Enabled ? Theme.Green : Theme.MutedDark;
            using (SolidBrush brush = new SolidBrush(dot))
                g.FillEllipse(brush, e.Bounds.Right - 24, e.Bounds.Y + 30, 7, 7);
        }

        private void GameListMouseMove(object sender, MouseEventArgs e)
        {
            int index = _gameList.IndexFromPoint(e.Location);
            if (index != _hoverIndex)
            {
                _hoverIndex = index;
                _gameList.Invalidate();
            }
        }

        private Image GetGameIcon(GameProfile game)
        {
            if (game == null || string.IsNullOrEmpty(game.ExecutablePath) || !File.Exists(game.ExecutablePath)) return null;
            Image image;
            if (_iconCache.TryGetValue(game.ExecutablePath, out image)) return image;
            try
            {
                using (Icon icon = Icon.ExtractAssociatedIcon(game.ExecutablePath))
                {
                    if (icon != null)
                    {
                        image = icon.ToBitmap();
                        _iconCache[game.ExecutablePath] = image;
                        return image;
                    }
                }
            }
            catch { }
            return null;
        }

        private void StatusTimerTick(object sender, EventArgs e)
        {
            DisplayMode current = null;
            string device = _selected != null && !string.IsNullOrEmpty(_selected.MonitorDevice)
                ? _selected.MonitorDevice : _display.GetPrimaryDevice();
            current = _display.GetCurrent(device);
            if (current == null) current = _display.GetCurrent(_display.GetPrimaryDevice());
            string text = current != null
                ? string.Format("Сейчас: {0} × {1}  ·  {2} Гц", current.Width, current.Height, current.Refresh)
                : "Сейчас: —";
            _lblCurrentMode.Text = text;
            _lblFooterCurrent.Text = text;
            UpdateWatcherUi();
        }

        private void UpdateWatcherUi()
        {
            if (_watcher == null || _toggleWatcher == null) return;
            bool active = _config.WatcherEnabled;
            _loadingUi = true;
            _toggleWatcher.Checked = active;
            _loadingUi = false;

            string status;
            Color color;
            if (!active)
            {
                status = "Наблюдатель на паузе";
                color = Theme.Amber;
            }
            else if (_watcher.ActiveProfile != null)
            {
                status = "Активно: " + _watcher.ActiveProfile.Name;
                color = Theme.Accent;
            }
            else
            {
                status = "Наблюдатель включён";
                color = Theme.Green;
            }
            _lblWatcherStatus.Text = status;
            _headerDot.BackColor = color;
            _footerDot.BackColor = color;
            _lblFooterState.Text = active ? "Наблюдатель работает" : "Наблюдатель на паузе";
            if (_trayToggle != null)
            {
                _trayToggle.Checked = active;
                _trayToggle.Text = active ? "Наблюдатель включён" : "Наблюдатель выключен";
            }
        }

        private void WatcherToggleChanged(object sender, EventArgs e)
        {
            if (_loadingUi || _watcher == null) return;
            _config.WatcherEnabled = _toggleWatcher.Checked;
            _watcher.Enabled = _config.WatcherEnabled;
            if (_config.WatcherEnabled) _watcher.Start();
            ConfigStore.Save(_config);
            UpdateWatcherUi();
        }

        private void SetLastEvent(string message)
        {
            if (_lblLastEvent != null)
            {
                _lblLastEvent.Text = message;
                _lblLastEvent.ForeColor = Theme.Muted;
            }
        }

        private void HideToTray()
        {
            if (_tray != null && !_config.TrayHintShown)
            {
                _config.TrayHintShown = true;
                ConfigStore.Save(_config);
                try { _tray.ShowBalloonTip(2500, "Game Resolution Manager", "Приложение свёрнуто в трей и продолжает следить за играми.", ToolTipIcon.Info); }
                catch { }
            }
            ShowInTaskbar = false;
            Hide();
        }

        private void ShowFromTray()
        {
            ShowInTaskbar = true;
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        private void MainFormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.WindowsShutDown || e.CloseReason == CloseReason.TaskManagerClosing)
                _reallyExit = true;

            if (!_reallyExit)
            {
                e.Cancel = true;
                HideToTray();
                return;
            }

            _statusTimer.Stop();
            if (_watcher != null) _watcher.Stop();
            RestoreManualMode();
            ConfigStore.Save(_config);
            if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
            foreach (Image image in _iconCache.Values) image.Dispose();
            _iconCache.Clear();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _statusTimer != null) _statusTimer.Dispose();
            base.Dispose(disposing);
        }
    }
}
