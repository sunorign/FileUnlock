using System.Text;

namespace FileUnlocker;

static class Program
{
    /// <summary>
    /// 应用程序日志文件路径
    /// </summary>
    public static string LogFilePath { get; } = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory, "FileUnlocker.log");

    /// <summary>
    /// 写入日志
    /// </summary>
    public static void Log(string message)
    {
        try
        {
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            string line = $"[{timestamp}] {message}{Environment.NewLine}";
            File.AppendAllText(LogFilePath, line, Encoding.UTF8);
        }
        catch
        {
            // 日志写入失败不影响程序运行
        }
    }

    /// <summary>
    /// The main entry point is the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        // 注册全局未处理异常处理
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
        Application.ThreadException += Application_ThreadException;

        Log("========== 程序启动 ==========");
        Log($"操作系统: {Environment.OSVersion}");
        Log($"64位系统: {Environment.Is64BitOperatingSystem}");
        Log($"当前进程是否64位: {Environment.Is64BitProcess}");
        Log($"管理员权限: {IsRunningAsAdmin()}");
        Log($"工作目录: {Environment.CurrentDirectory}");
        Log($"日志文件: {LogFilePath}");

        try
        {
            ApplicationConfiguration.Initialize();
            Log("ApplicationConfiguration 初始化完成");

            Application.Run(new Form1());
            Log("主窗体已关闭，程序正常退出");
        }
        catch (Exception ex)
        {
            Log($"[FATAL] 主线程异常: {ex}");
            MessageBox.Show(
                $"程序发生致命错误：\n\n{ex.Message}\n\n详细信息已写入日志文件：\n{LogFilePath}",
                "致命错误",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private static void Application_ThreadException(object sender, ThreadExceptionEventArgs e)
    {
        Log($"[UI线程异常] {e.Exception}");
        MessageBox.Show(
            $"程序发生错误：\n\n{e.Exception.Message}\n\n详细信息已写入日志文件：\n{LogFilePath}",
            "错误",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }

    private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        Log($"[未处理异常] IsTerminating={e.IsTerminating}, Exception={e.ExceptionObject}");
    }

    private static bool IsRunningAsAdmin()
    {
        try
        {
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }
}
