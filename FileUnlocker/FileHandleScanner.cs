using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace FileUnlocker;

public class ProcessHandleInfo
{
    public string ProcessName { get; set; } = string.Empty;
    public int ProcessId { get; set; }
    public string ProcessPath { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
}

public class ScanProgress
{
    public int Current { get; set; }
    public int Total { get; set; }
    public string CurrentProcessName { get; set; } = "";
}

public static class FileHandleScanner
{
    private static readonly int _currentProcessId = Environment.ProcessId;
    private static readonly IntPtr _currentProcessHandle = NativeMethods.GetCurrentProcess();

    // DOS 路径到设备路径的映射缓存（如 "C:" -> "\Device\HarddiskVolume3"）
    internal static Dictionary<string, string>? _dosDeviceMap;
    private static readonly object _dosDeviceLock = new();

    /// <summary>
    /// 扫描占用指定路径的所有进程。
    /// </summary>
    public static List<ProcessHandleInfo> ScanFileHandles(
        string targetPath,
        CancellationToken cancellationToken = default,
        IProgress<ScanProgress>? progress = null)
    {
        Program.Log($"[Scanner] 开始扫描, targetPath='{targetPath}'");
        var result = new List<ProcessHandleInfo>();
        var seenProcessPaths = new HashSet<(int, string)>();

        string normalizedTargetPath = Path.GetFullPath(targetPath)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        bool targetIsDirectory = Directory.Exists(normalizedTargetPath);
        Program.Log($"[Scanner] 规范化路径='{normalizedTargetPath}', 是否文件夹={targetIsDirectory}");

        // 初始化设备路径映射
        EnsureDosDeviceMap();

        // 1. 获取 File 类型的 ObjectTypeIndex
        Program.Log("[Scanner] 正在获取文件类型索引...");
        var fileTypeIndices = GetFileTypeIndices();
        Program.Log($"[Scanner] 文件类型索引获取完成, 数量={fileTypeIndices.Count}, 索引=[{string.Join(",", fileTypeIndices)}]");
        if (fileTypeIndices.Count == 0)
        {
            Program.Log("[Scanner] 警告: 文件类型索引为空，回退到遍历所有句柄");
            fileTypeIndices = null;
        }

        // 2. 获取系统所有句柄
        IntPtr systemHandleInfo = IntPtr.Zero;
        try
        {
            Program.Log("[Scanner] 正在获取系统句柄信息...");
            systemHandleInfo = GetSystemHandleInfo();
            if (systemHandleInfo == IntPtr.Zero)
            {
                Program.Log("[Scanner] 错误: 获取系统句柄信息失败");
                return result;
            }

            NativeMethods.SYSTEM_HANDLE_INFORMATION_EX handleInfo =
                Marshal.PtrToStructure<NativeMethods.SYSTEM_HANDLE_INFORMATION_EX>(systemHandleInfo);
            int handleCount = handleInfo.NumberOfHandles.ToInt32();
            Program.Log($"[Scanner] 系统总句柄数={handleCount}");

            IntPtr handleInfoPtr = systemHandleInfo + Marshal.OffsetOf<NativeMethods.SYSTEM_HANDLE_INFORMATION_EX>(
                nameof(NativeMethods.SYSTEM_HANDLE_INFORMATION_EX.Handles)).ToInt32();

            int handleSize = Marshal.SizeOf<NativeMethods.SYSTEM_HANDLE_TABLE_ENTRY_INFO_EX>();

            // 3. 按 PID 分组，只保留 File 类型句柄（预过滤）
            var handlesByPid = new Dictionary<int, List<IntPtr>>();
            int totalFileHandles = 0;

            for (int i = 0; i < handleCount; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var handleEntry = Marshal.PtrToStructure<NativeMethods.SYSTEM_HANDLE_TABLE_ENTRY_INFO_EX>(
                    handleInfoPtr + i * handleSize);

                int processId = handleEntry.UniqueProcessId.ToInt32();
                if (processId == _currentProcessId)
                    continue;

                // ObjectTypeIndex 预过滤
                if (fileTypeIndices != null && !fileTypeIndices.Contains(handleEntry.ObjectTypeIndex))
                    continue;

                if (!handlesByPid.TryGetValue(processId, out var list))
                {
                    list = new List<IntPtr>();
                    handlesByPid[processId] = list;
                }
                list.Add(handleEntry.HandleValue);
                totalFileHandles++;
            }

            Program.Log($"[Scanner] 预过滤后文件句柄数={totalFileHandles}, 涉及进程数={handlesByPid.Count}");

            // 4. 遍历每个进程的文件句柄
            int processed = 0;
            int loggedPaths = 0;
            foreach (var kv in handlesByPid)
            {
                int processId = kv.Key;
                var handles = kv.Value;

                cancellationToken.ThrowIfCancellationRequested();

                if (progress != null)
                {
                    string? procName = TryGetProcessName(processId);
                    progress.Report(new ScanProgress
                    {
                        Current = processed,
                        Total = totalFileHandles,
                        CurrentProcessName = procName ?? $"PID: {processId}"
                    });
                }

                IntPtr processHandle = NativeMethods.OpenProcess(
                    NativeMethods.PROCESS_DUP_HANDLE,
                    false,
                    processId);

                if (processHandle == IntPtr.Zero)
                {
                    processed += handles.Count;
                    continue;
                }

                try
                {
                    foreach (var handleValue in handles)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        processed++;

                        string? rawFilePath = GetFilePathFromHandle(processHandle, handleValue);
                        if (string.IsNullOrEmpty(rawFilePath))
                            continue;

                        // 记录前 20 个文件路径用于调试
                        if (loggedPaths < 20)
                        {
                            Program.Log($"[Scanner] 文件句柄原始路径: '{rawFilePath}' (PID={processId})");
                            loggedPaths++;
                        }

                        // 将设备路径转换为 DOS 路径
                        string? dosPath = NormalizeToDosPath(rawFilePath);
                        if (string.IsNullOrEmpty(dosPath))
                            continue;

                        // 路径匹配
                        if (!IsFileMatch(dosPath, normalizedTargetPath, targetIsDirectory))
                            continue;

                        // 去重：按 (PID, 文件路径) 去重
                        string dedupKey = dosPath.ToLowerInvariant();
                        if (seenProcessPaths.Contains((processId, dedupKey)))
                            continue;

                        seenProcessPaths.Add((processId, dedupKey));

                        Program.Log($"[Scanner] 匹配成功! PID={processId}, 路径='{dosPath}'");

                        ProcessHandleInfo? processInfo = GetProcessInfo(processId, dosPath);
                        if (processInfo != null)
                            result.Add(processInfo);
                    }
                }
                finally
                {
                    NativeMethods.CloseHandle(processHandle);
                }
            }

            Program.Log($"[Scanner] 扫描结束, 已检查 {processed} 个句柄, 匹配 {result.Count} 个进程");

            progress?.Report(new ScanProgress
            {
                Current = totalFileHandles,
                Total = totalFileHandles,
                CurrentProcessName = "扫描完成"
            });
        }
        finally
        {
            if (systemHandleInfo != IntPtr.Zero)
                Marshal.FreeHGlobal(systemHandleInfo);
        }

        return result;
    }

    /// <summary>
    /// 初始化 DOS 设备路径映射表。
    /// 例如: "C:" -> "\Device\HarddiskVolume3"
    /// </summary>
    internal static void EnsureDosDeviceMap()
    {
        lock (_dosDeviceLock)
        {
            if (_dosDeviceMap != null)
                return;

            _dosDeviceMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            // 获取所有逻辑驱动器 (如 C:\, D:\)
            var drives = DriveInfo.GetDrives();
            foreach (var drive in drives)
            {
                try
                {
                    // QueryDosDevice 将 "C:" 转为 "\Device\HarddiskVolume3"
                    string driveLetter = drive.Name.TrimEnd('\\'); // "C:"
                    var sb = new StringBuilder(260);
                    uint len = NativeMethods.QueryDosDeviceW(driveLetter, sb, (uint)sb.Capacity);
                    if (len > 0)
                    {
                        string devicePath = sb.ToString();
                        _dosDeviceMap[devicePath] = driveLetter + "\\";
                        Program.Log($"[Scanner] 设备映射: '{devicePath}' -> '{driveLetter}\\'");
                    }
                }
                catch { }
            }

            // 网络重定向设备映射：\Device\Mup\server\share → \\server\share
            _dosDeviceMap["\\Device\\Mup"] = "\\\\";
            _dosDeviceMap["\\Device\\LanmanRedirector"] = "\\\\";
            _dosDeviceMap["\\Device\\WinDfs"] = "\\\\";
            Program.Log("[Scanner] 已添加网络重定向设备映射 (Mup, LanmanRedirector, WinDfs)");
        }
    }

    /// <summary>
    /// 将内核设备路径转为 DOS 路径。
    /// 例如: \Device\HarddiskVolume3\Work\file.txt -> C:\Work\file.txt
    /// </summary>
    internal static string? NormalizeToDosPath(string path)
    {
        if (string.IsNullOrEmpty(path))
            return null;

        // 去除常见前缀
        string normalized = path;
        if (normalized.StartsWith("\\??\\", StringComparison.Ordinal))
            normalized = normalized.Substring(4);
        else if (normalized.StartsWith("\\\\?\\", StringComparison.Ordinal))
            normalized = normalized.Substring(4);

        // \??\UNC\server\share\file → \\server\share\file
        if (normalized.StartsWith("UNC\\", StringComparison.OrdinalIgnoreCase))
            return "\\\\" + normalized.Substring(4);
        else if (normalized.StartsWith("\\Device\\", StringComparison.Ordinal))
        {
            // 设备路径，需要用映射表转换
            if (_dosDeviceMap != null)
            {
                foreach (var kv in _dosDeviceMap)
                {
                    if (normalized.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        normalized = kv.Value + normalized.Substring(kv.Key.Length);
                        return normalized;
                    }
                }
            }
            // 无法转换的设备路径，直接返回 null 跳过
            return null;
        }

        return normalized;
    }

    /// <summary>
    /// 通过 NtQueryObject(ObjectAllTypesInformation) 获取 "File" 类型的 ObjectTypeIndex。
    /// 
    /// ObjectAllTypesInformation 返回格式：
    ///   [int NumberOfTypes]
    ///   [OBJECT_TYPE_INFORMATION_0] [TypeName.Buffer 数据] [padding]
    ///   [OBJECT_TYPE_INFORMATION_1] [TypeName.Buffer 数据] [padding]
    ///   ...
    /// 
    /// 其中 OBJECT_TYPE_INFORMATION 的第一个字段是 UNICODE_STRING (Length, MaximumLength, Buffer)。
    /// Buffer 指向紧跟在结构体后面的字符串数据。
    /// </summary>
    private static HashSet<ushort> GetFileTypeIndices()
    {
        var result = new HashSet<ushort>();

        int bufferSize = 0x10000;
        IntPtr buffer = Marshal.AllocHGlobal(bufferSize);
        try
        {
            int returnLength = 0;
            int status = NativeMethods.NtQueryObject(
                IntPtr.Zero,
                NativeMethods.OBJECT_INFORMATION_CLASS.ObjectAllTypesInformation,
                buffer,
                bufferSize,
                out returnLength);

            if (status != NativeMethods.STATUS_SUCCESS)
            {
                Program.Log($"[Scanner] ObjectAllTypesInformation 第一次调用失败, status=0x{status:X8}, returnLength={returnLength}");
                Marshal.FreeHGlobal(buffer);
                bufferSize = returnLength + 256;
                buffer = Marshal.AllocHGlobal(bufferSize);

                status = NativeMethods.NtQueryObject(
                    IntPtr.Zero,
                    NativeMethods.OBJECT_INFORMATION_CLASS.ObjectAllTypesInformation,
                    buffer,
                    bufferSize,
                    out returnLength);

                if (status != NativeMethods.STATUS_SUCCESS)
                {
                    Program.Log($"[Scanner] ObjectAllTypesInformation 第二次调用失败, status=0x{status:X8}");
                    return result;
                }
            }

            int numberOfTypes = Marshal.ReadInt32(buffer);
            Program.Log($"[Scanner] 对象类型总数={numberOfTypes}");

            // 64位系统上指针大小为8字节
            int pointerSize = IntPtr.Size;
            // 起始位置：buffer + 4 (NumberOfTypes)，然后按指针大小对齐
            long currentOffset = buffer.ToInt64() + sizeof(int);
            currentOffset = AlignUp(currentOffset, pointerSize);

            for (int i = 0; i < numberOfTypes; i++)
            {
                IntPtr currentPtr = new IntPtr(currentOffset);

                // 手动读取 UNICODE_STRING (TypeName)：
                //   ushort Length (2 bytes)
                //   ushort MaximumLength (2 bytes)  
                //   4 bytes padding (64位对齐)
                //   IntPtr Buffer (8 bytes on 64-bit)
                ushort length = (ushort)Marshal.ReadInt16(currentPtr);
                ushort maxLength = (ushort)Marshal.ReadInt16(currentPtr + 2);
                IntPtr stringBuffer = Marshal.ReadIntPtr(currentPtr + pointerSize); // Buffer 在 offset=8 (64位)

                string typeName = string.Empty;
                if (length > 0 && stringBuffer != IntPtr.Zero)
                {
                    try
                    {
                        typeName = Marshal.PtrToStringUni(stringBuffer, length / 2);
                    }
                    catch (Exception ex)
                    {
                        Program.Log($"[Scanner] 读取类型名失败, index={i}, ex={ex.Message}");
                        typeName = $"Unknown_{i}";
                    }
                }

                if (typeName.Equals("File", StringComparison.OrdinalIgnoreCase))
                {
                    result.Add((ushort)i);
                    Program.Log($"[Scanner] 找到 File 类型, ObjectTypeIndex={i}");
                }

                // 计算下一个结构的偏移
                // 结构体大小：UNICODE_STRING(16) + 其余字段 + 对齐
                // 安全做法：用 Marshal.SizeOf 获取结构体大小，然后加上 MaximumLength（字符串数据），再对齐
                int structSize = Marshal.SizeOf<NativeMethods.OBJECT_TYPE_INFORMATION>();
                long afterStruct = currentOffset + structSize;
                long afterString = afterStruct + maxLength;
                currentOffset = AlignUp(afterString, pointerSize);
            }
        }
        catch (Exception ex)
        {
            Program.Log($"[Scanner] GetFileTypeIndices 异常: {ex}");
        }
        finally
        {
            if (buffer != IntPtr.Zero)
                Marshal.FreeHGlobal(buffer);
        }

        return result;
    }

    private static long AlignUp(long value, int alignment)
    {
        return (value + alignment - 1) & ~(alignment - 1);
    }

    private static IntPtr GetSystemHandleInfo()
    {
        int bufferSize = 1024 * 1024;
        IntPtr buffer = Marshal.AllocHGlobal(bufferSize);
        int returnLength;

        int status = NativeMethods.NtQuerySystemInformation(
            NativeMethods.SYSTEM_INFORMATION_CLASS.SystemExtendedHandleInformation,
            buffer,
            bufferSize,
            out returnLength);

        while (status == NativeMethods.STATUS_INFO_LENGTH_MISMATCH)
        {
            Marshal.FreeHGlobal(buffer);
            bufferSize = returnLength * 2;
            buffer = Marshal.AllocHGlobal(bufferSize);

            status = NativeMethods.NtQuerySystemInformation(
                NativeMethods.SYSTEM_INFORMATION_CLASS.SystemExtendedHandleInformation,
                buffer,
                bufferSize,
                out returnLength);
        }

        if (status != NativeMethods.STATUS_SUCCESS)
        {
            Marshal.FreeHGlobal(buffer);
            return IntPtr.Zero;
        }

        return buffer;
    }

    /// <summary>
    /// 从已复制的句柄获取文件路径（带超时保护）。
    /// </summary>
    private static string? GetFilePathFromHandle(IntPtr processHandle, IntPtr handleValue)
    {
        IntPtr duplicatedHandle;
        if (!NativeMethods.DuplicateHandle(
            processHandle,
            handleValue,
            _currentProcessHandle,
            out duplicatedHandle,
            0,
            false,
            NativeMethods.DUPLICATE_SAME_ACCESS))
        {
            return null;
        }

        try
        {
            // 主路径：NtQueryObject(ObjectNameInformation)
            string? path = GetObjectNameWithTimeout(duplicatedHandle, 2000);
            if (!string.IsNullOrEmpty(path))
                return path;

            // 回退路径：GetFileInformationByHandleEx(FileNormalizedNameInfo)
            return GetFilePathByHandleEx(duplicatedHandle);
        }
        finally
        {
            NativeMethods.CloseHandle(duplicatedHandle);
        }
    }

    /// <summary>
    /// 带超时的 NtQueryObject(ObjectNameInformation) 调用。
    /// </summary>
    private static string? GetObjectNameWithTimeout(IntPtr handle, int timeoutMs)
    {
        string? result = null;
        using var done = new ManualResetEventSlim(false);

        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                result = GetObjectName(handle);
            }
            catch
            {
                result = null;
            }
            finally
            {
                done.Set();
            }
        });

        if (!done.Wait(timeoutMs))
            return null;

        return result;
    }

    private static string? GetObjectName(IntPtr handle)
    {
        int bufferSize = 4096;
        IntPtr buffer = Marshal.AllocHGlobal(bufferSize);
        try
        {
            int returnLength;
            int status = NativeMethods.NtQueryObject(
                handle,
                NativeMethods.OBJECT_INFORMATION_CLASS.ObjectNameInformation,
                buffer,
                bufferSize,
                out returnLength);

            if (status != NativeMethods.STATUS_SUCCESS)
                return null;

            NativeMethods.OBJECT_NAME_INFORMATION nameInfo =
                Marshal.PtrToStructure<NativeMethods.OBJECT_NAME_INFORMATION>(buffer);

            if (nameInfo.Name.Buffer == IntPtr.Zero)
                return null;

            return Marshal.PtrToStringUni(nameInfo.Name.Buffer, nameInfo.Name.Length / 2);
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

    /// <summary>
    /// 回退方法：通过 GetFileInformationByHandleEx(FileNormalizedNameInfo) 获取文件路径。
    /// 返回完整规范化路径（如 C:\Users\... 或 \\server\share\...）。
    /// </summary>
    private static string? GetFilePathByHandleEx(IntPtr handle)
    {
        int bufferSize = 4096;
        IntPtr buffer = Marshal.AllocHGlobal(bufferSize);
        try
        {
            if (NativeMethods.GetFileInformationByHandleEx(
                handle,
                NativeMethods.FileNormalizedNameInfo,
                buffer,
                (IntPtr)bufferSize))
            {
                // FILE_NAME_INFO: uint FileNameLength + wchar FileName[]
                uint nameLength = (uint)Marshal.ReadInt32(buffer);
                if (nameLength > 0)
                {
                    return Marshal.PtrToStringUni(buffer + 4, (int)(nameLength / 2));
                }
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

    internal static bool IsFileMatch(string filePath, string targetPath, bool targetIsDirectory)
    {
        if (string.IsNullOrEmpty(filePath) || string.IsNullOrEmpty(targetPath))
            return false;

        try
        {
            filePath = Path.GetFullPath(filePath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
        catch
        {
            return false;
        }

        if (targetIsDirectory)
        {
            // 文件夹匹配：文件路径以目标文件夹路径开头
            return filePath.StartsWith(targetPath, StringComparison.OrdinalIgnoreCase) &&
                   (filePath.Length == targetPath.Length ||
                    filePath[targetPath.Length] == Path.DirectorySeparatorChar);
        }
        else
        {
            return string.Equals(filePath, targetPath, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static string? TryGetProcessName(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return process.ProcessName;
        }
        catch
        {
            return null;
        }
    }

    private static ProcessHandleInfo? GetProcessInfo(int processId, string filePath)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return new ProcessHandleInfo
            {
                ProcessId = processId,
                ProcessName = process.ProcessName,
                ProcessPath = GetProcessPath(processId) ?? string.Empty,
                FilePath = filePath
            };
        }
        catch
        {
            return null;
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
            var sb = new StringBuilder(1024);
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
