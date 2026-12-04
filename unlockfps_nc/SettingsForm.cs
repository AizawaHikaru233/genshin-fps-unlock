using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using unlockfps_nc.Model;
using unlockfps_nc.Service;

namespace unlockfps_nc
{
    public partial class SettingsForm : Form
    {
        private readonly ConfigService _configService;
        private readonly Config _config;
        private bool _isUpdatingLanguage;

        public SettingsForm(ConfigService configService)
        {
            InitializeComponent();
            _configService = configService;
            _config = _configService.Config;

            SetupBindings();
            ApplyLocalization();

#if RELEASEMIN
            TabCtrlSettings.Controls.Remove(TabDlls);
#endif
        }

        private void SetupBindings()
        {
            // General
            CBStartMinimized.DataBindings.Add("Checked", _config, "StartMinimized", true, DataSourceUpdateMode.OnPropertyChanged);
            CBAutoClose.DataBindings.Add("Checked", _config, "AutoClose", true, DataSourceUpdateMode.OnPropertyChanged);
            CBPowerSave.DataBindings.Add("Checked", _config, "UsePowerSave", true, DataSourceUpdateMode.OnPropertyChanged);
            CBHdr.DataBindings.Add("Checked", _config, "UseHDR", true, DataSourceUpdateMode.OnPropertyChanged);
            ComboPriority.DataBindings.Add("SelectedIndex", _config, "Priority", true, DataSourceUpdateMode.OnPropertyChanged);
            
            // Launch Options
            CBPopup.DataBindings.Add("Checked", _config, "PopupWindow", true, DataSourceUpdateMode.OnPropertyChanged);
            CBFullscreen.DataBindings.Add("Checked", _config, "Fullscreen", true, DataSourceUpdateMode.OnPropertyChanged);
            CBCustomRes.DataBindings.Add("Checked", _config, "UseCustomRes", true, DataSourceUpdateMode.OnPropertyChanged);
            CBUseMobileUI.DataBindings.Add("Checked", _config, "UseMobileUI", true, DataSourceUpdateMode.OnPropertyChanged);
            CBFpsClamp.DataBindings.Add("Checked", _config, "FpsClamp", true, DataSourceUpdateMode.OnPropertyChanged);
            InputResX.DataBindings.Add("Value", _config, "CustomResX", true, DataSourceUpdateMode.OnPropertyChanged);
            InputResY.DataBindings.Add("Value", _config, "CustomResY", true, DataSourceUpdateMode.OnPropertyChanged);
            ComboFullscreenMode.DataBindings.Add("SelectedIndex", _config, "IsExclusiveFullscreen", true, DataSourceUpdateMode.OnPropertyChanged);
            InputMonitorNum.DataBindings.Add("Value", _config, "MonitorNum", true, DataSourceUpdateMode.OnPropertyChanged);

#if !RELEASEMIN
            // DLLs            
            RefreshDllList();
            CBSuspendLoad.DataBindings.Add("Checked", _config, "SuspendLoad", true, DataSourceUpdateMode.OnPropertyChanged);
#endif
        }

        private void ApplyLocalization()
        {
            _isUpdatingLanguage = true;
            try
            {
                Text = L10n.T("Settings", "设置");
                LabelAutoSave.Text = L10n.T("All settings will be saved automatically", "所有设置将自动保存");
                TabGeneral.Text = L10n.T("General", "常规");
                TabLaunchOptions.Text = L10n.T("Launch Options", "启动选项");
                TabDlls.Text = L10n.T("DLLs", "DLL 注入");

                CBStartMinimized.Text = L10n.T("Start Minimized (Unlocker)", "启动时最小化（解锁器）");
                ToolTipSettings.SetToolTip(CBStartMinimized, L10n.T("Unlocker will minimized to tray on startup", "解锁器启动时将最小化到托盘"));

                CBAutoClose.Text = L10n.T("Auto Close", "自动关闭");
                ToolTipSettings.SetToolTip(CBAutoClose, L10n.T("Unlocker will exit upon game closing", "游戏关闭时自动退出解锁器"));

                CBPowerSave.Text = L10n.T("Power Saving", "省电模式");
                ToolTipSettings.SetToolTip(CBPowerSave, L10n.T("Sets fps to 10 upon losing focus (e.g. tabbing out of game)", "游戏失去焦点（如切出窗口）时将帧率降至 10"));

                CBHdr.Text = L10n.T("Enable HDR", "启用 HDR");

                LabelPriority.Text = L10n.T("Game Process Priority", "游戏进程优先级");
                UpdateComboItemsPreserveSelection(ComboPriority, new[]
                {
                    L10n.T("Realtime", "实时"),
                    L10n.T("High", "高"),
                    L10n.T("Above Normal", "高于正常"),
                    L10n.T("Normal", "正常"),
                    L10n.T("Below Normal", "低于正常"),
                    L10n.T("Low", "低")
                });

                LabelLanguage.Text = L10n.T("Language", "语言");
                ComboLanguage.Items[0] = L10n.T("Follow System", "跟随系统");
                ComboLanguage.SelectedIndex = L10n.ToIndex(_config.Language);

                CBPopup.Text = L10n.T("Borderless Window", "无边框窗口");
                CBFullscreen.Text = L10n.T("Fullscreen", "全屏");
                CBCustomRes.Text = L10n.T("Custom Resolution", "自定义分辨率");
                CBUseMobileUI.Text = L10n.T("Use Mobile UI", "使用移动端界面");
                CBFpsClamp.Text = L10n.T("Hide Unlocked Frame Rate", "隐藏解锁后的帧率");
                ToolTipSettings.SetToolTip(CBFpsClamp, L10n.T(
                    $"The game is told 60/45/30 fps while the unlocked frame rate still applies{Environment.NewLine}Turn this off to test how detection behaves without it",
                    $"游戏内仍显示 60/45/30 fps，但解锁后的帧率照常生效{Environment.NewLine}关闭此项可测试没有该伪装时的检测表现"));
                LabelCustomRes.Text = L10n.T("Resolution:", "分辨率:");
                LabelWindowMode.Text = L10n.T("Fullscreen Mode:", "全屏模式:");
                UpdateComboItemsPreserveSelection(ComboFullscreenMode, new[]
                {
                    L10n.T("Borderless", "无边框"),
                    L10n.T("Exclusive", "独占全屏")
                });
                LabelMonitor.Text = L10n.T("Monitor:", "显示器:");

                label1.Text = L10n.T("DLLs will be injected in the order of this list", "DLL 将按列表顺序依次注入");
                BtnAddDll.Text = L10n.T("Add", "添加");
                BtnRemoveDll.Text = L10n.T("Remove", "移除");
                CBSuspendLoad.Text = L10n.T("Suspend Load", "挂起加载");
                ToolTipSettings.SetToolTip(CBSuspendLoad, L10n.T(
                    $"This can ensure dll gets loaded before the game starts{Environment.NewLine}It may not work all the times{Environment.NewLine}Uncheck this if the game crashes",
                    $"可确保 DLL 在游戏启动前加载{Environment.NewLine}并非所有情况下都有效{Environment.NewLine}若游戏崩溃请取消勾选"));
                DllAddDialog.Filter = L10n.T("DLL (*.dll)|*.dll|All files (*.*)|*.*", "DLL (*.dll)|*.dll|所有文件 (*.*)|*.*");
            }
            finally
            {
                _isUpdatingLanguage = false;
            }
        }

        private static void UpdateComboItemsPreserveSelection(ComboBox combo, string[] items)
        {
            var idx = combo.SelectedIndex;
            for (int i = 0; i < items.Length && i < combo.Items.Count; i++)
                combo.Items[i] = items[i];
            if (idx >= 0 && combo.SelectedIndex != idx)
                combo.SelectedIndex = idx;
        }

        private void ComboLanguage_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (_isUpdatingLanguage)
                return;

            _config.Language = L10n.FromIndex(ComboLanguage.SelectedIndex);
            L10n.SetLanguage(_config.Language);
            _configService.Save();
            ApplyLocalization();
        }

        private void RefreshDllList()
        {
            _config.DllList = _config.DllList
                .Where(VerifyDll)
                .ToList();

            ListBoxDlls.Items.Clear();
            ListBoxDlls.Items.AddRange(_config.DllList.ToArray());
        }

        private void UpdateControlState()
        {
            if (_config.PopupWindow) // they can't coexist (?) so disable the other
                _config.Fullscreen = false;

            CBPopup.Enabled = !_config.Fullscreen;
            CBFullscreen.Enabled = !_config.PopupWindow;
            InputResX.Enabled = _config.UseCustomRes;
            InputResY.Enabled = _config.UseCustomRes;
            ComboFullscreenMode.Enabled = _config is { Fullscreen: true, PopupWindow: false };
        }

        public void LaunchOptionsChanged(object sender, EventArgs e)
        {
            UpdateControlState();
        }

        private void SettingsForm_Load(object sender, EventArgs e)
        {
            UpdateControlState();
        }

        private void SettingsForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            _configService.Save();
        }

        private void BtnAddDll_Click(object sender, EventArgs e)
        {
            if (DllAddDialog.ShowDialog() != DialogResult.OK)
                return;
            
            var selectedFiles = DllAddDialog.FileNames.ToList();
            selectedFiles = selectedFiles
                .Where(x => VerifyDll(x) || MessageBox.Show(
                    L10n.T($"Invalid File: {Environment.NewLine}{x}{Environment.NewLine}{Environment.NewLine}Only native x64 dlls are supported",
                           $"无效文件：{Environment.NewLine}{x}{Environment.NewLine}{Environment.NewLine}仅支持原生 x64 DLL"),
                    L10n.T("Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Error) != DialogResult.OK)
                .Where(x => !_config.DllList.Contains(x))
                .ToList();

            _config.DllList.AddRange(selectedFiles);
            RefreshDllList();
        }

        private bool VerifyDll(string fullPath)
        {
            if (!File.Exists(fullPath))
                return false;

            using var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read);
            using var peReader = new PEReader(fs);

            if (peReader.HasMetadata)
                return false;

            return peReader.PEHeaders.CoffHeader.Machine == Machine.Amd64;
        }

        private void ListBoxDlls_Format(object sender, ListControlConvertEventArgs e)
        {
            e.Value = Path.GetFileName(e.Value as string);
        }

        private void ListBoxDlls_MouseMove(object sender, MouseEventArgs e)
        {
            var index = ListBoxDlls.IndexFromPoint(e.Location);
            if (index == -1)
                return;

            var toolTipText = _config.DllList[index];
            ToolTipSettings.SetToolTip(ListBoxDlls, toolTipText);
        }

        private void BtnRemoveDll_Click(object sender, EventArgs e)
        {
            var selectedIndex = ListBoxDlls.SelectedIndex;
            if (selectedIndex == -1)
                return;
            
            _config.DllList.RemoveAt(selectedIndex);
            RefreshDllList();
        }
    }
}
