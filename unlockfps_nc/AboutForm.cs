using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using unlockfps_nc.Service;

namespace unlockfps_nc
{
    public partial class AboutForm : Form
    {
        public AboutForm()
        {
            InitializeComponent();
        }

        private void LinkLabelSource_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            OpenLink("https://github.com/AizawaHikaru233/genshin-fps-unlock");
        }

        private void LinkLabelIssues_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            OpenLink("https://github.com/AizawaHikaru233/genshin-fps-unlock/issues");
        }

        private void OpenLink(string url)
        {
            var psi = new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            };

            Process.Start(psi);
        }

        private void AboutForm_Load(object sender, EventArgs e)
        {
            Text = L10n.T("About", "关于");
            LabelTitle.Text = $"{L10n.T("Genshin FPS Unlocker", "原神 FPS 解锁器")}\r\nv{Program.VersionText}";
            LabelDescription.Text = L10n.T("This program is free and open source", "本程序免费且开源");

            const string sourceUrl = "https://github.com/AizawaHikaru233/genshin-fps-unlock";
            var sourcePrefix = L10n.T("Source: ", "源码: ");
            LinkLabelSource.Text = sourcePrefix + sourceUrl;
            LinkLabelSource.LinkArea = new LinkArea(sourcePrefix.Length, sourceUrl.Length);

            const string issuesUrl = "https://github.com/AizawaHikaru233/genshin-fps-unlock/issues";
            var issuesText = L10n.T(
                $"If you encounter any problems or have a suggestion\r\nGo ahead and submit an issue at\r\n\r\n{issuesUrl}\r\n\r\n",
                $"如果你遇到任何问题或有功能建议\r\n欢迎前往以下地址提交 Issue\r\n\r\n{issuesUrl}\r\n\r\n");
            LinkLabelIssues.Text = issuesText;
            LinkLabelIssues.LinkArea = new LinkArea(issuesText.IndexOf(issuesUrl, StringComparison.Ordinal), issuesUrl.Length);
        }
    }
}
