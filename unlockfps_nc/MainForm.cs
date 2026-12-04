using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using unlockfps_nc.Model;
using unlockfps_nc.Service;

namespace unlockfps_nc
{
    public partial class MainForm : Form
    {
        private Point _windowLocation;
        private Size _windowSize;

        private readonly ConfigService _configService;
        private readonly Config _config;
        private readonly ProcessService _processService;

        private bool _notifyOnce = false;

        public MainForm(
            ConfigService configService,
            ProcessService processService)
        {
            InitializeComponent();
            _configService = configService;
            _config = _configService.Config;
            _processService = processService;
            SetupBindings();
            ApplyLocalization();
            L10n.LanguageChanged += OnLanguageChanged;
        }

        private void SettingsMenuItem_Click(object sender, EventArgs e)
        {
            var settingsForm = Program.ServiceProvider.GetRequiredService<SettingsForm>();
            settingsForm.ShowDialog();
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            L10n.LanguageChanged -= OnLanguageChanged;
            _configService.Save();
            _processService.OnFormClosing();
            NotifyIconMain.Visible = false;
        }

        private void OnLanguageChanged()
        {
            if (InvokeRequired) {
                Invoke(ApplyLocalization);
                return;
            }
            ApplyLocalization();
        }

        private void ApplyLocalization()
        {
            var appTitle = L10n.T("Genshin FPS Unlocker", "原神 FPS 解锁器");
            Text = appTitle;
            optionsToolStripMenuItem.Text = L10n.T("Options", "选项");
            SettingsMenuItem.Text = L10n.T("Settings", "设置");
            SetupMenuItem.Text = L10n.T("Setup", "路径设置");
            AboutMenuItem.Text = L10n.T("About", "关于");
            LabelFPS.Text = L10n.T("FPS:", "帧率:");
            CBAutoStart.Text = L10n.T("Start Game Automatically", "自动启动游戏");
            ToolTipMain.SetToolTip(CBAutoStart, L10n.T("This will take effect on subsequent launch", "将在下次启动时生效"));
            BtnStartGame.Text = L10n.T("Start Game", "启动游戏");
            NotifyIconMain.BalloonTipTitle = appTitle;
            NotifyIconMain.BalloonTipText = L10n.T("Minimized to tray", "已最小化到托盘");
            NotifyIconMain.Text = $@"{appTitle} (FPS: {_config.FPSTarget})";
            StartGameMenuItem.Text = L10n.T("Start Game", "启动游戏");
            ExitMenuItem.Text = L10n.T("Exit", "退出");
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            _ = Task.Run(CheckVersion);

            _windowLocation = Location;
            _windowSize = Size;
            if (_config.AutoStart)
                BtnStartGame_Click(null, null);
            else if (_config.StartMinimized)
                WindowState = FormWindowState.Minimized;
        }

        private void SetupBindings()
        {
            InputFPS.DataBindings.Add("Value", _config, "FPSTarget", true, DataSourceUpdateMode.OnPropertyChanged);
            SliderFPS.DataBindings.Add("Value", _config, "FPSTarget", true, DataSourceUpdateMode.OnPropertyChanged);
            CBAutoStart.DataBindings.Add("Checked", _config, "AutoStart", true, DataSourceUpdateMode.OnPropertyChanged);
        }

        private void SetupMenuItem_Click(object sender, EventArgs e)
        {
            ShowSetupForm();
        }

        private void BtnStartGame_Click(object sender, EventArgs e)
        {
            if (!File.Exists(_config.GamePath))
                ShowSetupForm();

            if (_processService.StartGame())
                WindowState = FormWindowState.Minimized;
        }

        private void ShowSetupForm()
        {
            var setupForm = Program.ServiceProvider.GetRequiredService<SetupForm>();
            setupForm.ShowDialog();
        }

        private void ExitMenuItem_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void MainForm_Resize(object sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Minimized)
                NotifyAndHide();
        }

        private void NotifyAndHide()
        {
            if (!_notifyOnce) {
                NotifyIconMain.Visible = true;
                NotifyIconMain.Text = $@"{L10n.T("Genshin FPS Unlocker", "原神 FPS 解锁器")} (FPS: {_config.FPSTarget})";
                NotifyIconMain.ShowBalloonTip(500);
                _notifyOnce = true;
            }

            ShowInTaskbar = false;
            Hide();
        }

        private void NotifyIconMain_DoubleClick(object sender, EventArgs e)
        {
            RestoreFromTray();
        }

        private void AboutMenuItem_Click(object sender, EventArgs e)
        {
            var aboutForm = new AboutForm();
            aboutForm.ShowDialog();
        }

        private void StartGameMenuItem_Click(object sender, EventArgs e)
        {
            BtnStartGame_Click(sender, e);
        }

        public void RestoreFromTray()
        {
            if (InvokeRequired) {
                Invoke(RestoreFromTray);
                return;
            }

            WindowState = FormWindowState.Normal;
            ShowInTaskbar = true;
            TopMost = true;
            Show();
            Activate();
            TopMost = false;
            
            Location = _windowLocation;
            Size = _windowSize;
        }

        async Task CheckVersion()
        {
            // This fork checks its own releases. The upstream endpoint (ys.ex-m.net) reports
            // upstream builds only, and its link opens a release without the fork's changes.
            using var client = new HttpClient();
            try
            {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("unlockfps_nc");
                var response = await client.GetAsync("https://api.github.com/repos/AizawaHikaru233/genshin-fps-unlock/releases/latest");
                response.EnsureSuccessStatusCode();
                var content = await response.Content.ReadAsStringAsync();
                var release = JsonSerializer.Deserialize<VersionInfo>(content);
                var remoteVersion = release?.ToVersionNumber() ?? 0;

                if (remoteVersion <= Program.Version)
                    return;

                var utcNow = DateTimeOffset.UtcNow;
                var lastNotify = DateTimeOffset.FromUnixTimeSeconds(_config.LastVersionNotify);
                if (utcNow - lastNotify < TimeSpan.FromDays(7))
                    return;

                var releaseUrl = string.IsNullOrEmpty(release?.HtmlUrl)
                    ? "https://github.com/AizawaHikaru233/genshin-fps-unlock/releases"
                    : release!.HtmlUrl;

                var message = L10n.T(
                    $"A new version is available!{Environment.NewLine}Current version: {Program.VersionText}{Environment.NewLine}Latest version: {Program.FormatVersion(remoteVersion)}{Environment.NewLine}Would you like to go to the release page?",
                    $"发现新版本！{Environment.NewLine}当前版本: {Program.VersionText}{Environment.NewLine}最新版本: {Program.FormatVersion(remoteVersion)}{Environment.NewLine}是否前往发布页面？");

                var result = MessageBox.Show(message, L10n.T("Genshin FPS Unlocker", "原神 FPS 解锁器"), MessageBoxButtons.YesNo, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1, MessageBoxOptions.DefaultDesktopOnly);

                if (result == DialogResult.Yes)
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = releaseUrl,
                        UseShellExecute = true
                    };
                    Process.Start(psi);
                }
                else
                {
                    _config.LastVersionNotify = utcNow.ToUnixTimeSeconds();
                    _configService.Save();
                }
            }
            catch
            {
                // ignored
            }
        }

    }
}
