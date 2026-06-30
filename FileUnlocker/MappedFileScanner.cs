using System.Diagnostics;
using System.Runtime.InteropServices;

namespace FileUnlocker;

/// <summary>
/// 通过虚拟内存枚举检测 DLL/数据文件内存映射占用（第 3 类占用）。
/// 使用 VirtualQueryEx + NtQueryVirtualMemory(MemoryMappedFilenameInformation) 遍历进程地址空间。
/// </summary>
public static class MappedFileScanner
{
    private static readonly int _currentProcessId = Environment.ProcessId;

    /// <summary>
    /// 扫描所有进程中映射了指定路径文件的进程。
    /// </summary>
    public static List<ProcessHandleInfo> ScanMappedFiles(
        string targetPath,
        CancellationToken cancellationToken = default,
        IProgress<ScanProgress>? progress = null)
    {
        Program.Log($"[MappedScanner] 开始扫描, targetPath='{targetPath}'");
        var result = new List<ProcessHandleInfo>();
        var seenProcessPaths = new HashSet<(int, string)>();

        string normalizedTargetPath = Path.GetFullPath(targetPath)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        bool targetIsDirectory = Directory.Exists(normalizedTargetPath);
        Program.Log($"[MappedScanner] 规范化路径='{normalizedTargetPath}', 是否文件夹={targetIsDirectory}");

        // 复用 FileHandleScanner 的设备路径映射
        FileHandleScanner.EnsureDosDeviceMap();

        // 获取所有进程
        Process[] processes;
        try
        {
            processes = Process.GetProcesses();
        }
        catch (Exception ex)
        {
            Program.Log($"[MappedScanner] 获取进程列表失败: {ex.Message}");
            return result;
        }

        Program.Log($"[MappedScanner] 进程总数={processes.Length}");
        int processed = 0;

        foreach (var process in processes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            int pid = process.Id;
            string procName = process.ProcessName;
            processed++;

            try
            {
                progress?.Report(new ScanProgress
                {
                    Current = processed,
                    Total = processes.Length,
                    CurrentProcessName = procName
                });
            }
            catch { }

            // 跳过自身
            if (pid == _currentProcessId)
            {
                process.Dispose();
                continue;
            }

            // 跳过系统关键进程（无法 OpenProcess 或无意义）
            if (ProcessHelper.IsSystemCriticalProcess(procName))
            {
                process.Dispose();
                continue;
            }

            IntPtr processHandle = IntPtr.Zero;
            try
            {
                processHandle = NativeMethods.OpenProcess(
                    NativeMethods.PROCESS_QUERY_INFORMATION | NativeMethods.PROCESS_VM_READ,
                    false,
                    pid);

                if (processHandle == IntPtr.Zero)
                {
                    process.Dispose();
                    continue;
                }

                ScanProcessMemoryMappings(
                    processHandle,
                    pid,
                    procName,
                    normalizedTargetPath,
                    targetIsDirectory,
                    result,
                    seenProcessPaths);
            }
            catch (Exception ex)
            {
                Program.Log($"[MappedScanner] 扫描进程 {procName}({pid}) 异常: {ex.Message}");
            }
            finally
            {
                if (processHandle != IntPtr.Zero)
                    NativeMethods.CloseHandle(processHandle);
                process.Dispose();
            }
        }

        Program.Log($"[MappedScanner] 扫描结束, 匹配 {result.Count} 个进程");
        return result;
    }

    /// <summary>
    /// 遍历单个进程的虚拟地址空间，查找映射了目标文件的内存区域。
    /// </summary>
    private static void ScanProcessMemoryMappings(
        IntPtr processHandle,
        int processId,
        string processName,
        string normalizedTargetPath,
        bool targetIsDirectory,
        List<ProcessHandleInfo> result,
        HashSet<(int, string)> seenProcessPaths)
    {
        long address = 0;
        long maxAddress = IntPtr.Size == 8 ? 0x7FFFFFFFFFFF : 0x7FFFFFFF;
        int mbiSize = Marshal.SizeOf<NativeMethods.MEMORY_BASIC_INFORMATION>();

        while (address < maxAddress)
        {
            var mbi = new NativeMethods.MEMORY_BASIC_INFORMATION();
            IntPtr returnPtr = NativeMethods.VirtualQueryEx(
                processHandle,
                (IntPtr)address,
                ref mbi,
                (IntPtr)mbiSize);

            if (returnPtr == IntPtr.Zero)
                break;

            // 只查询已提交且为映射类型的内存区域
            if (mbi.State == NativeMethods.MEM_COMMIT &&
                (mbi.Type == NativeMethods.MEM_IMAGE || mbi.Type == NativeMethods.MEM_MAPPED))
            {
                string? mappedPath = GetMappedFileName(processHandle, mbi.BaseAddress);
                if (!string.IsNullOrEmpty(mappedPath))
                {
                    string? dosPath = FileHandleScanner.NormalizeToDosPath(mappedPath);
                    if (!string.IsNullOrEmpty(dosPath) &&
                        FileHandleScanner.IsFileMatch(dosPath, normalizedTargetPath, targetIsDirectory))
                    {
                        string dedupKey = dosPath.ToLowerInvariant();
                        if (!seenProcessPaths.Contains((processId, dedupKey)))
                        {
                            seenProcessPaths.Add((processId, dedupKey));
                            Program.Log($"[MappedScanner] 匹配成功! PID={processId}({processName}), 映射路径='{dosPath}'");

                            var info = new ProcessHandleInfo
                            {
                                ProcessId = processId,
                                ProcessName = processName,
                                ProcessPath = GetProcessPath(processId) ?? string.Empty,
                                FilePath = dosPath
                            };
                            result.Add(info);
                        }
                    }
                }
            }

            // 步进到下一个区域
            long regionSize = mbi.RegionSize.ToInt64();
            if (regionSize <= 0)
                break;
            address = mbi.BaseAddress.ToInt64() + regionSize;
        }
    }

    /// <summary>
    /// 通过 NtQueryVirtualMemory(MemoryMappedFilenameInformation) 获取映射文件的设备路径。
    /// </summary>
    private static string? GetMappedFileName(IntPtr processHandle, IntPtr baseAddress)
    {
        int bufferSize = 4096;
        IntPtr buffer = Marshal.AllocHGlobal(bufferSize);
        try
        {
            int status = NativeMethods.NtQueryVirtualMemory(
                processHandle,
                baseAddress,
                NativeMethods.MemoryMappedFilenameInfoClass,
                buffer,
                (IntPtr)bufferSize,
                out IntPtr returnLength);

            if (status != NativeMethods.STATUS_SUCCESS)
                return null;

            // 返回格式为 UNICODE_STRING: ushort Length, ushort MaximumLength, padding, IntPtr Buffer
            ushort length = (ushort)Marshal.ReadInt16(buffer);
            IntPtr stringBuffer = Marshal.ReadIntPtr(buffer + IntPtr.Size);

            if (length > 0 && stringBuffer != IntPtr.Zero)
            {
                return Marshal.PtrToStringUni(stringBuffer, length / 2);
            }

            return null;
        }
        catch
        {
            return null;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static string? GetProcessPath(int processId)
    {
        IntPtr processHandle = NativeMethods.OpenProcess(
            NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION,
            false,
            processId);

        if (processHandle == IntPtr.Zero)
            return null;

        try
        {
            var sb = new System.Text.StringBuilder(1024);
            uint size = (uint)sb.Capacity;
            if (NativeMethods.QueryFullProcessImageNameW(processHandle, 0, sb, ref size))
            {
                return sb.ToString();
            }
            return null;
        }
        catch
        {
            return null;
        }
        finally
        {
            NativeMethods.CloseHandle(processHandle);
        }
    }
}
