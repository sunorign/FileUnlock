namespace FileUnlocker;

partial class Form1
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private System.Windows.Forms.TableLayoutPanel tableLayoutPanelMain;
    private System.Windows.Forms.TableLayoutPanel tableLayoutPanelTop;
    private System.Windows.Forms.Label lblTargetPath;
    private System.Windows.Forms.TextBox txtTargetPath;
    private System.Windows.Forms.Button btnBrowseFile;
    private System.Windows.Forms.Button btnBrowseFolder;
    private System.Windows.Forms.Button btnScan;
    private System.Windows.Forms.TableLayoutPanel tableLayoutPanelMiddle;
    private System.Windows.Forms.ListView lvProcesses;
    private System.Windows.Forms.ColumnHeader chProcessName;
    private System.Windows.Forms.ColumnHeader chPid;
    private System.Windows.Forms.ColumnHeader chProcessPath;
    private System.Windows.Forms.ColumnHeader chLockedFile;
    private System.Windows.Forms.GroupBox gbDetail;
    private System.Windows.Forms.TableLayoutPanel tableLayoutPanelDetail;
    private System.Windows.Forms.Label lblDetailProcessName;
    private System.Windows.Forms.Label lblDetailProcessNameValue;
    private System.Windows.Forms.Label lblDetailPid;
    private System.Windows.Forms.Label lblDetailPidValue;
    private System.Windows.Forms.Label lblDetailProcessPath;
    private System.Windows.Forms.Label lblDetailProcessPathValue;
    private System.Windows.Forms.Label lblDetailStartTime;
    private System.Windows.Forms.Label lblDetailStartTimeValue;
    private System.Windows.Forms.Label lblDetailMemory;
    private System.Windows.Forms.Label lblDetailMemoryValue;
    private System.Windows.Forms.Label lblDetailHint;
    private System.Windows.Forms.FlowLayoutPanel flowLayoutPanelButtons;
    private System.Windows.Forms.Button btnKillSelected;
    private System.Windows.Forms.Button btnKillAll;
    private System.Windows.Forms.Button btnUnlockDelete;
    private System.Windows.Forms.StatusStrip statusStrip1;
    private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabel;
    private System.Windows.Forms.ToolStripProgressBar toolStripProgressBar;
    private System.Windows.Forms.ImageList imageListIcons;
    private System.Windows.Forms.Label lblDetailCpuTime;
    private System.Windows.Forms.Label lblDetailCpuTimeValue;
    private System.Windows.Forms.Label lblDetailLockedFile;
    private System.Windows.Forms.Label lblDetailLockedFileValue;

    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();
        this.tableLayoutPanelMain = new System.Windows.Forms.TableLayoutPanel();
        this.tableLayoutPanelTop = new System.Windows.Forms.TableLayoutPanel();
        this.lblTargetPath = new System.Windows.Forms.Label();
        this.txtTargetPath = new System.Windows.Forms.TextBox();
        this.btnBrowseFile = new System.Windows.Forms.Button();
        this.btnBrowseFolder = new System.Windows.Forms.Button();
        this.btnScan = new System.Windows.Forms.Button();
        this.tableLayoutPanelMiddle = new System.Windows.Forms.TableLayoutPanel();
        this.lvProcesses = new System.Windows.Forms.ListView();
        this.chProcessName = new System.Windows.Forms.ColumnHeader();
        this.chPid = new System.Windows.Forms.ColumnHeader();
        this.chProcessPath = new System.Windows.Forms.ColumnHeader();
        this.chLockedFile = new System.Windows.Forms.ColumnHeader();
        this.gbDetail = new System.Windows.Forms.GroupBox();
        this.tableLayoutPanelDetail = new System.Windows.Forms.TableLayoutPanel();
        this.lblDetailProcessName = new System.Windows.Forms.Label();
        this.lblDetailProcessNameValue = new System.Windows.Forms.Label();
        this.lblDetailPid = new System.Windows.Forms.Label();
        this.lblDetailPidValue = new System.Windows.Forms.Label();
        this.lblDetailProcessPath = new System.Windows.Forms.Label();
        this.lblDetailProcessPathValue = new System.Windows.Forms.Label();
        this.lblDetailStartTime = new System.Windows.Forms.Label();
        this.lblDetailStartTimeValue = new System.Windows.Forms.Label();
        this.lblDetailMemory = new System.Windows.Forms.Label();
        this.lblDetailMemoryValue = new System.Windows.Forms.Label();
        this.lblDetailHint = new System.Windows.Forms.Label();
        this.flowLayoutPanelButtons = new System.Windows.Forms.FlowLayoutPanel();
        this.btnKillSelected = new System.Windows.Forms.Button();
        this.btnKillAll = new System.Windows.Forms.Button();
        this.btnUnlockDelete = new System.Windows.Forms.Button();
        this.statusStrip1 = new System.Windows.Forms.StatusStrip();
        this.toolStripStatusLabel = new System.Windows.Forms.ToolStripStatusLabel();
        this.toolStripProgressBar = new System.Windows.Forms.ToolStripProgressBar();
        this.imageListIcons = new System.Windows.Forms.ImageList(this.components);
        this.lblDetailCpuTime = new System.Windows.Forms.Label();
        this.lblDetailCpuTimeValue = new System.Windows.Forms.Label();
        this.lblDetailLockedFile = new System.Windows.Forms.Label();
        this.lblDetailLockedFileValue = new System.Windows.Forms.Label();
        this.tableLayoutPanelMain.SuspendLayout();
        this.tableLayoutPanelTop.SuspendLayout();
        this.tableLayoutPanelMiddle.SuspendLayout();
        this.gbDetail.SuspendLayout();
        this.tableLayoutPanelDetail.SuspendLayout();
        this.flowLayoutPanelButtons.SuspendLayout();
        this.statusStrip1.SuspendLayout();
        this.SuspendLayout();

        this.tableLayoutPanelMain.ColumnCount = 1;
        this.tableLayoutPanelMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this.tableLayoutPanelMain.RowCount = 4;
        this.tableLayoutPanelMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 50F));
        this.tableLayoutPanelMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this.tableLayoutPanelMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 50F));
        this.tableLayoutPanelMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 25F));
        this.tableLayoutPanelMain.Dock = System.Windows.Forms.DockStyle.Fill;
        this.tableLayoutPanelMain.Location = new System.Drawing.Point(0, 0);
        this.tableLayoutPanelMain.Name = "tableLayoutPanelMain";
        this.tableLayoutPanelMain.Padding = new System.Windows.Forms.Padding(10);
        this.tableLayoutPanelMain.Size = new System.Drawing.Size(900, 600);
        this.tableLayoutPanelMain.TabIndex = 0;

        this.tableLayoutPanelTop.ColumnCount = 5;
        this.tableLayoutPanelTop.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 70F));
        this.tableLayoutPanelTop.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this.tableLayoutPanelTop.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 100F));
        this.tableLayoutPanelTop.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 100F));
        this.tableLayoutPanelTop.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 80F));
        this.tableLayoutPanelTop.RowCount = 1;
        this.tableLayoutPanelTop.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this.tableLayoutPanelTop.Dock = System.Windows.Forms.DockStyle.Fill;
        this.tableLayoutPanelTop.Name = "tableLayoutPanelTop";
        this.tableLayoutPanelTop.Controls.Add(this.lblTargetPath, 0, 0);
        this.tableLayoutPanelTop.Controls.Add(this.txtTargetPath, 1, 0);
        this.tableLayoutPanelTop.Controls.Add(this.btnBrowseFile, 2, 0);
        this.tableLayoutPanelTop.Controls.Add(this.btnBrowseFolder, 3, 0);
        this.tableLayoutPanelTop.Controls.Add(this.btnScan, 4, 0);

        this.lblTargetPath.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.lblTargetPath.AutoSize = true;
        this.lblTargetPath.Name = "lblTargetPath";
        this.lblTargetPath.Size = new System.Drawing.Size(56, 17);
        this.lblTargetPath.TabIndex = 0;
        this.lblTargetPath.Text = "目标路径：";

        this.txtTargetPath.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
        this.txtTargetPath.Name = "txtTargetPath";
        this.txtTargetPath.Size = new System.Drawing.Size(424, 23);
        this.txtTargetPath.TabIndex = 1;

        this.btnBrowseFile.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.btnBrowseFile.Name = "btnBrowseFile";
        this.btnBrowseFile.Size = new System.Drawing.Size(90, 30);
        this.btnBrowseFile.TabIndex = 2;
        this.btnBrowseFile.Text = "浏览文件...";
        this.btnBrowseFile.UseVisualStyleBackColor = true;
        this.btnBrowseFile.Click += new System.EventHandler(this.btnBrowseFile_Click);

        this.btnBrowseFolder.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.btnBrowseFolder.Name = "btnBrowseFolder";
        this.btnBrowseFolder.Size = new System.Drawing.Size(90, 30);
        this.btnBrowseFolder.TabIndex = 3;
        this.btnBrowseFolder.Text = "浏览文件夹...";
        this.btnBrowseFolder.UseVisualStyleBackColor = true;
        this.btnBrowseFolder.Click += new System.EventHandler(this.btnBrowseFolder_Click);

        this.btnScan.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.btnScan.Name = "btnScan";
        this.btnScan.Size = new System.Drawing.Size(70, 30);
        this.btnScan.TabIndex = 4;
        this.btnScan.Text = "扫描";
        this.btnScan.UseVisualStyleBackColor = false;
        this.btnScan.BackColor = System.Drawing.Color.RoyalBlue;
        this.btnScan.ForeColor = System.Drawing.Color.White;
        this.btnScan.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
        this.btnScan.Click += new System.EventHandler(this.btnScan_Click);

        this.tableLayoutPanelMiddle.ColumnCount = 2;
        this.tableLayoutPanelMiddle.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 65F));
        this.tableLayoutPanelMiddle.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 35F));
        this.tableLayoutPanelMiddle.RowCount = 1;
        this.tableLayoutPanelMiddle.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this.tableLayoutPanelMiddle.Dock = System.Windows.Forms.DockStyle.Fill;
        this.tableLayoutPanelMiddle.Name = "tableLayoutPanelMiddle";
        this.tableLayoutPanelMiddle.Controls.Add(this.lvProcesses, 0, 0);
        this.tableLayoutPanelMiddle.Controls.Add(this.gbDetail, 1, 0);

        this.lvProcesses.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.chProcessName,
            this.chPid,
            this.chProcessPath,
            this.chLockedFile});
        this.lvProcesses.Dock = System.Windows.Forms.DockStyle.Fill;
        this.lvProcesses.FullRowSelect = true;
        this.lvProcesses.GridLines = true;
        this.lvProcesses.HideSelection = false;
        this.lvProcesses.Name = "lvProcesses";
        this.lvProcesses.TabIndex = 0;
        this.lvProcesses.UseCompatibleStateImageBehavior = false;
        this.lvProcesses.View = System.Windows.Forms.View.Details;
        this.lvProcesses.SmallImageList = this.imageListIcons;
        this.lvProcesses.SelectedIndexChanged += new System.EventHandler(this.lvProcesses_SelectedIndexChanged);
        this.lvProcesses.ColumnClick += new System.Windows.Forms.ColumnClickEventHandler(this.lvProcesses_ColumnClick);

        this.chProcessName.Text = "进程名";
        this.chProcessName.Width = 120;
        this.chPid.Text = "PID";
        this.chPid.Width = 60;
        this.chProcessPath.Text = "进程路径";
        this.chProcessPath.Width = 180;
        this.chLockedFile.Text = "占用文件";
        this.chLockedFile.Width = 200;

        this.gbDetail.Dock = System.Windows.Forms.DockStyle.Fill;
        this.gbDetail.Name = "gbDetail";
        this.gbDetail.Padding = new System.Windows.Forms.Padding(10);
        this.gbDetail.TabIndex = 1;
        this.gbDetail.TabStop = false;
        this.gbDetail.Text = "进程详情";
        this.gbDetail.Controls.Add(this.tableLayoutPanelDetail);

        this.tableLayoutPanelDetail.ColumnCount = 2;
        this.tableLayoutPanelDetail.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 80F));
        this.tableLayoutPanelDetail.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this.tableLayoutPanelDetail.RowCount = 8;
        this.tableLayoutPanelDetail.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
        this.tableLayoutPanelDetail.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
        this.tableLayoutPanelDetail.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
        this.tableLayoutPanelDetail.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
        this.tableLayoutPanelDetail.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
        this.tableLayoutPanelDetail.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
        this.tableLayoutPanelDetail.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
        this.tableLayoutPanelDetail.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this.tableLayoutPanelDetail.Dock = System.Windows.Forms.DockStyle.Fill;
        this.tableLayoutPanelDetail.Name = "tableLayoutPanelDetail";
        this.tableLayoutPanelDetail.Controls.Add(this.lblDetailProcessName, 0, 0);
        this.tableLayoutPanelDetail.Controls.Add(this.lblDetailProcessNameValue, 1, 0);
        this.tableLayoutPanelDetail.Controls.Add(this.lblDetailPid, 0, 1);
        this.tableLayoutPanelDetail.Controls.Add(this.lblDetailPidValue, 1, 1);
        this.tableLayoutPanelDetail.Controls.Add(this.lblDetailProcessPath, 0, 2);
        this.tableLayoutPanelDetail.Controls.Add(this.lblDetailProcessPathValue, 1, 2);
        this.tableLayoutPanelDetail.Controls.Add(this.lblDetailStartTime, 0, 3);
        this.tableLayoutPanelDetail.Controls.Add(this.lblDetailStartTimeValue, 1, 3);
        this.tableLayoutPanelDetail.Controls.Add(this.lblDetailMemory, 0, 4);
        this.tableLayoutPanelDetail.Controls.Add(this.lblDetailMemoryValue, 1, 4);
        this.tableLayoutPanelDetail.Controls.Add(this.lblDetailCpuTime, 0, 5);
        this.tableLayoutPanelDetail.Controls.Add(this.lblDetailCpuTimeValue, 1, 5);
        this.tableLayoutPanelDetail.Controls.Add(this.lblDetailLockedFile, 0, 6);
        this.tableLayoutPanelDetail.Controls.Add(this.lblDetailLockedFileValue, 1, 6);
        this.tableLayoutPanelDetail.Controls.Add(this.lblDetailHint, 0, 7);
        this.tableLayoutPanelDetail.SetColumnSpan(this.lblDetailHint, 2);

        this.lblDetailProcessName.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.lblDetailProcessName.AutoSize = true;
        this.lblDetailProcessName.Name = "lblDetailProcessName";
        this.lblDetailProcessName.Size = new System.Drawing.Size(56, 17);
        this.lblDetailProcessName.TabIndex = 0;
        this.lblDetailProcessName.Text = "进程名：";

        this.lblDetailProcessNameValue.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.lblDetailProcessNameValue.AutoSize = true;
        this.lblDetailProcessNameValue.Name = "lblDetailProcessNameValue";
        this.lblDetailProcessNameValue.Size = new System.Drawing.Size(0, 17);
        this.lblDetailProcessNameValue.TabIndex = 1;

        this.lblDetailPid.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.lblDetailPid.AutoSize = true;
        this.lblDetailPid.Name = "lblDetailPid";
        this.lblDetailPid.Size = new System.Drawing.Size(35, 17);
        this.lblDetailPid.TabIndex = 2;
        this.lblDetailPid.Text = "PID：";

        this.lblDetailPidValue.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.lblDetailPidValue.AutoSize = true;
        this.lblDetailPidValue.Name = "lblDetailPidValue";
        this.lblDetailPidValue.Size = new System.Drawing.Size(0, 17);
        this.lblDetailPidValue.TabIndex = 3;

        this.lblDetailProcessPath.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.lblDetailProcessPath.AutoSize = true;
        this.lblDetailProcessPath.Name = "lblDetailProcessPath";
        this.lblDetailProcessPath.Size = new System.Drawing.Size(68, 17);
        this.lblDetailProcessPath.TabIndex = 4;
        this.lblDetailProcessPath.Text = "进程路径：";

        this.lblDetailProcessPathValue.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.lblDetailProcessPathValue.AutoSize = true;
        this.lblDetailProcessPathValue.Name = "lblDetailProcessPathValue";
        this.lblDetailProcessPathValue.Size = new System.Drawing.Size(0, 17);
        this.lblDetailProcessPathValue.TabIndex = 5;

        this.lblDetailStartTime.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.lblDetailStartTime.AutoSize = true;
        this.lblDetailStartTime.Name = "lblDetailStartTime";
        this.lblDetailStartTime.Size = new System.Drawing.Size(68, 17);
        this.lblDetailStartTime.TabIndex = 6;
        this.lblDetailStartTime.Text = "启动时间：";

        this.lblDetailStartTimeValue.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.lblDetailStartTimeValue.AutoSize = true;
        this.lblDetailStartTimeValue.Name = "lblDetailStartTimeValue";
        this.lblDetailStartTimeValue.Size = new System.Drawing.Size(0, 17);
        this.lblDetailStartTimeValue.TabIndex = 7;

        this.lblDetailMemory.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.lblDetailMemory.AutoSize = true;
        this.lblDetailMemory.Name = "lblDetailMemory";
        this.lblDetailMemory.Size = new System.Drawing.Size(80, 17);
        this.lblDetailMemory.TabIndex = 8;
        this.lblDetailMemory.Text = "内存占用：";

        this.lblDetailMemoryValue.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.lblDetailMemoryValue.AutoSize = true;
        this.lblDetailMemoryValue.Name = "lblDetailMemoryValue";
        this.lblDetailMemoryValue.Size = new System.Drawing.Size(0, 17);
        this.lblDetailMemoryValue.TabIndex = 9;

        this.lblDetailCpuTime.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.lblDetailCpuTime.AutoSize = true;
        this.lblDetailCpuTime.Name = "lblDetailCpuTime";
        this.lblDetailCpuTime.Size = new System.Drawing.Size(68, 17);
        this.lblDetailCpuTime.TabIndex = 10;
        this.lblDetailCpuTime.Text = "CPU 时间：";

        this.lblDetailCpuTimeValue.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.lblDetailCpuTimeValue.AutoSize = true;
        this.lblDetailCpuTimeValue.Name = "lblDetailCpuTimeValue";
        this.lblDetailCpuTimeValue.Size = new System.Drawing.Size(0, 17);
        this.lblDetailCpuTimeValue.TabIndex = 11;

        this.lblDetailLockedFile.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.lblDetailLockedFile.AutoSize = true;
        this.lblDetailLockedFile.Name = "lblDetailLockedFile";
        this.lblDetailLockedFile.Size = new System.Drawing.Size(68, 17);
        this.lblDetailLockedFile.TabIndex = 12;
        this.lblDetailLockedFile.Text = "占用文件：";

        this.lblDetailLockedFileValue.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this.lblDetailLockedFileValue.AutoSize = true;
        this.lblDetailLockedFileValue.Name = "lblDetailLockedFileValue";
        this.lblDetailLockedFileValue.Size = new System.Drawing.Size(0, 17);
        this.lblDetailLockedFileValue.TabIndex = 13;

        this.imageListIcons.ColorDepth = System.Windows.Forms.ColorDepth.Depth32Bit;
        this.imageListIcons.ImageSize = new System.Drawing.Size(16, 16);
        this.imageListIcons.TransparentColor = System.Drawing.Color.Transparent;

        this.lblDetailHint.Anchor = System.Windows.Forms.AnchorStyles.None;
        this.lblDetailHint.AutoSize = true;
        this.lblDetailHint.Name = "lblDetailHint";
        this.lblDetailHint.Size = new System.Drawing.Size(140, 17);
        this.lblDetailHint.TabIndex = 14;
        this.lblDetailHint.Text = "请选择一个进程查看详情";
        this.lblDetailHint.ForeColor = System.Drawing.Color.Gray;

        this.flowLayoutPanelButtons.Dock = System.Windows.Forms.DockStyle.Fill;
        this.flowLayoutPanelButtons.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight;
        this.flowLayoutPanelButtons.Name = "flowLayoutPanelButtons";
        this.flowLayoutPanelButtons.Controls.Add(this.btnKillSelected);
        this.flowLayoutPanelButtons.Controls.Add(this.btnKillAll);
        this.flowLayoutPanelButtons.Controls.Add(this.btnUnlockDelete);
        this.flowLayoutPanelButtons.WrapContents = false;

        this.btnKillSelected.Name = "btnKillSelected";
        this.btnKillSelected.Size = new System.Drawing.Size(100, 30);
        this.btnKillSelected.TabIndex = 0;
        this.btnKillSelected.Text = "结束选中进程";
        this.btnKillSelected.UseVisualStyleBackColor = true;
        this.btnKillSelected.Click += new System.EventHandler(this.btnKillSelected_Click);

        this.btnKillAll.Name = "btnKillAll";
        this.btnKillAll.Size = new System.Drawing.Size(80, 30);
        this.btnKillAll.TabIndex = 1;
        this.btnKillAll.Text = "全部结束";
        this.btnKillAll.UseVisualStyleBackColor = true;
        this.btnKillAll.Click += new System.EventHandler(this.btnKillAll_Click);

        this.btnUnlockDelete.Name = "btnUnlockDelete";
        this.btnUnlockDelete.Size = new System.Drawing.Size(100, 30);
        this.btnUnlockDelete.TabIndex = 2;
        this.btnUnlockDelete.Text = "解除并删除";
        this.btnUnlockDelete.UseVisualStyleBackColor = false;
        this.btnUnlockDelete.BackColor = System.Drawing.Color.Firebrick;
        this.btnUnlockDelete.ForeColor = System.Drawing.Color.White;
        this.btnUnlockDelete.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
        this.btnUnlockDelete.Click += new System.EventHandler(this.btnUnlockDelete_Click);

        this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.toolStripStatusLabel,
            this.toolStripProgressBar});
        this.statusStrip1.Name = "statusStrip1";
        this.statusStrip1.Size = new System.Drawing.Size(900, 25);
        this.statusStrip1.TabIndex = 0;

        this.toolStripStatusLabel.Name = "toolStripStatusLabel";
        this.toolStripStatusLabel.Size = new System.Drawing.Size(800, 20);
        this.toolStripStatusLabel.Spring = true;
        this.toolStripStatusLabel.Text = "就绪";
        this.toolStripStatusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

        this.toolStripProgressBar.Name = "toolStripProgressBar";
        this.toolStripProgressBar.Size = new System.Drawing.Size(100, 19);
        this.toolStripProgressBar.Visible = false;

        this.tableLayoutPanelMain.Controls.Add(this.tableLayoutPanelTop, 0, 0);
        this.tableLayoutPanelMain.Controls.Add(this.tableLayoutPanelMiddle, 0, 1);
        this.tableLayoutPanelMain.Controls.Add(this.flowLayoutPanelButtons, 0, 2);
        this.tableLayoutPanelMain.Controls.Add(this.statusStrip1, 0, 3);

        this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(900, 600);
        this.MinimumSize = new System.Drawing.Size(700, 500);
        this.Controls.Add(this.tableLayoutPanelMain);
        this.Name = "Form1";
        this.Text = "文件占用解除工具";
        this.AllowDrop = true;
        this.DragEnter += new System.Windows.Forms.DragEventHandler(this.Form1_DragEnter);
        this.DragDrop += new System.Windows.Forms.DragEventHandler(this.Form1_DragDrop);
        this.tableLayoutPanelMain.ResumeLayout(false);
        this.tableLayoutPanelTop.ResumeLayout(false);
        this.tableLayoutPanelTop.PerformLayout();
        this.tableLayoutPanelMiddle.ResumeLayout(false);
        this.gbDetail.ResumeLayout(false);
        this.tableLayoutPanelDetail.ResumeLayout(false);
        this.tableLayoutPanelDetail.PerformLayout();
        this.flowLayoutPanelButtons.ResumeLayout(false);
        this.statusStrip1.ResumeLayout(false);
        this.statusStrip1.PerformLayout();
        this.ResumeLayout(false);
        this.PerformLayout();
    }

    #endregion
}
