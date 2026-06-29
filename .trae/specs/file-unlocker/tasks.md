# Windows 文件占用解除工具 - 实施计划

## [x] Task 1: 项目初始化与基础结构搭建
- **Priority**: high
- **Depends On**: None
- **Description**: 
  - 创建 .NET 8 WinForms 项目（FileUnlocker）
  - 配置项目为单文件发布、自包含部署
  - 创建解决方案结构：主项目 + 核心逻辑类库（可选，简化可合并）
  - 设置应用程序清单（app.manifest），请求管理员权限（requireAdministrator）
  - 启用 Windows 窗体设计器支持
- **Acceptance Criteria Addressed**: 为所有 AC 提供基础
- **Test Requirements**:
  - `programmatic` TR-1.1: 项目能够成功编译并生成可执行文件
  - `programmatic` TR-1.2: 程序启动时请求管理员权限（UAC 提示）
  - `human-judgement` TR-1.3: 项目结构清晰，命名规范
- **Notes**: 使用 `dotnet new winforms` 创建项目，目标框架 net8.0-windows

## [x] Task 2: 核心 Win32 API 封装与进程句柄扫描
- **Priority**: high
- **Depends On**: Task 1
- **Description**: 
  - 封装 Win32 API：NtQuerySystemInformation (SystemHandleInformation)
  - 封装 API：OpenProcess、DuplicateHandle、NtQueryObject (ObjectNameInformation)
  - 封装 API：TerminateProcess、CloseHandle
  - 实现句柄类型过滤（仅文件句柄）
  - 实现句柄路径解析（将句柄转换为文件路径）
  - 实现核心扫描逻辑：遍历所有进程的所有句柄，匹配目标路径
  - 处理 32/64 位差异（SYSTEM_HANDLE_TABLE_ENTRY_INFO_EX 结构）
- **Acceptance Criteria Addressed**: AC-2
- **Test Requirements**:
  - `programmatic` TR-2.1: 给定一个被记事本打开的文本文件路径，扫描能检测到 notepad.exe 占用
  - `programmatic` TR-2.2: 扫描结果包含进程名、PID、进程完整路径、占用的文件路径
  - `programmatic` TR-2.3: 对未被占用的文件，扫描结果为空列表
  - `human-judgement` TR-2.4: 代码注释清晰，P/Invoke 声明正确
- **Notes**: 使用 NtQuerySystemInformation 枚举系统句柄表是核心技术难点。参考 handle.exe 的实现原理。

## [x] Task 3: 主界面设计与布局
- **Priority**: high
- **Depends On**: Task 1
- **Description**: 
  - 设计主窗体：顶部路径输入区 + 中间结果列表 + 底部操作按钮
  - 路径输入区：文本框 + "浏览文件"按钮 + "浏览文件夹"按钮 + "扫描"按钮
  - 结果列表：ListView（详细信息视图），列包括：进程名、PID、进程路径、占用文件
  - 详情面板：选中进程时显示详细信息（启动时间、内存占用、公司名等）
  - 操作按钮区：结束进程、全部结束、解除并删除
  - 状态栏：显示扫描状态、结果数量
  - 实现拖拽支持（AllowDrop，处理 DragEnter/DragDrop）
- **Acceptance Criteria Addressed**: AC-1, AC-3, AC-10
- **Test Requirements**:
  - `programmatic` TR-3.1: 界面各控件正确布局，无错位
  - `human-judgement` TR-3.2: 界面美观简洁，符合 Windows 设计规范
  - `human-judgement` TR-3.3: 拖拽文件到窗口能正确识别并填入路径
- **Notes**: 遵循 Windows 窗体设计最佳实践，使用 TableLayoutPanel 进行布局

## [x] Task 4: 路径输入验证与扫描流程集成
- **Priority**: high
- **Depends On**: Task 2, Task 3
- **Description**: 
  - 实现路径验证：检查文件/文件夹是否存在
  - 实现扫描按钮点击事件：调用核心扫描逻辑
  - 使用 BackgroundWorker 或 Task 实现后台扫描，避免界面卡顿
  - 扫描过程中显示进度动画/状态文字
  - 扫描完成后将结果绑定到 ListView
  - 处理扫描异常并友好提示
- **Acceptance Criteria Addressed**: AC-1, AC-2, AC-9
- **Test Requirements**:
  - `programmatic` TR-4.1: 输入不存在的路径时显示错误提示
  - `programmatic` TR-4.2: 扫描过程中界面可响应（不卡顿）
  - `programmatic` TR-4.3: 扫描完成后列表正确显示所有占用进程
  - `human-judgement` TR-4.4: 扫描状态提示清晰，用户知道当前进度
- **Notes**: 使用 CancellationToken 支持取消扫描

## [x] Task 5: 进程终止功能实现
- **Priority**: high
- **Depends On**: Task 4
- **Description**: 
  - 实现"结束进程"按钮：终止选中的一个或多个进程
  - 实现"全部结束"按钮：终止列表中所有进程
  - 实现确认对话框：操作前提示用户确认
  - 实现系统关键进程检测：svchost.exe、wininit.exe、csrss.exe、winlogon.exe、services.exe、lsass.exe 等
  - 系统进程终止前弹出额外警告对话框
  - 处理终止失败的情况（权限不足等）并显示错误信息
  - 终止后刷新列表（移除已结束的进程）
- **Acceptance Criteria Addressed**: AC-4, AC-5, AC-7
- **Test Requirements**:
  - `programmatic` TR-5.1: 选中普通进程点击结束进程，进程被成功终止
  - `programmatic` TR-5.2: 点击全部结束，所有列表中的进程被终止
  - `programmatic` TR-5.3: 尝试结束系统进程时，弹出额外警告
  - `human-judgement` TR-5.4: 确认对话框文案清晰，风险提示明确
- **Notes**: 系统进程列表需硬编码白名单，终止前二次确认

## [x] Task 6: 解除占用并删除功能
- **Priority**: high
- **Depends On**: Task 5
- **Description**: 
  - 实现"解除并删除"按钮
  - 流程：确认 → 结束所有占用进程 → 等待 → 删除目标文件/文件夹 → 显示结果
  - 支持删除文件和文件夹（文件夹递归删除）
  - 处理删除失败的情况并显示原因
  - 显示操作结果汇总（成功/失败数量）
- **Acceptance Criteria Addressed**: AC-6, AC-8
- **Test Requirements**:
  - `programmatic` TR-6.1: 被占用的文件，解除并删除后文件被成功删除
  - `programmatic` TR-6.2: 被占用的文件夹，解除并删除后文件夹及内容被成功删除
  - `programmatic` TR-6.3: 删除失败时有明确的错误信息
  - `human-judgement` TR-6.4: 操作结果提示清晰，用户知道成功了还是失败了
- **Notes**: 删除前确保所有占用进程已终止，可加入短暂延迟等待句柄释放

## [x] Task 7: 进程详情面板与用户体验优化
- **Priority**: medium
- **Depends On**: Task 4
- **Description**: 
  - 实现进程详情面板：显示选中进程的详细信息
  - 详情包括：进程名、PID、完整路径、命令行参数、启动时间、内存占用（工作集）、CPU 时间、公司名、产品名
  - 优化 ListView 显示：支持列排序、自动调整列宽
  - 添加图标：根据进程文件显示程序图标
  - 优化错误提示：使用统一的提示样式
- **Acceptance Criteria Addressed**: AC-3, AC-8
- **Test Requirements**:
  - `programmatic` TR-7.1: 选中进程后，详情面板正确显示所有信息
  - `human-judgement` TR-7.2: 界面信息丰富但不杂乱，可读性好
- **Notes**: 使用 System.Diagnostics.Process 获取进程详细信息

## [x] Task 8: 整体测试与修复
- **Priority**: high
- **Depends On**: Task 6, Task 7
- **Description**: 
  - 端到端测试：模拟各种文件占用场景并验证工具功能
  - 测试场景：单文件占用、多进程占用同一文件、文件夹占用、系统进程占用
  - 测试边界情况：路径含特殊字符、长路径、网络路径、移动设备
  - 修复发现的 Bug
  - 性能优化：扫描速度优化
  - 安全性检查：确保不会误删/误结束系统关键进程
- **Acceptance Criteria Addressed**: 所有 AC
- **Test Requirements**:
  - `programmatic` TR-8.1: 所有已实现的功能均能正常工作
  - `programmatic` TR-8.2: 无崩溃性 Bug
  - `human-judgement` TR-8.3: 用户体验流畅，操作直观
- **Notes**: 准备测试用例，使用记事本、Word、VS 等常见软件制造占用场景
