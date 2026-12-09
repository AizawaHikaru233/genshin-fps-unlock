using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using unlockfps_nc.Model;
using unlockfps_nc.Service;
using unlockfps_nc.Utility;

namespace unlockfps_nc
{
    public partial class SetupForm : Form
    {
        private CancellationTokenSource _cts;

        private readonly ConfigService _configService;
        private readonly Config _config;

        public SetupForm(ConfigService configService)
        {
            InitializeComponent();
            _configService = configService;
            _config = _configService.Config;
            ApplyLocalization();
        }

        private void ApplyLocalization()
        {
            Text = L10n.T("Setup", "路径设置");
            LabelSelect.Text = L10n.T("Select", "选择");
            LabelHint.Text = L10n.T(
                $"If your game is not listed above, you can either:{Environment.NewLine}1. Open the game now and the unlocker will try to find it's location{Environment.NewLine}2. Use the browse button below",
                $"如果上方未列出你的游戏，你可以：{Environment.NewLine}1. 现在启动游戏，解锁器将自动检测游戏路径{Environment.NewLine}2. 点击下方的浏览按钮手动选择");
            BtnBrowse.Text = L10n.T("Browse", "浏览");
            BtnConfirm.Text = L10n.T("Confirm", "确认");
            BrowseDialog.Filter = L10n.T("Executable Files (*.exe)|YuanShen.exe;GenshinImpact.exe", "可执行文件 (*.exe)|YuanShen.exe;GenshinImpact.exe");
            BrowseDialog.Title = L10n.T("Select YuanShen.exe or GenshinImpact.exe", "选择 YuanShen.exe 或 GenshinImpact.exe");
        }

        private void SetupForm_Load(object sender, EventArgs e)
        {
            _cts = new();
            Task.Run(PollProcess, _cts.Token);

            LabelCurrentPath.Text = L10n.T($"Current Path: {_config.GamePath}", $"当前路径: {_config.GamePath}");
            LabelResult.Text = L10n.T("Searching...", "正在搜索...");
            LabelResult.ForeColor = Color.Orange;
            Task.Run(SearchGamePath, _cts.Token);
        }

        private void SetupForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            _cts.Cancel();
            _configService.Save();
        }

        /// <summary>
        /// 用户可能点完就关掉路径设置，后台任务此时再 Invoke 会抛 ObjectDisposedException /
        /// InvalidOperationException（线程池线程上的未处理异常 = 直接闪退），这里统一兜住。
        /// </summary>
        private bool TryUi(Action action)
        {
            try {
                if (IsDisposed || Disposing || !IsHandleCreated)
                    return false;
                Invoke(action);
                return true;
            }
            catch (ObjectDisposedException) {
                return false;
            }
            catch (InvalidOperationException) {
                return false;
            }
        }

        private async Task PollProcess()
        {
            // System.Diagnostics.Process will throw access denied
            // use native win32 api instead

            while (!_cts.Token.IsCancellationRequested)
            {
                await Task.Delay(1000);
                IntPtr windowHandle = IntPtr.Zero;
                IntPtr processHandle = IntPtr.Zero;
                string processPath = string.Empty;

                Native.EnumWindows((hWnd, lParam) =>
                {
                    const int maxCount = 256;
                    StringBuilder sb = new StringBuilder(maxCount);

                    Native.GetClassName(hWnd, sb, maxCount);
                    if (sb.ToString() == "UnityWndClass")
                    {
                        Native.GetWindowThreadProcessId(hWnd, out var pid);
                        processHandle = Native.OpenProcess(
                            ProcessAccess.QUERY_LIMITED_INFORMATION |
                            ProcessAccess.TERMINATE |
                            StandardAccess.SYNCHRONIZE, false, pid);
                        var foundPath = ProcessUtils.GetProcessPath(processHandle);
                        if (!foundPath.Contains("YuanShen.exe") && !foundPath.Contains("GenshinImpact.exe"))
                            return true;

                        windowHandle = hWnd;
                        processPath = foundPath;
                        return false;
                    }

                    return true;
                }, IntPtr.Zero);

                if (windowHandle == IntPtr.Zero)
                    continue;

                if (IsDisposed || Disposing)
                    return;

                // 只读路径，不动用户的游戏：以前这里会 TerminateProcess，
                // 于是「游戏运行时打开路径设置」会直接把游戏杀掉（看起来就是游戏闪退）
                Native.CloseHandle(processHandle);

                if (string.IsNullOrEmpty(processPath))
                {
                    MessageBox.Show(
                        L10n.T($"Failed to find process path{Environment.NewLine}Please use \"Browse\" instead",
                               $"无法获取进程路径{Environment.NewLine}请点击“浏览”手动选择"),
                        L10n.T("Error", "错误"),
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                MessageBox.Show(
                    L10n.T($"Game Found!{Environment.NewLine}{processPath}", $"已找到游戏！{Environment.NewLine}{processPath}"),
                    L10n.T("Success", "成功"), MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                _config.GamePath = processPath;
                TryUi(Close);
                return;
            }

        }

        private void SearchGamePath()
        {
            using var hypGlobal = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Cognosphere\HYP\1_1\hk4e_global");
            using var hypCn = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\miHoYo\HYP\1_1\hk4e_cn");

            List<string> gamePaths = new();

            var installPathGlobal = hypGlobal?.GetValue("GameInstallPath") as string;
            var installPathCn = hypCn?.GetValue("GameInstallPath") as string;

            if (installPathGlobal != null) {
                var path = Path.Combine(installPathGlobal, "GenshinImpact.exe");
                gamePaths.Add(path.Replace('/', '\\'));
            }

            if (installPathCn != null) {
                var path = Path.Combine(installPathCn, "YuanShen.exe");
                gamePaths.Add(path.Replace('/', '\\'));
            }

            TryUi(() =>
            {
                LabelResult.ForeColor = gamePaths.Count > 0 ? Color.Green : Color.Red;
                LabelResult.Text = L10n.T(
                    $"Found {gamePaths.Count} installation of the game",
                    $"共找到 {gamePaths.Count} 个游戏安装路径");
                ComboResult.Items.AddRange(gamePaths.ToArray());
                if (gamePaths.Count > 0)
                    ComboResult.SelectedIndex = 0;
            });
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            if (BrowseDialog.ShowDialog() != DialogResult.OK)
                return;

            var selectedFile = BrowseDialog.FileName;
            var fileName = Path.GetFileNameWithoutExtension(selectedFile);
            var directory = Path.GetDirectoryName(selectedFile);

            if (fileName != "GenshinImpact" && fileName != "YuanShen")
            {
                MessageBox.Show(
                    L10n.T($"Please select the game exe{Environment.NewLine}GenshinImpact.exe or YuanShen.exe",
                           $"请选择游戏主程序{Environment.NewLine}GenshinImpact.exe 或 YuanShen.exe"),
                    L10n.T("Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var dataDir = Path.Combine(directory, $"{fileName}_Data");
            if (!Directory.Exists(dataDir))
            {
                MessageBox.Show(L10n.T("That's not the right place", "所选目录不是有效的游戏目录"),
                    L10n.T("Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _config.GamePath = selectedFile;
            Close();
        }

        private void BtnConfirm_Click(object sender, EventArgs e)
        {
            var selectedPath = (string)ComboResult.SelectedItem;
            if (string.IsNullOrEmpty(selectedPath))
                return;

            _config.GamePath = selectedPath;
            Close();
        }
    }
}
