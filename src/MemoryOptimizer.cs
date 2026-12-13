using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MemoryOptimizer
{
    internal class ProcInfo
    {
        public string Name;
        public List<int> Pids = new List<int>();
        public long MemMB;
        public string Category;
        public string Hint;
        public bool IsProtected;
        public int Count { get { return Pids.Count; } }
    }

    public class MainForm : Form
    {
        // ---------------- P/Invoke ----------------
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
            public MEMORYSTATUSEX() { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)); }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        // ---------------- 受保护的进程名 ----------------
        private static readonly HashSet<string> Protected = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "system","idle","registry","memory compression","smss","csrss","wininit","winlogon",
            "services","lsass","lsm","svchost","fontdrvhost","dwm","explorer","sihost","taskhostw",
            "ctfmon","msmpeng","nissrv","securityhealthservice","securityhealthsystray","securityhealth",
            "runtimebroker","shellexperiencehost","searchhost","startmenuexperiencehost","textinputhost",
            "applicationframehost","searchapp","audiodg","spoolsv","wmiprvse","dllhost","conhost",
            "wudfhost","taskmgr","userinit","logonui","winsta","sppsvc","smartscreen","msseces",
            "usocoreworker","wscsvc","sedsvc","sgrmbroker","lsass","securityhealthservice",
            "rtkauduservice64","nvcontainer","nvdisplay.container","igfxem","igfxtray","igfxnor",
            "argus-admin","argus-service","atrustagent","atrustxtunnel","atrusttray","atrustfilereader",
            "lenovovantage","legionzone","lenovoutility","lenovoservice","lscbios","imcontroller",
            "tobialenovoyxx0","platform_runtime_rgb_service",
            "360tray","360sd","360safe","360rp","hipstray","huorong","wsctrl","usysdiag","sysdiag",
            "qqpcrtp","qqpcmgr","avp","avpui","mcafee","nortonsecurity","sophos","ekrn",
            "avastui","avgui","bdagent","kxetray","kxeetray","safemon"
        };

        // ---------------- 控件 ----------------
        private Panel pnlTop, pnlBottom, pnlWarn;
        private Label lblTitle, lblMem, lblSub, lblSel, lblWarn;
        private ProgressBar pbMem;
        private Button btnRefresh, btnKill, btnAll, btnNone;
        private CheckBox chkProtected, chkSmall;
        private DataGridView grid;

        private readonly List<ProcInfo> _items = new List<ProcInfo>();
        private bool _busy = false;
        private bool _isAdmin = false;

        public MainForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            try { _isAdmin = IsAdmin(); } catch { }

            // 标题动态取计算机名，不写死机型
            Text = "内存优化助手  ·  " + SafeMachineName();
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(820, 520);
            Size = new Size(920, 640);
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = Color.FromArgb(245, 246, 248);
            try { Icon = SystemIcons.Application; } catch { }

            BuildTop();
            BuildWarn();
            BuildGrid();
            BuildBottom();

            Controls.Add(grid);
            Controls.Add(pnlBottom);
            Controls.Add(pnlWarn);
            Controls.Add(pnlTop);

            Shown += delegate { RefreshAll(); };
        }

        // ================= 顶部：内存状态 =================
        private void BuildTop()
        {
            pnlTop = new Panel();
            pnlTop.Dock = DockStyle.Top;
            pnlTop.Height = 108;
            pnlTop.BackColor = Color.FromArgb(32, 37, 48);
            pnlTop.Padding = new Padding(18, 12, 18, 10);

            lblTitle = new Label();
            lblTitle.Text = "内存优化助手";
            lblTitle.ForeColor = Color.White;
            lblTitle.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(18, 10);
            pnlTop.Controls.Add(lblTitle);

            btnRefresh = new Button();
            btnRefresh.Text = "刷新";
            btnRefresh.Size = new Size(84, 30);
            btnRefresh.FlatStyle = FlatStyle.Flat;
            btnRefresh.FlatAppearance.BorderColor = Color.FromArgb(90, 100, 120);
            btnRefresh.ForeColor = Color.White;
            btnRefresh.BackColor = Color.FromArgb(52, 59, 74);
            btnRefresh.Cursor = Cursors.Hand;
            btnRefresh.Click += delegate { RefreshAll(); };
            btnRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            pnlTop.Controls.Add(btnRefresh);

            lblMem = new Label();
            lblMem.Text = "正在读取内存状态...";
            lblMem.ForeColor = Color.FromArgb(200, 208, 220);
            lblMem.Font = new Font("Microsoft YaHei UI", 10F);
            lblMem.AutoSize = true;
            lblMem.Location = new Point(20, 46);
            pnlTop.Controls.Add(lblMem);

            pbMem = new ProgressBar();
            pbMem.Location = new Point(20, 76);
            pbMem.Size = new Size(560, 16);
            pbMem.Maximum = 100;
            pbMem.Style = ProgressBarStyle.Continuous;
            pnlTop.Controls.Add(pbMem);

            lblSub = new Label();
            lblSub.Text = "";
            lblSub.ForeColor = Color.FromArgb(160, 170, 185);
            lblSub.Font = new Font("Microsoft YaHei UI", 9F);
            lblSub.AutoSize = true;
            lblSub.Location = new Point(592, 76);
            pnlTop.Controls.Add(lblSub);

            pnlTop.Resize += delegate
            {
                btnRefresh.Left = pnlTop.Width - btnRefresh.Width - 18;
                pbMem.Width = Math.Max(200, pnlTop.Width - 20 - 200);
                lblSub.Left = pbMem.Right + 14;
            };
        }

        // ================= 受限环境警告条 =================
        private void BuildWarn()
        {
            pnlWarn = new Panel();
            pnlWarn.Dock = DockStyle.Top;
            pnlWarn.Height = 40;
            pnlWarn.BackColor = Color.FromArgb(255, 243, 214);
            pnlWarn.Visible = false;

            lblWarn = new Label();
            lblWarn.Dock = DockStyle.Fill;
            lblWarn.TextAlign = ContentAlignment.MiddleLeft;
            lblWarn.Padding = new Padding(16, 0, 12, 0);
            lblWarn.ForeColor = Color.FromArgb(138, 88, 0);
            lblWarn.Font = new Font("Microsoft YaHei UI", 9F);
            lblWarn.Text = "";
            pnlWarn.Controls.Add(lblWarn);
        }

        // ================= 中间：进程列表 =================
        private void BuildGrid()
        {
            grid = new DataGridView();
            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.None;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = true;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.EditMode = DataGridViewEditMode.EditOnEnter;
            grid.ColumnHeadersHeight = 34;
            grid.RowTemplate.Height = 28;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(238, 241, 246);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(60, 68, 82);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(214, 228, 250);
            grid.DefaultCellStyle.SelectionForeColor = Color.Black;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 250, 252);

            var colChk = new DataGridViewCheckBoxColumn();
            colChk.HeaderText = "";
            colChk.Width = 38;
            colChk.FillWeight = 4;
            colChk.SortMode = DataGridViewColumnSortMode.NotSortable;
            grid.Columns.Add(colChk);

            AddTextCol("进程名", 22, DataGridViewContentAlignment.MiddleLeft);
            AddTextCol("实例", 7, DataGridViewContentAlignment.MiddleCenter);
            AddTextCol("内存 MB", 11, DataGridViewContentAlignment.MiddleRight);
            AddTextCol("类别", 15, DataGridViewContentAlignment.MiddleLeft);
            AddTextCol("说明", 41, DataGridViewContentAlignment.MiddleLeft);

            grid.CurrentCellDirtyStateChanged += delegate
            {
                if (grid.IsCurrentCellDirty)
                    grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            grid.CellValueChanged += delegate (object s, DataGridViewCellEventArgs e)
            {
                if (e.ColumnIndex == 0) UpdateSelection();
            };
            grid.CellDoubleClick += delegate (object s, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0) ToggleRow(e.RowIndex);
            };

            pnlBottom = new Panel();
        }

        private void AddTextCol(string header, float weight, DataGridViewContentAlignment align)
        {
            var c = new DataGridViewTextBoxColumn();
            c.HeaderText = header;
            c.FillWeight = weight;
            c.ReadOnly = true;
            c.SortMode = DataGridViewColumnSortMode.NotSortable;
            c.DefaultCellStyle.Alignment = align;
            grid.Columns.Add(c);
        }

        // ================= 底部：操作栏 =================
        private void BuildBottom()
        {
            pnlBottom.Dock = DockStyle.Bottom;
            pnlBottom.Height = 62;
            pnlBottom.BackColor = Color.White;
            pnlBottom.Padding = new Padding(16, 10, 16, 10);

            btnAll = MakeSmallBtn("全选可关闭", 222);
            btnAll.Click += delegate { SetAll(true); };

            btnNone = MakeSmallBtn("取消全选", 316);
            btnNone.Click += delegate { SetAll(false); };

            chkProtected = new CheckBox();
            chkProtected.Text = "显示系统进程";
            chkProtected.AutoSize = true;
            chkProtected.ForeColor = Color.FromArgb(90, 98, 112);
            chkProtected.Location = new Point(420, 21);
            chkProtected.CheckedChanged += delegate { RefreshAll(); };
            pnlBottom.Controls.Add(chkProtected);

            chkSmall = new CheckBox();
            chkSmall.Text = "隐藏小于 20MB 的进程";
            chkSmall.AutoSize = true;
            chkSmall.ForeColor = Color.FromArgb(90, 98, 112);
            chkSmall.Location = new Point(544, 21);
            chkSmall.CheckedChanged += delegate { RefreshAll(); };
            pnlBottom.Controls.Add(chkSmall);

            lblSel = new Label();
            lblSel.Text = "未选择任何进程";
            lblSel.AutoSize = true;
            lblSel.ForeColor = Color.FromArgb(70, 78, 92);
            lblSel.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
            lblSel.Location = new Point(16, 23);
            pnlBottom.Controls.Add(lblSel);

            btnKill = new Button();
            btnKill.Text = "结束选中进程";
            btnKill.Size = new Size(150, 38);
            btnKill.FlatStyle = FlatStyle.Flat;
            btnKill.FlatAppearance.BorderSize = 0;
            btnKill.BackColor = Color.FromArgb(214, 69, 69);
            btnKill.ForeColor = Color.White;
            btnKill.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            btnKill.Cursor = Cursors.Hand;
            btnKill.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnKill.Click += BtnKill_Click;
            pnlBottom.Controls.Add(btnKill);

            pnlBottom.Resize += delegate
            {
                btnKill.Left = pnlBottom.Width - btnKill.Width - 16;
                btnKill.Top = 12;
            };

            pnlBottom.Controls.Add(btnAll);
            pnlBottom.Controls.Add(btnNone);
        }

        private Button MakeSmallBtn(string text, int left)
        {
            var b = new Button();
            b.Text = text;
            b.Size = new Size(88, 28);
            b.Location = new Point(left, 16);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Color.FromArgb(200, 206, 216);
            b.BackColor = Color.FromArgb(248, 249, 251);
            b.ForeColor = Color.FromArgb(70, 78, 92);
            b.Cursor = Cursors.Hand;
            return b;
        }

        // ================= 逻辑：刷新 =================
        private void RefreshAll()
        {
            UpdateMem();
            LoadProcesses();
        }

        private void UpdateMem()
        {
            try
            {
                var m = new MEMORYSTATUSEX();
                if (GlobalMemoryStatusEx(m))
                {
                    double tot = m.ullTotalPhys / 1073741824.0;
                    double avail = m.ullAvailPhys / 1073741824.0;
                    double used = tot - avail;
                    int pct = (int)m.dwMemoryLoad;

                    lblMem.Text = string.Format("物理内存 {0:N1} GB    已用 {1:N1} GB  ({2}%)    可用 {3:N1} GB",
                                                tot, used, pct, avail);
                    pbMem.Value = Math.Min(100, Math.Max(0, pct));

                    string level = pct >= 90 ? "严重紧张，建议尽快清理"
                                 : pct >= 80 ? "偏紧张"
                                 : pct >= 65 ? "正常偏高"
                                 : "充裕";
                    lblSub.Text = "状态：" + level + "  ·  " + (_isAdmin ? "管理员" : "普通权限");
                    lblSub.ForeColor = pct >= 90 ? Color.FromArgb(255, 120, 120)
                                    : pct >= 80 ? Color.FromArgb(255, 190, 90)
                                    : Color.FromArgb(150, 200, 160);
                }
            }
            catch { }
        }

        private void LoadProcesses()
        {
            grid.Rows.Clear();
            _items.Clear();
            int myPid = Process.GetCurrentProcess().Id;
            int mySession = Process.GetCurrentProcess().SessionId;

            var groups = new Dictionary<string, ProcInfo>(StringComparer.OrdinalIgnoreCase);

            Process[] all;
            try { all = Process.GetProcesses(); }
            catch { return; }

            // ---- 受限环境检测 ----
            // 正常的 Windows 有数百个进程。若这里只能看到极少数，
            // 说明本程序被安全软件（零信任 / 特权管控）放进了受限的进程视图，
            // 此时用户看到的列表是不完整的，必须明确告知。
            try
            {
                if (all.Length < 60)
                {
                    pnlWarn.Visible = true;
                    lblWarn.Text = "⚠ 当前仅能访问 " + all.Length + " 个进程（正常应有数百个）。"
                                 + "本程序可能被安全软件隔离 —— 请右键『以管理员身份运行』，"
                                 + "或将其加入安全软件的信任名单。";
                }
                else
                {
                    pnlWarn.Visible = false;
                }
            }
            catch { }

            foreach (var p in all)
            {
                try
                {
                    if (p.Id == myPid) continue;
                    if (p.SessionId != mySession) continue;      // 排除 Session 0 系统进程

                    long ws = p.WorkingSet64;
                    long mb = ws / (1024 * 1024);
                    string name = p.ProcessName;
                    bool prot = Protected.Contains(name) || IsWindowsPath(p);

                    if (!chkProtected.Checked && prot) continue;
                    if (chkSmall.Checked && mb < 20) continue;

                    ProcInfo info;
                    if (!groups.TryGetValue(name, out info))
                    {
                        info = new ProcInfo();
                        info.Name = name;
                        info.IsProtected = prot;
                        info.Category = Categorize(name);
                        info.Hint = HintFor(info.Category, prot);
                        groups[name] = info;
                    }
                    info.Pids.Add(p.Id);
                    info.MemMB += mb;
                }
                catch { }
                finally { try { p.Dispose(); } catch { } }
            }

            _items.AddRange(groups.Values.OrderByDescending(x => x.MemMB));

            grid.SuspendLayout();
            foreach (var it in _items)
            {
                int idx = grid.Rows.Add();
                var row = grid.Rows[idx];
                row.Cells[0].Value = false;
                row.Cells[1].Value = it.Name;
                row.Cells[2].Value = it.Count.ToString();
                row.Cells[3].Value = it.MemMB.ToString("N0");
                row.Cells[4].Value = it.Category;
                row.Cells[5].Value = it.Hint;
                row.Tag = it;

                if (it.IsProtected)
                {
                    row.Cells[0].ReadOnly = true;
                    row.Cells[0].Style.BackColor = Color.FromArgb(238, 238, 238);
                    row.DefaultCellStyle.ForeColor = Color.FromArgb(150, 155, 165);
                }
            }
            grid.ResumeLayout();
            UpdateSelection();
        }

        // ================= 通用性辅助（不绑定具体机器）=================
        private static bool IsAdmin()
        {
            try
            {
                var id = System.Security.Principal.WindowsIdentity.GetCurrent();
                var pr = new System.Security.Principal.WindowsPrincipal(id);
                return pr.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        private static string SafeMachineName()
        {
            try
            {
                string n = Environment.MachineName;
                return string.IsNullOrEmpty(n) ? "本机" : n;
            }
            catch { return "本机"; }
        }

        // 凡路径落在 Windows 目录下的进程，一律视为系统组件并加锁保护
        private static bool IsWindowsPath(Process p)
        {
            try
            {
                string path = p.MainModule.FileName;
                if (string.IsNullOrEmpty(path)) return false;
                string lp = path.ToLowerInvariant();
                return lp.StartsWith(@"c:\windows\")
                    || lp.Contains(@"\windows\system32\")
                    || lp.Contains(@"\windows\syswow64\")
                    || lp.Contains(@"\windows\winsxs\")
                    || lp.Contains(@"\windows\servicing\");
            }
            catch { return false; }
        }

        private static string Categorize(string name)        {
            string n = name.ToLower();
            if (n.Contains("weixin") || n.Contains("wechat") || n.Contains("wxwork")) return "微信";
            if (n == "qq" || n.Contains("qqex") || n.Contains("tencent")) return "QQ";
            if (n.Contains("dingtalk") || n.Contains("dingding")) return "钉钉";
            if (n.Contains("chrome") || n.Contains("msedge") || n.Contains("firefox")
                || n.Contains("360se") || n.Contains("qqbrowser") || n.Contains("opera")) return "浏览器";
            if (n.Contains("sldworks") || n.Contains("ugraf") || n == "nx" || n.Contains("ugii")
                || n.Contains("acad") || n.Contains("hypermill") || n.Contains("hmill")
                || n.Contains("blender") || n.Contains("inventor") || n.Contains("catia")
                || n.Contains("creo") || n.Contains("solidworks")) return "CAD/工程";
            if (n.Contains("winword") || n == "excel" || n.Contains("powerpnt")
                || n.Contains("wps") || n == "et" || n.Contains("onenote") || n.Contains("outlook")) return "办公";
            if (n.Contains("ollama")) return "本地AI";
            if (n.Contains("code") || n.Contains("devenv") || n.Contains("pycharm")
                || n.Contains("idea") || n.Contains("webstorm") || n.Contains("goland")
                || n.Contains("pycharm") || n.Contains("clion")) return "开发工具";
            if (n.Contains("steam") || n.Contains("epic") || n.Contains("wegame")
                || n.Contains("battle.net") || n.Contains("uplay")) return "游戏平台";
            if (n.Contains("deepseek")) return "AI助手";
            if (n.Contains("defender") || n.Contains("security")) return "安全";
            return "其他";
        }

        private static string HintFor(string cat, bool prot)
        {
            if (prot) return "系统 / 安全 / 驱动相关，不建议关闭（已锁定）";
            switch (cat)
            {
                case "微信": return "聊天软件。建议先在托盘右键「退出」，否则可能收不到消息";
                case "QQ": return "聊天软件。关闭后收不到消息";
                case "钉钉": return "办公通讯。关闭后收不到消息";
                case "浏览器": return "关闭会丢失未保存的标签页 / 登录状态";
                case "CAD/工程": return "⚠ 工程软件！关闭会丢失未保存的模型或刀路";
                case "办公": return "⚠ 关闭会丢失未保存的文档";
                case "本地AI": return "本地大模型服务，不用时可关闭，能省内存";
                case "开发工具": return "⚠ 关闭会丢失未保存的代码";
                case "游戏平台": return "游戏启动器，可安全关闭";
                case "AI助手": return "关闭会中断当前 AI 会话";
                case "安全": return "安全软件，建议保留";
                default: return "普通程序，可关闭";
            }
        }

        // ================= 逻辑：选择 =================
        private void ToggleRow(int rowIndex)
        {
            var it = grid.Rows[rowIndex].Tag as ProcInfo;
            if (it == null || it.IsProtected) return;
            var cell = grid.Rows[rowIndex].Cells[0];
            cell.Value = !(cell.Value is bool && (bool)cell.Value);
            UpdateSelection();
        }

        private void SetAll(bool value)
        {
            foreach (DataGridViewRow row in grid.Rows)
            {
                var it = row.Tag as ProcInfo;
                if (it == null || it.IsProtected) continue;
                row.Cells[0].Value = value;
            }
            UpdateSelection();
        }

        private void UpdateSelection()
        {
            long totalMB = 0;
            int cnt = 0;
            foreach (DataGridViewRow row in grid.Rows)
            {
                var it = row.Tag as ProcInfo;
                if (it == null || it.IsProtected) continue;
                bool sel = row.Cells[0].Value is bool && (bool)row.Cells[0].Value;
                if (sel) { cnt++; totalMB += it.MemMB; }
            }

            if (cnt == 0)
            {
                lblSel.Text = "未选择任何进程";
                lblSel.ForeColor = Color.FromArgb(120, 128, 142);
                btnKill.Enabled = false;
                btnKill.BackColor = Color.FromArgb(200, 200, 200);
            }
            else
            {
                lblSel.Text = string.Format("已选 {0} 项  ·  预计释放 {1:N0} MB", cnt, totalMB);
                lblSel.ForeColor = Color.FromArgb(38, 120, 68);
                btnKill.Enabled = !_busy;
                btnKill.BackColor = Color.FromArgb(214, 69, 69);
            }
            lblSel.Visible = true;
        }

        // ================= 逻辑：结束进程 =================
        private async void BtnKill_Click(object sender, EventArgs e)
        {
            if (_busy) return;

            var targets = new List<ProcInfo>();
            foreach (DataGridViewRow row in grid.Rows)
            {
                var it = row.Tag as ProcInfo;
                if (it == null || it.IsProtected) continue;
                if (row.Cells[0].Value is bool && (bool)row.Cells[0].Value) targets.Add(it);
            }
            if (targets.Count == 0) return;

            long totalMB = targets.Sum(t => t.MemMB);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine(string.Format("将结束 {0} 个程序，预计释放约 {1:N0} MB 内存：", targets.Count, totalMB));
            sb.AppendLine();
            int show = Math.Min(12, targets.Count);
            for (int i = 0; i < show; i++)
                sb.AppendLine(string.Format("   • {0}  ({1:N0} MB, {2} 个实例)", targets[i].Name, targets[i].MemMB, targets[i].Count));
            if (targets.Count > show) sb.AppendLine(string.Format("   ... 另外 {0} 个", targets.Count - show));
            sb.AppendLine();
            sb.AppendLine("⚠ 程序里未保存的工作会丢失！");
            sb.AppendLine("确定要继续吗？");

            var dr = MessageBox.Show(this, sb.ToString(), "确认结束进程",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (dr != DialogResult.Yes) return;

            _busy = true;
            btnKill.Enabled = false;
            btnKill.Text = "正在结束...";

            int okCount = 0, failCount = 0;
            var fails = new List<string>();

            await Task.Run(delegate
            {
                foreach (var t in targets)
                {
                    foreach (int pid in t.Pids)
                    {
                        try
                        {
                            using (var p = Process.GetProcessById(pid))
                            {
                                // 优先优雅关闭（给程序保存的机会），再强制结束
                                bool graceful = false;
                                try
                                {
                                    if (p.MainWindowHandle != IntPtr.Zero)
                                    {
                                        graceful = p.CloseMainWindow();
                                        if (graceful && p.WaitForExit(2500)) { okCount++; continue; }
                                    }
                                }
                                catch { }

                                p.Kill();
                                if (p.WaitForExit(3000)) okCount++;
                                else { failCount++; fails.Add(t.Name + "：结束超时"); }
                            }
                        }
                        catch (Exception ex)
                        {
                            failCount++;
                            string msg = ex.Message;
                            if (ex is System.ComponentModel.Win32Exception && msg.IndexOf("拒绝访问") >= 0)
                                msg = "权限不足（可能需要以管理员身份运行）";
                            else if (msg.IndexOf("找不到") >= 0 || msg.IndexOf("not found") >= 0)
                                msg = "进程已退出";
                            fails.Add(t.Name + "：" + msg);
                        }
                    }
                }
            });

            _busy = false;
            btnKill.Text = "结束选中进程";

            UpdateMem();
            LoadProcesses();

            if (failCount == 0)
            {
                MessageBox.Show(this, string.Format("已成功结束 {0} 个进程。\n\n内存状态已更新。", okCount),
                    "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                var sb2 = new System.Text.StringBuilder();
                sb2.AppendLine(string.Format("成功 {0} 个，失败 {1} 个。", okCount, failCount));
                sb2.AppendLine();
                int n = Math.Min(8, fails.Count);
                for (int i = 0; i < n; i++) sb2.AppendLine(" · " + fails[i]);
                if (fails.Count > n) sb2.AppendLine(string.Format(" · ... 另外 {0} 条", fails.Count - n));
                sb2.AppendLine();
                sb2.AppendLine("提示：部分进程需要管理员权限才能结束。");
                MessageBox.Show(this, sb2.ToString(), "部分完成",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
