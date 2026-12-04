using System;
using System.Collections.Generic;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using unlockfps_nc.Utility;

namespace unlockfps_nc.Service
{
    public enum IpcStatus
    {
        None = 0,
        Error,
        Ready
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    public struct IpcData
    {
        public IpcStatus Status;
        public int Framerate;
        public bool PowerSave;
        public bool UseMobileUI;
    }

    public class IpcService(ConfigService configService) : IDisposable
    {
        private MemoryMappedFile? _sharedMemory = null;
        private MemoryMappedViewAccessor? _sharedMemoryAccessor = null;
        private string _stubPath = string.Empty;
        private ModuleGuard _stubModule = IntPtr.Zero;
        private IntPtr _wndHook = IntPtr.Zero;

        public bool Start(int processId)
        {
            _sharedMemory ??= MemoryMappedFile.CreateOrOpen(@"Global\2DE95FDC-6AB7-4593-BFE6-760DD4AB422B", 4096, MemoryMappedFileAccess.ReadWrite);
            _sharedMemoryAccessor ??= _sharedMemory.CreateViewAccessor();
            if (_sharedMemoryAccessor == null) {
                MessageBox.Show(L10n.T("Failed to create shared memory.", "创建共享内存失败。"), L10n.T("Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            Update();

            _sharedMemoryAccessor.Read(0, out IpcData ipcData);
            if (ipcData.Status == IpcStatus.Ready)
                return true;
            if (ipcData.Status == IpcStatus.Error)
                return false;

            _stubPath = GetUnlockerStubPath();
            _stubModule = Native.LoadLibrary(_stubPath);
            if (_stubModule == IntPtr.Zero)
            {
                string errorMessage = L10n.T(
                    $"Failed to load stub module: {Marshal.GetLastWin32Error()}{Environment.NewLine}{Marshal.GetLastPInvokeErrorMessage()}",
                    $"加载 stub 模块失败: {Marshal.GetLastWin32Error()}{Environment.NewLine}{Marshal.GetLastPInvokeErrorMessage()}");
                MessageBox.Show(errorMessage, L10n.T("Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            var stubWndProc = Native.GetProcAddress(_stubModule, "WndProc");
            var targetWindow = ProcessUtils.GetWindowFromProcessId(processId);
            var threadId = Native.GetWindowThreadProcessId(targetWindow, out uint _);

            _wndHook = Native.SetWindowsHookEx(3, stubWndProc, _stubModule, threadId);
            if (_wndHook == IntPtr.Zero)
            {
                string errorMessage = L10n.T(
                    $"Failed to set window hook: {Marshal.GetLastWin32Error()}{Environment.NewLine}{Marshal.GetLastPInvokeErrorMessage()}",
                    $"设置窗口钩子失败: {Marshal.GetLastWin32Error()}{Environment.NewLine}{Marshal.GetLastPInvokeErrorMessage()}");
                MessageBox.Show(errorMessage, L10n.T("Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            if (!Native.PostThreadMessage(threadId, 0, IntPtr.Zero, IntPtr.Zero))
            {
                string errorMessage = L10n.T(
                    $"Failed to post thread message: {Marshal.GetLastWin32Error()}{Environment.NewLine}{Marshal.GetLastPInvokeErrorMessage()}",
                    $"发送线程消息失败: {Marshal.GetLastWin32Error()}{Environment.NewLine}{Marshal.GetLastPInvokeErrorMessage()}");
                MessageBox.Show(errorMessage, L10n.T("Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            int retryCount = 0;
            while (true) {
                _sharedMemoryAccessor.Read(0, out ipcData);

                if (ipcData.Status == IpcStatus.Ready)
                    break;

                if (ipcData.Status == IpcStatus.Error)
                    return false;

                if (retryCount >= 20) {
                    MessageBox.Show(L10n.T("Failed to start the unlocker.", "启动解锁器失败。"), L10n.T("Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }

                retryCount++;
                Task.Delay(1000).Wait();
            }

            return true;
        }

        public void OnGameExit()
        {
            var ipcData = new IpcData
            {
                Status = IpcStatus.None,
            };

            _sharedMemoryAccessor?.Write(0, ref ipcData);
        }

        public void Update()
        {
            var ipcData = new IpcData
            {
                Framerate = configService.Config.FPSTarget,
                PowerSave = configService.Config.UsePowerSave,
                UseMobileUI = configService.Config.UseMobileUI,
            };

            _sharedMemoryAccessor?.Write(0, ref ipcData);
        }

        private string GetUnlockerStubPath()
        {
            var assembly = Assembly.GetExecutingAssembly();
            using var stream = assembly.GetManifestResourceStream("unlockfps_nc.Resources.UnlockerStub.dll");

            var filePath = Path.Combine(AppContext.BaseDirectory, "UnlockerStub.dll");

            try {
                using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
                stream.CopyTo(fileStream);
            }
            catch (Exception) { }

            return filePath;
        }

        public void Dispose()
        {
            _sharedMemoryAccessor?.Dispose();
            _sharedMemory?.Dispose();
            _stubModule.Dispose();
        }
    }
}
