using System.Collections;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;

namespace FileUnlocker;

public partial class Form1 : Form
{
    private CancellationTokenSource? _cts;
    private List<ProcessHandleInfo> _currentResults = new();
    private ListViewColumnSorter? _columnSorter;
    private Dictionary<string, int> _iconCache = new(StringComparer.OrdinalIgnoreCase);

    public Form1()
    {
        InitializeComponent();
        InitializeListView();
        InitializeFormSettings();
        Program.Log("Form1 构造函数完成");
    }

    private void InitializeListView()
    {
        _columnSorter = new ListViewColumnSorter();
        _columnSorter.NumericColumns.Add(1);
        lvProcesses.ListViewItemSorter = _columnSorter;
        SetDoubleBuffered(lvProcesses, true);
    }

    private void InitializeFormSettings()
    {
        StartPosition = FormStartPosition.CenterScreen;
        AcceptButton = btnScan;
        txtTargetPath.KeyDown += TxtTargetPath_KeyDown;
    }

    private static void SetDoubleBuffered(Control control, bool value)
    {
        PropertyInfo? prop = typeof(Control).GetProperty(
            "DoubleBuffered",
            BindingFlags.Instance | BindingFlags.NonPublic);
        prop?.SetValue(control, value, null);
    }

    private void TxtTargetPath_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.A)
        {
            txtTargetPath.SelectAll();
            e.SuppressKeyPress = true;
        }
    }

    private (bool isValid, string errorMessage) ValidatePath()
    {
        string path = txtTargetPath.Text;

        if (string.IsNullOrWhiteSpace(path))
        {
            return (false, "请输入目标路径");
        }

        if (!File.Exists(path) && !Directory.Exists(path))
        {
            return (false, "路径不存在，请检查文件或文件夹是否存在");
        }

        return (true, string.Empty);
    }

    private void btnBrowseFile_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog();
        dialog.Title = "选择文件";
        dialog.Filter = "所有文件|*.*";

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            txtTargetPath.Text = dialog.FileName;
        }
    }

    private void btnBrowseFolder_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog();
        dialog.Description = "选择文件夹";

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            txtTargetPath.Text = dialog.SelectedPath;
        }
    }

    private async void btnScan_Click(object? sender, EventArgs e)
    {
        Program.Log($"btnScan_Click 触发, 当前路径='{txtTargetPath.Text}'");

        var validation = ValidatePath();
        if (!validation.isValid)
        {
            Program.Log($"路径验证失败: {validation.errorMessage}");
            MessageBox.Show(validation.errorMessage, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        string targetPath = txtTargetPath.Text;
        Program.Log($"开始扫描路径: {targetPath}");

        btnScan.Enabled = false;
        btnUnlockDelete.Enabled = false;
        toolStripProgressBar.Visible = true;
        toolStripProgressBar.Style = ProgressBarStyle.Continuous;
        toolStripProgressBar.Value = 0;
        toolStripStatusLabel.Text = "正在初始化扫描...";

        _cts = new CancellationTokenSource();
        var cancellationToken = _cts.Token;

        // 进度回调
        string scanPhase = "文件句柄";
        var progress = new Progress<ScanProgress>(p =>
        {
            if (p.Total > 0)
            {
                int percent = Math.Min(100, p.Current * 100 / p.Total);
                toolStripProgressBar.Value = percent;
                toolStripStatusLabel.Text = $"正在扫描{scanPhase}... {p.Current}/{p.Total} ({percent}%) - {p.CurrentProcessName}";
            }
            else
            {
                toolStripStatusLabel.Text = $"正在扫描{scanPhase}... {p.CurrentProcessName}";
            }
        });

        try
        {
            var results = await Task.Run(() =>
            {
                Program.Log("后台扫描任务启动 - 第1阶段: 文件句柄扫描");
                var handleResults = FileHandleScanner.ScanFileHandles(targetPath, cancellationToken, progress);
                Program.Log($"文件句柄扫描完成, 结果数量={handleResults.Count}");

                scanPhase = "内存映射";
                Program.Log("后台扫描任务启动 - 第2阶段: 内存映射扫描");
                var mappedResults = MappedFileScanner.ScanMappedFiles(targetPath, cancellationToken, progress);
                Program.Log($"内存映射扫描完成, 结果数量={mappedResults.Count}");

                // 合并去重：按 PID 去重，句柄扫描结果优先
                var merged = MergeResults(handleResults, mappedResults);
                Program.Log($"合并后总结果数量={merged.Count}");
                return merged;
            }, cancellationToken);

            _currentResults = results;
            UpdateResultList(results);
            Program.Log($"扫描完成，找到 {results.Count} 个占用进程");
        }
        catch (OperationCanceledException)
        {
            Program.Log("扫描被用户取消");
            toolStripStatusLabel.Text = "扫描已取消";
        }
        catch (Exception ex)
        {
            Program.Log($"[ERROR] 扫描异常: {ex}");
            MessageBox.Show($"扫描出错：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            toolStripStatusLabel.Text = "扫描失败";
        }
        finally
        {
            _cts?.Dispose();
            _cts = null;
            btnScan.Enabled = true;
            btnUnlockDelete.Enabled = true;
            toolStripProgressBar.Visible = false;
        }
    }

    /// <summary>
    /// 合并句柄扫描和内存映射扫描的结果，按 PID 去重，句柄扫描结果优先。
    /// </summary>
    private static List<ProcessHandleInfo> MergeResults(
        List<ProcessHandleInfo> handleResults,
        List<ProcessHandleInfo> mappedResults)
    {
        var merged = new List<ProcessHandleInfo>(handleResults);
        var seenPids = new HashSet<int>(handleResults.Select(r => r.ProcessId));

        foreach (var mapped in mappedResults)
        {
            if (seenPids.Add(mapped.ProcessId))
                merged.Add(mapped);
        }

        return merged;
    }

    private void UpdateResultList(List<ProcessHandleInfo> results)
    {
        if (lvProcesses.InvokeRequired)
        {
            lvProcesses.Invoke(() => UpdateResultList(results));
            return;
        }

        lvProcesses.BeginUpdate();
        lvProcesses.Items.Clear();
        imageListIcons.Images.Clear();
        _iconCache.Clear();

        foreach (var info in results)
        {
            int imageIndex = GetProcessIconIndex(info.ProcessPath, info.ProcessName);

            var item = new ListViewItem(info.ProcessName);
            item.SubItems.Add(info.ProcessId.ToString());
            item.SubItems.Add(info.ProcessPath);
            item.SubItems.Add(info.FilePath);
            item.Tag = info;
            item.ImageIndex = imageIndex;

            if (ProcessHelper.IsSystemCriticalProcess(info.ProcessName))
            {
                item.ForeColor = Color.Red;
            }

            lvProcesses.Items.Add(item);
        }

        AutoResizeColumns();
        lvProcesses.EndUpdate();

        toolStripStatusLabel.Text = $"找到 {results.Count} 个占用进程 | {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
    }

    private int GetProcessIconIndex(string processPath, string processName)
    {
        string key = string.IsNullOrEmpty(processPath) ? processName : processPath;

        if (_iconCache.TryGetValue(key, out int index))
        {
            return index;
        }

        Icon? icon = null;
        Icon? extractedIcon = null;
        try
        {
            if (!string.IsNullOrEmpty(processPath) && File.Exists(processPath))
            {
                extractedIcon = Icon.ExtractAssociatedIcon(processPath);
                icon = extractedIcon;
            }
        }
        catch
        {
            icon = null;
        }

        if (icon == null)
        {
            icon = SystemIcons.Application;
        }

        imageListIcons.Images.Add(icon);
        extractedIcon?.Dispose();
        int newIndex = imageListIcons.Images.Count - 1;
        _iconCache[key] = newIndex;
        return newIndex;
    }

    private void AutoResizeColumns()
    {
        if (lvProcesses.Columns.Count == 0)
            return;

        foreach (ColumnHeader col in lvProcesses.Columns)
        {
            col.Width = -2;
        }
    }

    private void lvProcesses_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (lvProcesses.SelectedItems.Count == 0)
        {
            ShowDetailHint();
            return;
        }

        var item = lvProcesses.SelectedItems[0];
        if (item.Tag is ProcessHandleInfo info)
        {
            ShowProcessDetail(info);
        }
    }

    private void ShowDetailHint()
    {
        lblDetailHint.Visible = true;
        lblDetailProcessNameValue.Text = string.Empty;
        lblDetailPidValue.Text = string.Empty;
        lblDetailProcessPathValue.Text = string.Empty;
        lblDetailStartTimeValue.Text = string.Empty;
        lblDetailMemoryValue.Text = string.Empty;
        lblDetailCpuTimeValue.Text = string.Empty;
        lblDetailLockedFileValue.Text = string.Empty;
    }

    private void ShowProcessDetail(ProcessHandleInfo info)
    {
        lblDetailHint.Visible = false;
        lblDetailProcessNameValue.Text = info.ProcessName;
        lblDetailPidValue.Text = info.ProcessId.ToString();
        lblDetailProcessPathValue.Text = info.ProcessPath;
        lblDetailLockedFileValue.Text = info.FilePath;

        try
        {
            using var process = Process.GetProcessById(info.ProcessId);

            try
            {
                lblDetailStartTimeValue.Text = process.StartTime.ToString("yyyy-MM-dd HH:mm:ss");
            }
            catch
            {
                lblDetailStartTimeValue.Text = "无法获取";
            }

            try
            {
                double memoryMB = process.WorkingSet64 / (1024.0 * 1024.0);
                lblDetailMemoryValue.Text = $"{memoryMB:F2} MB";
            }
            catch
            {
                lblDetailMemoryValue.Text = "无法获取";
            }

            try
            {
                TimeSpan cpuTime = process.TotalProcessorTime;
                lblDetailCpuTimeValue.Text = $"{cpuTime.Hours:D2}:{cpuTime.Minutes:D2}:{cpuTime.Seconds:D2}";
            }
            catch
            {
                lblDetailCpuTimeValue.Text = "无法获取";
            }
        }
        catch (ArgumentException)
        {
            lblDetailStartTimeValue.Text = "进程已退出";
            lblDetailMemoryValue.Text = "进程已退出";
            lblDetailCpuTimeValue.Text = "进程已退出";
        }
        catch (InvalidOperationException)
        {
            lblDetailStartTimeValue.Text = "进程已退出";
            lblDetailMemoryValue.Text = "进程已退出";
            lblDetailCpuTimeValue.Text = "进程已退出";
        }
        catch
        {
            lblDetailStartTimeValue.Text = "获取失败";
            lblDetailMemoryValue.Text = "获取失败";
            lblDetailCpuTimeValue.Text = "获取失败";
        }
    }

    private void lvProcesses_ColumnClick(object? sender, ColumnClickEventArgs e)
    {
        if (_columnSorter == null)
            return;

        if (e.Column == _columnSorter.SortColumn)
        {
            _columnSorter.Order = _columnSorter.Order == SortOrder.Ascending
                ? SortOrder.Descending
                : SortOrder.Ascending;
        }
        else
        {
            _columnSorter.SortColumn = e.Column;
            _columnSorter.Order = SortOrder.Ascending;
        }

        lvProcesses.Sort();
    }

    private void btnKillSelected_Click(object? sender, EventArgs e)
    {
        var selectedProcesses = GetSelectedProcesses();
        if (selectedProcesses.Count == 0)
        {
            MessageBox.Show("请先选择要结束的进程", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!ConfirmKillProcesses(selectedProcesses, false))
            return;

        var result = KillProcesses(selectedProcesses);

        if (result.killedPids.Count > 0)
        {
            RemoveKilledProcessesFromList(result.killedPids);
        }

        string message = $"操作完成：成功 {result.successCount} 个，失败 {result.failCount} 个";
        if (result.failCount > 0)
        {
            message += $"\n\n失败详情：\n{result.failMessage}";
        }

        MessageBox.Show(message, "结束进程结果", MessageBoxButtons.OK,
            result.failCount > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);

        toolStripStatusLabel.Text = $"已终止 {result.successCount} 个进程，失败 {result.failCount} 个";
    }

    private void btnKillAll_Click(object? sender, EventArgs e)
    {
        var allProcesses = GetAllProcesses();
        if (allProcesses.Count == 0)
        {
            MessageBox.Show("当前没有检测到占用进程", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!ConfirmKillProcesses(allProcesses, true))
            return;

        var result = KillProcesses(allProcesses);

        if (result.killedPids.Count > 0)
        {
            RemoveKilledProcessesFromList(result.killedPids);
        }

        string message = $"操作完成：成功 {result.successCount} 个，失败 {result.failCount} 个";
        if (result.failCount > 0)
        {
            message += $"\n\n失败详情：\n{result.failMessage}";
        }

        MessageBox.Show(message, "结束进程结果", MessageBoxButtons.OK,
            result.failCount > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);

        toolStripStatusLabel.Text = $"已终止 {result.successCount} 个进程，失败 {result.failCount} 个";
    }

    private async void btnUnlockDelete_Click(object? sender, EventArgs e)
    {
        var validation = ValidatePath();
        if (!validation.isValid)
        {
            MessageBox.Show(validation.errorMessage, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        string targetPath = txtTargetPath.Text;

        if (_currentResults.Count == 0)
        {
            btnUnlockDelete.Enabled = false;
            btnScan.Enabled = false;
            toolStripProgressBar.Visible = true;
            toolStripProgressBar.Style = ProgressBarStyle.Continuous;
            toolStripProgressBar.Value = 0;
            toolStripStatusLabel.Text = "正在初始化扫描...";

            _cts = new CancellationTokenSource();
            var cancellationToken = _cts.Token;

            var progress = new Progress<ScanProgress>(p =>
            {
                if (p.Total > 0)
                {
                    int percent = Math.Min(100, p.Current * 100 / p.Total);
                    toolStripProgressBar.Value = percent;
                    toolStripStatusLabel.Text = $"正在扫描... {p.Current}/{p.Total} ({percent}%) - {p.CurrentProcessName}";
                }
                else
                {
                    toolStripStatusLabel.Text = $"正在扫描... {p.CurrentProcessName}";
                }
            });

            try
            {
                var results = await Task.Run(() =>
                {
                    return FileHandleScanner.ScanFileHandles(targetPath, cancellationToken, progress);
                }, cancellationToken);

                _currentResults = results;
                UpdateResultList(results);
            }
            catch (OperationCanceledException)
            {
                toolStripStatusLabel.Text = "扫描已取消";
                btnUnlockDelete.Enabled = true;
                btnScan.Enabled = true;
                toolStripProgressBar.Visible = false;
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"扫描出错：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                toolStripStatusLabel.Text = "扫描失败";
                btnUnlockDelete.Enabled = true;
                btnScan.Enabled = true;
                toolStripProgressBar.Visible = false;
                return;
            }
            finally
            {
                _cts?.Dispose();
                _cts = null;
            }

            btnUnlockDelete.Enabled = true;
            btnScan.Enabled = true;
            toolStripProgressBar.Visible = false;
        }

        var allProcesses = GetAllProcesses();

        if (ContainsSystemProcess(allProcesses))
        {
            string sysNames = GetSystemProcessNames(allProcesses);
            string warningMsg = $"检测到系统关键进程（如 {sysNames}），终止这些进程可能导致系统不稳定或崩溃。确定要继续吗？";

            var warningResult = MessageBox.Show(
                warningMsg,
                "警告",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (warningResult != DialogResult.Yes)
                return;
        }

        string confirmMsg = $"确定要解除占用并删除以下路径吗？\n{targetPath}\n\n此操作将：\n1. 终止所有占用该路径的进程\n2. 永久删除该文件/文件夹\n\n注意：此操作不可撤销，未保存的数据将会丢失！";

        var confirmResult = MessageBox.Show(
            confirmMsg,
            "确认删除",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirmResult != DialogResult.Yes)
            return;

        int processCount = 0;
        if (allProcesses.Count > 0)
        {
            var killResult = KillProcesses(allProcesses);
            processCount = killResult.successCount;
            Thread.Sleep(500);
        }

        string errorMessage;
        bool deleteSuccess = DeletePath(targetPath, out errorMessage);

        if (deleteSuccess)
        {
            MessageBox.Show($"操作完成！\n\n已终止 {processCount} 个进程\n成功删除：{targetPath}",
                "操作成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            ClearResults();
            toolStripStatusLabel.Text = "删除成功";
        }
        else
        {
            MessageBox.Show($"删除失败！\n\n已终止 {processCount} 个进程\n失败原因：{errorMessage}",
                "删除失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            toolStripStatusLabel.Text = "删除失败";
        }
    }

    private bool IsDirectory(string path)
    {
        return Directory.Exists(path);
    }

    private bool DeletePath(string path, out string errorMessage)
    {
        errorMessage = string.Empty;

        try
        {
            if (IsDirectory(path))
            {
                Directory.Delete(path, true);
            }
            else
            {
                File.Delete(path);
            }
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = ex.Message;
            return false;
        }
    }

    private void ClearResults()
    {
        lvProcesses.Items.Clear();
        _currentResults.Clear();
    }

    private List<ProcessHandleInfo> GetSelectedProcesses()
    {
        var result = new List<ProcessHandleInfo>();
        foreach (ListViewItem item in lvProcesses.SelectedItems)
        {
            if (item.Tag is ProcessHandleInfo info)
            {
                result.Add(info);
            }
        }
        return result;
    }

    private List<ProcessHandleInfo> GetAllProcesses()
    {
        var result = new List<ProcessHandleInfo>();
        foreach (ListViewItem item in lvProcesses.Items)
        {
            if (item.Tag is ProcessHandleInfo info)
            {
                result.Add(info);
            }
        }
        return result;
    }

    private bool ContainsSystemProcess(List<ProcessHandleInfo> processes)
    {
        return processes.Any(p => ProcessHelper.IsSystemCriticalProcess(p.ProcessName));
    }

    private string GetSystemProcessNames(List<ProcessHandleInfo> processes)
    {
        var systemProcesses = processes
            .Where(p => ProcessHelper.IsSystemCriticalProcess(p.ProcessName))
            .Select(p => p.ProcessName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return string.Join("、", systemProcesses);
    }

    private bool ConfirmKillProcesses(List<ProcessHandleInfo> processes, bool isKillAll)
    {
        if (ContainsSystemProcess(processes))
        {
            string sysNames = GetSystemProcessNames(processes);
            string warningMsg = $"您选择的进程中包含系统关键进程（如 {sysNames}），终止这些进程可能导致系统不稳定或崩溃。确定要继续吗？";

            var warningResult = MessageBox.Show(
                warningMsg,
                "警告",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (warningResult != DialogResult.Yes)
                return false;
        }

        string confirmMsg = isKillAll
            ? $"确定要终止所有 {processes.Count} 个占用进程吗？\n注意：未保存的数据将会丢失。"
            : $"确定要终止选中的 {processes.Count} 个进程吗？\n注意：未保存的数据将会丢失。";

        var confirmResult = MessageBox.Show(
            confirmMsg,
            "确认",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        return confirmResult == DialogResult.Yes;
    }

    private (int successCount, int failCount, string failMessage, List<int> killedPids) KillProcesses(List<ProcessHandleInfo> processes)
    {
        int successCount = 0;
        int failCount = 0;
        var failMessages = new List<string>();
        var killedPids = new List<int>();

        foreach (var process in processes)
        {
            string errorMessage;
            if (ProcessHelper.TerminateProcess(process.ProcessId, out errorMessage))
            {
                successCount++;
                killedPids.Add(process.ProcessId);
            }
            else
            {
                failCount++;
                failMessages.Add($"{process.ProcessName} (PID: {process.ProcessId}) - {errorMessage}");
            }
        }

        string failMessage = string.Join("\n", failMessages);
        return (successCount, failCount, failMessage, killedPids);
    }

    private void RemoveKilledProcessesFromList(List<int> killedPids)
    {
        var killedPidSet = new HashSet<int>(killedPids);

        for (int i = lvProcesses.Items.Count - 1; i >= 0; i--)
        {
            var item = lvProcesses.Items[i];
            if (item.Tag is ProcessHandleInfo info && killedPidSet.Contains(info.ProcessId))
            {
                lvProcesses.Items.RemoveAt(i);
                _currentResults.RemoveAll(p => p.ProcessId == info.ProcessId);
            }
        }
    }

    private void Form1_DragEnter(object? sender, DragEventArgs e)
    {
        Program.Log($"DragEnter 触发, Data={e.Data?.GetType().Name ?? "null"}");

        if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            Program.Log("DragEnter: 数据包含 FileDrop, 设置 Effect=All");
            e.Effect = DragDropEffects.All;
        }
        else
        {
            Program.Log("DragEnter: 数据不包含 FileDrop, 设置 Effect=None");
            e.Effect = DragDropEffects.None;
        }
    }

    private void Form1_DragDrop(object? sender, DragEventArgs e)
    {
        Program.Log("DragDrop 触发");

        if (e.Data == null)
        {
            Program.Log("DragDrop: e.Data 为 null");
            return;
        }

        try
        {
            var files = e.Data.GetData(DataFormats.FileDrop) as string[];
            Program.Log($"DragDrop: 获取到文件数组, 长度={files?.Length ?? 0}");

            if (files != null && files.Length > 0)
            {
                Program.Log($"DragDrop: 文件路径 = '{files[0]}'");
                txtTargetPath.Text = files[0];
                Program.Log("DragDrop: 路径已填入文本框，开始触发扫描");
                btnScan_Click(sender, EventArgs.Empty);
            }
            else
            {
                Program.Log("DragDrop: 文件数组为空或 null");
            }
        }
        catch (Exception ex)
        {
            Program.Log($"[ERROR] DragDrop 异常: {ex}");
            MessageBox.Show($"拖拽处理出错：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_cts != null)
        {
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
        }

        base.OnFormClosing(e);
    }
}
