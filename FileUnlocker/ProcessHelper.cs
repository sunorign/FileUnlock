using System.Diagnostics;
using System.Text;

namespace FileUnlocker;

public static class ProcessHelper
{
    private static readonly HashSet<string> SystemCriticalProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "svchost.exe",
        "wininit.exe",
        "csrss.exe",
        "winlogon.exe",
        "services.exe",
        "lsass.exe",
        "smss.exe",
        "explorer.exe",
        "System",
        "System Idle Process",
        "Registry",
        "spoolsv.exe",
        "audiodg.exe",
        "conhost.exe",
        "ctfmon.exe",
        "dllhost.exe",
        "SearchIndexer.exe",
        "SearchHost.exe",
        "RuntimeBroker.exe",
        "ShellExperienceHost.exe"
    };

    public static bool TerminateProcess(int processId, out string errorMessage)
    {
        errorMessage = string.Empty;

        try
        {
            using var process = Process.GetProcessById(processId);
            process.Kill();
            process.WaitForExit(5000);
            return true;
        }
        catch (ArgumentException)
        {
            errorMessage = $"进程 {processId} 不存在";
            return false;
        }
        catch (InvalidOperationException)
        {
            errorMessage = $"进程 {processId} 已退出";
            return false;
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            errorMessage = $"终止进程 {processId} 失败：{ex.Message}";
            return false;
        }
        catch (Exception ex)
        {
            errorMessage = $"终止进程 {processId} 时发生未知错误：{ex.Message}";
            return false;
        }
    }

    public static bool IsSystemCriticalProcess(string processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
            return false;

        string name = processName;
        if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            name = name + ".exe";
        }

        return SystemCriticalProcesses.Contains(name) ||
               SystemCriticalProcesses.Contains(processName);
    }

    public static string GetProcessName(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return process.ProcessName;
        }
        catch
        {
            return string.Empty;
        }
    }

    public static Process? GetProcessById(int processId)
    {
        try
        {
            return Process.GetProcessById(processId);
        }
        catch
        {
            return null;
        }
    }
}
