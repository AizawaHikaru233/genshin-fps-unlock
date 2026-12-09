using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using unlockfps_nc.Service;
using unlockfps_nc.Utility;

namespace unlockfps_nc
{
    internal static class Program
    {
        private static readonly string MutexName = "286B345F-A2EB-4FF3-83E9-2DD83B87694A";
        private static readonly string EventName = "B2ABB8F2-E6B2-4E31-8A11-15F969ADF755";
        public static IServiceProvider ServiceProvider { get; private set; }
        public static int Version => 3602;

        /// <summary>Version as it is shown to the user (3.6.0 for 3600), see <see cref="FormatVersion"/>.</summary>
        public static string VersionText => FormatVersion(Version);

        /// <summary>Converts the packed version number (3.6.0 -> 3600) back to "3.6.0".</summary>
        public static string FormatVersion(int versionNumber)
        {
            string version = versionNumber.ToString();
            string major = version[0].ToString();
            string minor = version[1].ToString();
            string build = int.Parse(version.Substring(2)).ToString();
            string originalBuild = version.Substring(2);
            if (originalBuild.Length > 1 && !originalBuild.EndsWith("0"))
                build = originalBuild;

            return $"{major}.{minor}.{build}";
        }

        /// <summary>
        /// 把未处理异常写进 crash.log。这作的「闪退」反馈此前什么都不留，没法定位；
        /// 有了它至少能拿到异常类型和堆栈。
        /// </summary>
        private static void InstallCrashLogging()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, e) => WriteCrashLog(e.Exception, "UI");
            AppDomain.CurrentDomain.UnhandledException += (_, e) => WriteCrashLog(e.ExceptionObject as Exception, "AppDomain");
        }

        private static void WriteCrashLog(Exception? ex, string source)
        {
            try {
                string path;
                try {
                    path = Path.Combine(AppContext.BaseDirectory, "crash.log");
                    using (new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite)) { }
                }
                catch {
                    path = Path.Combine(Path.GetTempPath(), "unlockfps_nc.crash.log");
                }

                var text = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {source} v{VersionText}{Environment.NewLine}{ex}";
                File.AppendAllText(path, text + Environment.NewLine + Environment.NewLine);
            }
            catch {
                // 记录本身失败时不能再抛
            }
        }
        [STAThread]
        static void Main()
        {
            // 「闪退」类反馈里最需要的是留个现场
            InstallCrashLogging();

            if (File.Exists("YuanShen.exe") || File.Exists("GenshinImpact.exe"))
            {
                MessageBox.Show(
                    L10n.T("Do not place the unlocker in the game folder.", "请不要将解锁器放在游戏目录中。"),
                    L10n.T("Error", "错误"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using var mutex = new Mutex(true, MutexName, out var isFirst);

            if (!isFirst) {
                // second instance
                try {
                    using var evt = EventWaitHandle.OpenExisting(EventName);
                    evt.Set();
                }
                catch { }
                return;
            }

            using var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);
            _ = Task.Run(() => {
                while (showEvent.WaitOne()) {

                    var form = Application.OpenForms
                        .OfType<MainForm>()
                        .FirstOrDefault();

                    if (form is { IsHandleCreated: true }) {
                        form.RestoreFromTray();
                    }

                }
            });

            if (!IsAdministrator()) {
                try {
                    ProcessStartInfo processInfo = new ProcessStartInfo
                    {
                        FileName = Application.ExecutablePath,
                        UseShellExecute = true,
                        Verb = "runas"
                    };
                    Process.Start(processInfo);
                }
                catch {
                    // ignored
                }

                return;
            }

            var services = new ServiceCollection();
            services.AddTransient<MainForm>();
            services.AddTransient<SettingsForm>();
            services.AddTransient<SetupForm>();
            services.AddSingleton<ConfigService>();
            services.AddSingleton<ProcessService>();
            services.AddSingleton<IpcService>();

            ServiceProvider = services.BuildServiceProvider();

            ApplicationConfiguration.Initialize();
            Application.Run(ServiceProvider.GetRequiredService<MainForm>());
        }

        static bool IsAdministrator()
        {
            using WindowsIdentity identity = WindowsIdentity.GetCurrent();
            WindowsPrincipal principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }

    }
}