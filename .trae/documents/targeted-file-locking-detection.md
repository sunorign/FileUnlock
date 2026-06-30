# 针对性文件占用检测改进计划

## Summary

当前 FileUnlocker 只能检测通过普通文件句柄（File 类型对象）持有的文件占用，**无法检测** 文章提到的 3 类常见占用中的 2 类：网络共享占用和 DLL 内存映射占用。杀毒扫描占用仅部分可检测（CreateFile 方式可以，内存映射方式不可以）。

本计划通过 3 项改进使工具能针对性覆盖全部 3 类占用：
1. **新增虚拟内存枚举模块** — 检测 DLL/数据文件的内存映射占用（第 3 类）
2. **扩展网络重定向设备路径映射** — 检测局域网共享文件占用（第 2 类）
3. **新增 NtQueryInformationFile 路径回退** — 提升杀毒扫描等场景的检测率（第 1 类）

## Current State Analysis

### 当前扫描策略
- `FileHandleScanner.ScanFileHandles` 通过 `NtQuerySystemInformation(SystemExtendedHandleInformation)` 拉取系统全量句柄
- `GetFileTypeIndices` 只收集 ObjectTypeIndex == "File" 的类型（[FileHandleScanner.cs:365-369](file:///e:/Download/UnlockDemo/FileUnlocker/FileHandleScanner.cs#L365-L369)）
- Section 类型（DLL 内存映射的对象类型）被预过滤跳过
- 网络设备路径（`\Device\Mup`、`\Device\LanmanRedirector`）未建立映射，`NormalizeToDosPath` 直接返回 null 丢弃（[FileHandleScanner.cs:273-274](file:///e:/Download/UnlockDemo/FileUnlocker/FileHandleScanner.cs#L273-L274)）
- `NtQueryObject` 超时后无回退机制，路径直接丢失

### 3 类占用覆盖现状
| 类型 | 覆盖 | 原因 |
|------|:----:|------|
| 杀毒扫描 | 部分 | CreateFile 打开可检测；内存映射扫描不可检测 |
| 网络共享 | 否 | 网络设备路径无映射，UNC 路径无法匹配 |
| DLL 映射 | 否 | Section 类型被过滤；无虚拟内存枚举能力 |

## Proposed Changes

### 改动 1：新增 MappedFileScanner.cs — 虚拟内存枚举模块（第 3 类）

**新建文件**：`e:\Download\UnlockDemo\FileUnlocker\MappedFileScanner.cs`

**做什么**：通过 `VirtualQueryEx` + `NtQueryVirtualMemory(MemoryMappedFilenameInformation)` 遍历进程虚拟地址空间，找到所有内存映射文件的路径。这是 Process Explorer "Find DLL" 功能使用的同一技术。

**为什么**：DLL 通过 `LoadLibrary`/`NtCreateSection` 映射到进程地址空间后，底层文件被锁定但可能不存在 File 类型句柄。只有虚拟内存枚举才能发现这类占用。

**怎么做**：
```
对每个进程（跳过自身和系统关键进程）:
  1. OpenProcess(PROCESS_QUERY_INFORMATION | PROCESS_VM_READ)
  2. VirtualQueryEx 从地址 0 开始遍历整个地址空间
  3. 对每个 State==MEM_COMMIT 且 Type==MEM_IMAGE 或 MEM_MAPPED 的区域:
     - NtQueryVirtualMemory(MemoryMappedFilenameInformation) 获取映射文件设备路径
     - NormalizeToDosPath 转为 DOS 路径
     - IsFileMatch 匹配目标路径
  4. 命中则记录 (PID, 进程名, 进程路径, 映射文件路径)
  5. 按 (PID, 文件路径) 去重
```

**关键实现细节**：
- `MEMORY_BASIC_INFORMATION` 结构体 48 字节（64 位）
- `NtQueryVirtualMemory` 返回 `UNICODE_STRING`，Buffer 指向设备路径（如 `\Device\HarddiskVolume3\path\dll.dll`）
- 遍历步进：`address = mbi.BaseAddress + mbi.RegionSize`，直到返回 0 或地址空间耗尽
- 需要 `PROCESS_QUERY_INFORMATION (0x0400) | PROCESS_VM_READ (0x0010)` 权限
- 进度报告：按进程数报告进度
- 复用 `FileHandleScanner` 的 `NormalizeToDosPath`、`IsFileMatch`、`EnsureDosDeviceMap`（需改为 internal 可访问）

### 改动 2：扩展 NativeMethods.cs — 补充 P/Invoke 声明

**修改文件**：[NativeMethods.cs](file:///e:/Download/UnlockDemo/FileUnlocker/NativeMethods.cs)

**新增声明**：

```csharp
// --- 虚拟内存枚举相关 ---

// 进程虚拟内存读权限
public const uint PROCESS_VM_READ = 0x0010;

// 内存状态常量
public const uint MEM_COMMIT = 0x1000;
public const uint MEM_IMAGE = 0x1000000;
public const uint MEM_MAPPED = 0x40000;

// VirtualQueryEx
[StructLayout(LayoutKind.Sequential)]
public struct MEMORY_BASIC_INFORMATION
{
    public IntPtr BaseAddress;
    public IntPtr AllocationBase;
    public uint AllocationProtect;
    public IntPtr RegionSize;       // 64 位下是 IntPtr
    public uint State;
    public uint Protect;
    public uint Type;
}

[LibraryImport("kernel32.dll", SetLastError = true)]
public static partial IntPtr VirtualQueryEx(
    IntPtr hProcess,
    IntPtr lpAddress,
    ref MEMORY_BASIC_INFORMATION lpBuffer,
    IntPtr dwLength);

// NtQueryVirtualMemory
public static readonly IntPtr MemoryMappedFilenameInformation = (IntPtr)2;

[LibraryImport("ntdll.dll")]
public static partial int NtQueryVirtualMemory(
    IntPtr ProcessHandle,
    IntPtr BaseAddress,
    IntPtr MemoryInformationClass,
    IntPtr MemoryInformation,
    IntPtr MemoryInformationLength,
    out IntPtr ReturnLength);
```

### 改动 3：扩展 FileHandleScanner.cs — 网络路径映射 + 路径回退

**修改文件**：[FileHandleScanner.cs](file:///e:/Download/UnlockDemo/FileUnlocker/FileHandleScanner.cs)

#### 3a. 网络重定向设备映射（第 2 类）

在 `EnsureDosDeviceMap`（[行 213-242](file:///e:/Download/UnlockDemo/FileUnlocker/FileHandleScanner.cs#L213-L242)）末尾，本地盘符循环之后追加：

```csharp
// 网络重定向设备映射：\Device\Mup\server\share → \\server\share
_dosDeviceMap["\\Device\\Mup"] = "\\\\";
_dosDeviceMap["\\Device\\LanmanRedirector"] = "\\\\";
_dosDeviceMap["\\Device\\WinDfs"] = "\\\\";
```

在 `NormalizeToDosPath`（[行 248-278](file:///e:/Download/UnlockDemo/FileUnlocker/FileHandleScanner.cs#L248-L278)）中，去除 `\??\` 前缀之后，追加 `\??\UNC\` 处理：

```csharp
// \??\UNC\server\share\file → \\server\share\file
if (normalized.StartsWith("UNC\\", StringComparison.OrdinalIgnoreCase))
{
    return "\\\\" + normalized.Substring(4);
}
```

对于 `\Device\Mup\server\share\file`，现有的 `foreach (var kv in _dosDeviceMap)` 循环会匹配 `\Device\Mup` → `\\`，自动转为 `\\server\share\file`。

#### 3b. NtQueryInformationFile 路径回退（提升第 1 类检测率）

在 `GetFilePathFromHandle`（[行 435-458](file:///e:/Download/UnlockDemo/FileUnlocker/FileHandleScanner.cs#L435-L458)）中，当 `GetObjectNameWithTimeout` 返回 null 时，回退到 `GetFileInformationByHandleEx(FileNormalizedNameInfo)`：

```csharp
private static string? GetFilePathFromHandle(IntPtr processHandle, IntPtr handleValue)
{
    // ... DuplicateHandle（现有代码不变）...
    try
    {
        // 主路径：NtQueryObject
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
```

需在 `NativeMethods.cs` 补充 `GetFileInformationByHandleEx` 声明：

```csharp
// GetFileInformationByHandleEx 回退路径查询
public const int FileNormalizedNameInfo = 0x0E;

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
public struct FILE_NAME_INFO
{
    public uint FileNameLength;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 1)]
    public string FileName;
}

[LibraryImport("kernel32.dll", SetLastError = true)]
[return: MarshalAs(UnmanagedType.Bool)]
public static partial bool GetFileInformationByHandleEx(
    IntPtr hFile,
    int FileInformationClass,
    IntPtr lpFileInformation,
    IntPtr dwBufferSize);
```

`FileNormalizedNameInfo` 返回完整规范化路径（如 `C:\Users\...` 或 `\\server\share\...`），无需再做设备路径转换。

#### 3c. 去重逻辑调整

当前去重为 PID-only（[行 173-176](file:///e:/Download/UnlockDemo/FileUnlocker/FileHandleScanner.cs#L173-L176)）。改为按 (PID, 文件路径) 去重，使同一进程占用目标文件夹内多个文件时都能展示：

```csharp
// 旧：seenProcessIds.Contains(processId)
// 新：seenProcessPaths.Contains((processId, dosPath))
var seenProcessPaths = new HashSet<(int, string)>();
// ...
string dedupKey = dosPath.ToLowerInvariant();
if (seenProcessPaths.Contains((processId, dedupKey)))
    continue;
seenProcessPaths.Add((processId, dedupKey));
```

#### 3d. 可见性调整

将 `NormalizeToDosPath`、`IsFileMatch`、`EnsureDosDeviceMap`、`_dosDeviceMap` 改为 `internal`，供 `MappedFileScanner` 复用。

### 改动 4：修改 Form1.cs — 集成双扫描引擎

**修改文件**：[Form1.cs](file:///e:/Download/UnlockDemo/FileUnlocker/Form1.cs)

在 `btnScan_Click`（[行 137-143](file:///e:/Download/UnlockDemo/FileUnlocker/Form1.cs#L137-L143)）中，先执行句柄扫描，再执行虚拟内存扫描，合并结果：

```csharp
var results = await Task.Run(() =>
{
    // 第 1 阶段：文件句柄扫描
    var handleResults = FileHandleScanner.ScanFileHandles(targetPath, cancellationToken, progress);
    // 第 2 阶段：虚拟内存映射扫描
    var mappedResults = MappedFileScanner.ScanMappedFiles(targetPath, cancellationToken, progress);
    // 合并去重（按 PID 去重，句柄扫描结果优先）
    return MergeResults(handleResults, mappedResults);
}, cancellationToken);
```

`MergeResults` 逻辑：以 PID 为 key 合并，若同一 PID 在两边都出现，保留句柄扫描结果（因为句柄是更直接的占用方式）。

UI 状态栏分阶段提示：
- "正在扫描文件句柄... {进度}"
- "正在扫描内存映射... {进度}"

## Assumptions & Decisions

1. **虚拟内存枚举需要 PROCESS_VM_READ 权限**：管理员权限下对大多数进程可获取，但部分受保护进程（如某些系统服务）仍无法访问。这与其他工具（Process Explorer）一致。
2. **网络路径仅支持 UNC 路径目标**：如 `\\server\share\file`。映射网络驱动器（如 `Z:\` 映射到 `\\server\share`）的场景，`QueryDosDeviceW` 已能为映射盘符建立映射，无需额外处理。
3. **NtQueryVirtualMemory 返回的是设备路径**：与 NtQueryObject 相同格式，可复用 `NormalizeToDosPath` 转换。
4. **性能预期**：虚拟内存枚举需要遍历每个进程的地址空间（通常数千个区域），但只需查询 MEM_IMAGE/MEM_MAPPED 区域，且 `NtQueryVirtualMemory` 不会像 `NtQueryObject` 那样阻塞，性能可接受。
5. **不修改终止进程逻辑**：`ProcessHelper` 的 `KillProcess` 逻辑不变，因为无论是句柄占用还是内存映射占用，解决方式都是终止占用进程。

## Verification Steps

1. **第 3 类验证（DLL 映射）**：用 `LoadLibrary` 加载一个 DLL，然后尝试删除该 DLL 文件，确认扫描器能检测到加载该 DLL 的进程
2. **第 2 类验证（网络共享）**：在局域网共享文件夹中创建文件，从另一台机器打开，确认能检测到网络占用进程（需测试环境支持）
3. **第 1 类验证（杀毒/句柄回退）**：用 `CreateFileMapping` 映射一个文件（模拟杀软内存映射扫描），确认虚拟内存扫描能检测到
4. **回归测试**：原有 CreateFile 句柄占用检测不受影响
5. **编译验证**：`dotnet build -c Release` 零错误零警告
6. **性能验证**：扫描正常系统文件夹在 10 秒内完成（含两个阶段）
