using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ZteOnuWindows
{
    internal sealed class MainForm : Form
    {
        private readonly ZteRunner _runner = new ZteRunner();
        private float _scale = 1f;

        // Colors (Fluent light palette)
        private static readonly Color BgCanvas = Color.FromArgb(243, 246, 250);
        private static readonly Color CardBg = Color.White;
        private static readonly Color CardBorder = Color.FromArgb(218, 226, 238);
        private static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);
        private static readonly Color TextMuted = Color.FromArgb(90, 104, 124);
        private static readonly Color AccentBlue = Color.FromArgb(37, 99, 235);
        private static readonly Color AccentBlueHover = Color.FromArgb(29, 78, 216);
        private static readonly Color DangerRed = Color.FromArgb(220, 38, 38);
        private static readonly Color ConsoleBg = Color.FromArgb(15, 23, 42);
        private static readonly Color ConsoleFg = Color.FromArgb(226, 232, 240);

        // Header controls
        private Label _lblTitle;
        private Label _lblSubtitle;
        private Label _lblStatus;
        private Button _btnLang;

        // Card 1: Connection & Auth
        private Label _lblCardConn;
        private Label _lblIp;
        private TextBox _txtIp;
        private Label _lblHttpPort;
        private NumericUpDown _numHttpPort;
        private Label _lblTelnetPort;
        private NumericUpDown _numTelnetPort;
        private Label _lblUser;
        private TextBox _txtUser;
        private Label _lblPass;
        private TextBox _txtPass;
        private Button _btnTogglePass;

        // Card 2: Protocol & Network
        private Label _lblCardNet;
        private Label _lblProof;
        private ComboBox _cmbProof;
        private Label _lblIface;
        private ComboBox _cmbIface;
        private Button _btnRefreshNic;
        private Label _lblMac;
        private TextBox _txtMac;

        // Card 3: Mode
        private Label _lblCardMode;
        private RadioButton _radTemp;
        private RadioButton _radPermNoReboot;
        private RadioButton _radPermReboot;

        // Action Bar
        private Button _btnRun;
        private Button _btnCopyCli;
        private Button _btnTelnet;
        private Button _btnClearLog;

        // Console Card
        private Label _lblConsoleTitle;
        private TextBox _txtLog;

        private string _statusState = "ready"; // ready, running, ok, fail

        public MainForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            using (Graphics g = CreateGraphics())
            {
                _scale = g.DpiX / 96f;
            }

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
            }

            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgCanvas;
            ForeColor = TextPrimary;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            ClientSize = new Size(S(680), S(690));

            BuildUi();
            ApplyLanguage();
            LoadNetworkAdapters();
            AppendWelcome();
            ZteRunner.EnsureSelfInstalledAndShortcut(AppendLog);

            FormClosing += delegate(object sender, FormClosingEventArgs e)
            {
                if (_runner.IsRunning)
                {
                    _runner.Stop();
                }
            };
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _scale);
        }

        private Panel CreateCard(int x, int y, int w, int h)
        {
            Panel p = new Panel();
            p.Location = new Point(S(x), S(y));
            p.Size = new Size(S(w), S(h));
            p.BackColor = CardBg;
            p.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen pen = new Pen(CardBorder, 1f))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                }
            };
            Controls.Add(p);
            return p;
        }

        private Button CreateStyledButton(int x, int y, int w, int h, bool primary)
        {
            Button btn = new Button();
            btn.Location = new Point(S(x), S(y));
            btn.Size = new Size(S(w), S(h));
            btn.FlatStyle = FlatStyle.Flat;
            btn.Cursor = Cursors.Hand;
            btn.Font = new Font("Segoe UI", 9.5f, primary ? FontStyle.Bold : FontStyle.Regular);
            if (primary)
            {
                btn.BackColor = AccentBlue;
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = AccentBlueHover;
            }
            else
            {
                btn.BackColor = Color.White;
                btn.ForeColor = TextPrimary;
                btn.FlatAppearance.BorderSize = 1;
                btn.FlatAppearance.BorderColor = CardBorder;
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(241, 245, 249);
            }
            return btn;
        }

        private void BuildUi()
        {
            // Header
            Panel header = CreateCard(16, 14, 648, 66);

            _lblTitle = new Label();
            _lblTitle.Location = new Point(S(16), S(10));
            _lblTitle.Size = new Size(S(360), S(26));
            _lblTitle.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
            _lblTitle.ForeColor = TextPrimary;
            header.Controls.Add(_lblTitle);

            _lblSubtitle = new Label();
            _lblSubtitle.Location = new Point(S(16), S(38));
            _lblSubtitle.Size = new Size(S(420), S(20));
            _lblSubtitle.Font = new Font("Segoe UI", 8.8f, FontStyle.Regular);
            _lblSubtitle.ForeColor = TextMuted;
            header.Controls.Add(_lblSubtitle);

            _lblStatus = new Label();
            _lblStatus.Location = new Point(S(456), S(19));
            _lblStatus.Size = new Size(S(98), S(28));
            _lblStatus.TextAlign = ContentAlignment.MiddleCenter;
            _lblStatus.Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            header.Controls.Add(_lblStatus);

            _btnLang = CreateStyledButton(562, 19, 72, 28, false);
            _btnLang.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _btnLang.Click += delegate
            {
                I18n.Current = I18n.Current == UiLang.Zh ? UiLang.En : UiLang.Zh;
                string prevIface = GetSelectedIfaceName();
                ApplyLanguage();
                LoadNetworkAdapters(prevIface);
            };
            header.Controls.Add(_btnLang);

            // Card 1: Connection & Auth
            Panel cardConn = CreateCard(16, 92, 648, 118);

            _lblCardConn = new Label();
            _lblCardConn.Location = new Point(S(14), S(10));
            _lblCardConn.Size = new Size(S(300), S(20));
            _lblCardConn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _lblCardConn.ForeColor = AccentBlue;
            cardConn.Controls.Add(_lblCardConn);

            // Row 1: IP, HTTP Port, Telnet Port
            _lblIp = new Label();
            _lblIp.Location = new Point(S(14), S(40));
            _lblIp.Size = new Size(S(78), S(22));
            _lblIp.TextAlign = ContentAlignment.MiddleLeft;
            cardConn.Controls.Add(_lblIp);

            _txtIp = new TextBox();
            _txtIp.Location = new Point(S(94), S(38));
            _txtIp.Size = new Size(S(156), S(25));
            _txtIp.Text = "192.168.1.1";
            cardConn.Controls.Add(_txtIp);

            _lblHttpPort = new Label();
            _lblHttpPort.Location = new Point(S(266), S(40));
            _lblHttpPort.Size = new Size(S(82), S(22));
            _lblHttpPort.TextAlign = ContentAlignment.MiddleLeft;
            cardConn.Controls.Add(_lblHttpPort);

            _numHttpPort = new NumericUpDown();
            _numHttpPort.Location = new Point(S(350), S(38));
            _numHttpPort.Size = new Size(S(84), S(25));
            _numHttpPort.Minimum = 1;
            _numHttpPort.Maximum = 65535;
            _numHttpPort.Value = 8080;
            cardConn.Controls.Add(_numHttpPort);

            _lblTelnetPort = new Label();
            _lblTelnetPort.Location = new Point(S(450), S(40));
            _lblTelnetPort.Size = new Size(S(96), S(22));
            _lblTelnetPort.TextAlign = ContentAlignment.MiddleLeft;
            cardConn.Controls.Add(_lblTelnetPort);

            _numTelnetPort = new NumericUpDown();
            _numTelnetPort.Location = new Point(S(548), S(38));
            _numTelnetPort.Size = new Size(S(84), S(25));
            _numTelnetPort.Minimum = 1;
            _numTelnetPort.Maximum = 65535;
            _numTelnetPort.Value = 23;
            cardConn.Controls.Add(_numTelnetPort);

            // Row 2: User, Password
            _lblUser = new Label();
            _lblUser.Location = new Point(S(14), S(78));
            _lblUser.Size = new Size(S(78), S(22));
            _lblUser.TextAlign = ContentAlignment.MiddleLeft;
            cardConn.Controls.Add(_lblUser);

            _txtUser = new TextBox();
            _txtUser.Location = new Point(S(94), S(76));
            _txtUser.Size = new Size(S(190), S(25));
            _txtUser.Text = "telecomadmin";
            cardConn.Controls.Add(_txtUser);

            _lblPass = new Label();
            _lblPass.Location = new Point(S(302), S(78));
            _lblPass.Size = new Size(S(78), S(22));
            _lblPass.TextAlign = ContentAlignment.MiddleLeft;
            cardConn.Controls.Add(_lblPass);

            _txtPass = new TextBox();
            _txtPass.Location = new Point(S(382), S(76));
            _txtPass.Size = new Size(S(186), S(25));
            _txtPass.Text = "nE7jA%5m";
            _txtPass.UseSystemPasswordChar = true;
            cardConn.Controls.Add(_txtPass);

            _btnTogglePass = CreateStyledButton(574, 75, 58, 26, false);
            _btnTogglePass.Font = new Font("Segoe UI", 8.3f, FontStyle.Regular);
            _btnTogglePass.Click += delegate
            {
                _txtPass.UseSystemPasswordChar = !_txtPass.UseSystemPasswordChar;
                UpdatePassToggleText();
            };
            cardConn.Controls.Add(_btnTogglePass);

            // Card 2: Protocol & Network
            Panel cardNet = CreateCard(16, 222, 648, 122);

            _lblCardNet = new Label();
            _lblCardNet.Location = new Point(S(14), S(10));
            _lblCardNet.Size = new Size(S(360), S(20));
            _lblCardNet.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _lblCardNet.ForeColor = AccentBlue;
            cardNet.Controls.Add(_lblCardNet);

            // Row 1: Network Interface
            _lblIface = new Label();
            _lblIface.Location = new Point(S(14), S(40));
            _lblIface.Size = new Size(S(96), S(22));
            _lblIface.TextAlign = ContentAlignment.MiddleLeft;
            cardNet.Controls.Add(_lblIface);

            _cmbIface = new ComboBox();
            _cmbIface.Location = new Point(S(112), S(38));
            _cmbIface.Size = new Size(S(454), S(25));
            _cmbIface.DropDownStyle = ComboBoxStyle.DropDownList;
            cardNet.Controls.Add(_cmbIface);

            _btnRefreshNic = CreateStyledButton(574, 37, 58, 26, false);
            _btnRefreshNic.Font = new Font("Segoe UI", 8.3f, FontStyle.Regular);
            _btnRefreshNic.Click += delegate
            {
                LoadNetworkAdapters(GetSelectedIfaceName());
            };
            cardNet.Controls.Add(_btnRefreshNic);

            // Row 2: Proof Profile + Custom MAC
            _lblProof = new Label();
            _lblProof.Location = new Point(S(14), S(78));
            _lblProof.Size = new Size(S(96), S(22));
            _lblProof.TextAlign = ContentAlignment.MiddleLeft;
            cardNet.Controls.Add(_lblProof);

            _cmbProof = new ComboBox();
            _cmbProof.Location = new Point(S(112), S(76));
            _cmbProof.Size = new Size(S(216), S(25));
            _cmbProof.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbProof.Items.Add("rerand22");
            _cmbProof.Items.Add("rerand34");
            _cmbProof.SelectedIndex = 0;
            cardNet.Controls.Add(_cmbProof);

            _lblMac = new Label();
            _lblMac.Location = new Point(S(344), S(78));
            _lblMac.Size = new Size(S(98), S(22));
            _lblMac.TextAlign = ContentAlignment.MiddleLeft;
            cardNet.Controls.Add(_lblMac);

            _txtMac = new TextBox();
            _txtMac.Location = new Point(S(444), S(76));
            _txtMac.Size = new Size(S(188), S(25));
            cardNet.Controls.Add(_txtMac);

            // Card 3: Telnet Mode
            Panel cardMode = CreateCard(16, 356, 648, 86);

            _lblCardMode = new Label();
            _lblCardMode.Location = new Point(S(14), S(10));
            _lblCardMode.Size = new Size(S(360), S(20));
            _lblCardMode.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _lblCardMode.ForeColor = AccentBlue;
            cardMode.Controls.Add(_lblCardMode);

            _radTemp = new RadioButton();
            _radTemp.Location = new Point(S(16), S(38));
            _radTemp.Size = new Size(S(186), S(34));
            _radTemp.Checked = true;
            cardMode.Controls.Add(_radTemp);

            _radPermNoReboot = new RadioButton();
            _radPermNoReboot.Location = new Point(S(208), S(38));
            _radPermNoReboot.Size = new Size(S(222), S(34));
            cardMode.Controls.Add(_radPermNoReboot);

            _radPermReboot = new RadioButton();
            _radPermReboot.Location = new Point(S(436), S(38));
            _radPermReboot.Size = new Size(S(202), S(34));
            cardMode.Controls.Add(_radPermReboot);

            // Action Buttons Row
            _btnRun = CreateStyledButton(16, 454, 198, 38, true);
            _btnRun.Click += OnRunClick;
            Controls.Add(_btnRun);

            _btnTelnet = CreateStyledButton(226, 454, 146, 38, false);
            _btnTelnet.Click += OnLaunchTelnetClick;
            Controls.Add(_btnTelnet);

            _btnCopyCli = CreateStyledButton(384, 454, 144, 38, false);
            _btnCopyCli.Click += OnCopyCliClick;
            Controls.Add(_btnCopyCli);

            _btnClearLog = CreateStyledButton(540, 454, 124, 38, false);
            _btnClearLog.Click += delegate { _txtLog.Clear(); };
            Controls.Add(_btnClearLog);

            // Console Card
            Panel cardConsole = CreateCard(16, 504, 648, 172);

            _lblConsoleTitle = new Label();
            _lblConsoleTitle.Location = new Point(S(14), S(8));
            _lblConsoleTitle.Size = new Size(S(300), S(20));
            _lblConsoleTitle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _lblConsoleTitle.ForeColor = TextMuted;
            cardConsole.Controls.Add(_lblConsoleTitle);

            _txtLog = new TextBox();
            _txtLog.Location = new Point(S(12), S(32));
            _txtLog.Size = new Size(S(624), S(128));
            _txtLog.Multiline = true;
            _txtLog.ReadOnly = true;
            _txtLog.ScrollBars = ScrollBars.Vertical;
            _txtLog.BackColor = ConsoleBg;
            _txtLog.ForeColor = ConsoleFg;
            _txtLog.BorderStyle = BorderStyle.FixedSingle;
            _txtLog.Font = new Font("Consolas", 9.2f, FontStyle.Regular);
            cardConsole.Controls.Add(_txtLog);
        }

        private void ApplyLanguage()
        {
            Text = I18n.T("ZteOnu.Windows · 中兴光猫 Telnet 开启工具", "ZteOnu.Windows · ZTE ONU Telnet Enabler");
            _lblTitle.Text = "ZteOnu.Windows";
            _lblSubtitle.Text = I18n.T(
                "中兴光猫 webFac 工厂 / Telnet 一键开启工具（支持 V1 / V2 / V3 / MIPS）",
                "ZTE ONU webFac Factory & Telnet Enabler (V1 / V2 / V3 / MIPS)");
            _btnLang.Text = I18n.Current == UiLang.Zh ? "English" : "中文";

            _lblCardConn.Text = I18n.T("连接与认证", "Connection & Authentication");
            _lblIp.Text = I18n.T("光猫 IP", "ONU IP");
            _lblHttpPort.Text = I18n.T("HTTP 端口", "HTTP Port");
            _lblTelnetPort.Text = I18n.T("Telnet 端口", "Telnet Port");
            _lblUser.Text = I18n.T("管理员账号", "Username");
            _lblPass.Text = I18n.T("认证密码", "Password");
            UpdatePassToggleText();

            _lblCardNet.Text = I18n.T("网络接口与协议参数", "Network Interface & Protocol");
            _lblIface.Text = I18n.T("绑定网卡", "Interface");
            _btnRefreshNic.Text = I18n.T("刷新", "Refresh");
            _lblProof.Text = I18n.T("V3 Proof 布局", "V3 Proof");
            _lblMac.Text = I18n.T("自定义 MAC", "Custom MAC");

            int proofIdx = _cmbProof.SelectedIndex < 0 ? 0 : _cmbProof.SelectedIndex;
            _cmbProof.Items.Clear();
            _cmbProof.Items.Add(I18n.T("rerand22（2024/2025 固件）", "rerand22 (2024/2025 FW)"));
            _cmbProof.Items.Add(I18n.T("rerand34（2026 固件）", "rerand34 (2026 FW)"));
            _cmbProof.SelectedIndex = proofIdx;

            _lblCardMode.Text = I18n.T("Telnet 开启模式", "Telnet Mode");
            _radTemp.Text = I18n.T("仅临时 Telnet\n验证临时凭证并输出", "Temp Telnet Only\nVerify & print credentials");
            _radPermNoReboot.Text = I18n.T("永久 Telnet（免重启）\nroot / Zte521 · 原地重启服务", "Permanent (No Reboot)\nroot / Zte521 · restart telnetd");
            _radPermReboot.Text = I18n.T("永久 Telnet（重启生效）\nroot / Zte521 · 重启光猫", "Permanent (Reboot)\nroot / Zte521 · reboot ONU");

            UpdateRunButtonText();
            _btnTelnet.Text = I18n.T("打开 Telnet", "Launch Telnet");
            _btnCopyCli.Text = I18n.T("复制命令行", "Copy CLI");
            _btnClearLog.Text = I18n.T("清空日志", "Clear Log");
            _lblConsoleTitle.Text = I18n.T("运行日志（实时输出）", "Live Output Console");

            UpdateStatusBadge(_statusState);
        }

        private void UpdatePassToggleText()
        {
            _btnTogglePass.Text = _txtPass.UseSystemPasswordChar
                ? I18n.T("显示", "Show")
                : I18n.T("隐藏", "Hide");
        }

        private void UpdateRunButtonText()
        {
            if (_runner.IsRunning)
            {
                _btnRun.Text = I18n.T("停止执行", "Stop");
                _btnRun.BackColor = DangerRed;
                _btnRun.FlatAppearance.MouseOverBackColor = Color.FromArgb(185, 28, 28);
            }
            else
            {
                _btnRun.Text = I18n.T("一键开启 Telnet", "Start Unlock");
                _btnRun.BackColor = AccentBlue;
                _btnRun.FlatAppearance.MouseOverBackColor = AccentBlueHover;
            }
        }

        private void UpdateStatusBadge(string state)
        {
            _statusState = state;
            if (state == "running")
            {
                _lblStatus.Text = I18n.T("运行中…", "Running...");
                _lblStatus.BackColor = Color.FromArgb(219, 234, 254);
                _lblStatus.ForeColor = Color.FromArgb(29, 78, 216);
            }
            else if (state == "ok")
            {
                _lblStatus.Text = I18n.T("已开启", "Success");
                _lblStatus.BackColor = Color.FromArgb(220, 252, 231);
                _lblStatus.ForeColor = Color.FromArgb(21, 128, 61);
            }
            else if (state == "fail")
            {
                _lblStatus.Text = I18n.T("执行失败", "Failed");
                _lblStatus.BackColor = Color.FromArgb(254, 226, 226);
                _lblStatus.ForeColor = Color.FromArgb(185, 28, 28);
            }
            else
            {
                _lblStatus.Text = I18n.T("就绪", "Ready");
                _lblStatus.BackColor = Color.FromArgb(241, 245, 249);
                _lblStatus.ForeColor = TextMuted;
            }
        }

        private string GetSelectedIfaceName()
        {
            NicItem item = _cmbIface.SelectedItem as NicItem;
            return item != null ? item.Name : "";
        }

        private void LoadNetworkAdapters(string selectName = "")
        {
            List<NicItem> items = ZteRunner.GetNetworkAdapters(I18n.Current == UiLang.Zh);
            _cmbIface.Items.Clear();
            int selIdx = 0;
            for (int i = 0; i < items.Count; i++)
            {
                _cmbIface.Items.Add(items[i]);
                if (!string.IsNullOrEmpty(selectName) && items[i].Name == selectName)
                {
                    selIdx = i;
                }
            }
            if (_cmbIface.Items.Count > 0)
            {
                _cmbIface.SelectedIndex = selIdx;
            }
        }

        private RunOptions CollectOptions()
        {
            int mode = 0;
            if (_radPermNoReboot.Checked) mode = 1;
            else if (_radPermReboot.Checked) mode = 2;

            return new RunOptions
            {
                Ip = _txtIp.Text.Trim(),
                HttpPort = (int)_numHttpPort.Value,
                TelnetPort = (int)_numTelnetPort.Value,
                User = _txtUser.Text.Trim(),
                Password = _txtPass.Text,
                Proof = _cmbProof.SelectedIndex == 1 ? "rerand34" : "rerand22",
                Iface = GetSelectedIfaceName(),
                CustomMac = _txtMac.Text.Trim(),
                Mode = mode
            };
        }

        private void AppendLog(string line)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(AppendLog), line);
                return;
            }
            if (_txtLog.TextLength > 0)
            {
                _txtLog.AppendText(Environment.NewLine);
            }
            _txtLog.AppendText(line);
            _txtLog.SelectionStart = _txtLog.TextLength;
            _txtLog.ScrollToCaret();
        }

        private void AppendWelcome()
        {
            AppendLog(I18n.T(
                "[提示] 已内置 Septrum101/zteOnu 核心，配置参数后点击「一键开启 Telnet」即可执行。",
                "[Info] Embedded Septrum101/zteOnu core ready. Configure parameters and click 'Start Unlock'."));
        }

        private void SetInputsEnabled(bool enabled)
        {
            _txtIp.Enabled = enabled;
            _numHttpPort.Enabled = enabled;
            _numTelnetPort.Enabled = enabled;
            _txtUser.Enabled = enabled;
            _txtPass.Enabled = enabled;
            _cmbIface.Enabled = enabled;
            _btnRefreshNic.Enabled = enabled;
            _cmbProof.Enabled = enabled;
            _txtMac.Enabled = enabled;
            _radTemp.Enabled = enabled;
            _radPermNoReboot.Enabled = enabled;
            _radPermReboot.Enabled = enabled;
        }

        private void OnRunClick(object sender, EventArgs e)
        {
            if (_runner.IsRunning)
            {
                _runner.Stop();
                AppendLog(I18n.T("[操作] 已手动停止任务。", "[Action] Task stopped by user."));
                return;
            }

            RunOptions opt = CollectOptions();
            if (string.IsNullOrEmpty(opt.Ip))
            {
                MessageBox.Show(
                    I18n.T("请输入光猫 IP 地址。", "Please enter the ONU IP address."),
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            string cliArgs = ZteRunner.BuildArguments(opt);
            AppendLog("");
            AppendLog(string.Format("[{0}] > zteonu.exe {1}", DateTime.Now.ToString("HH:mm:ss"), cliArgs));

            SetInputsEnabled(false);
            UpdateStatusBadge("running");
            UpdateRunButtonText();

            try
            {
                _runner.Start(
                    opt,
                    delegate(string line) { AppendLog(line); },
                    delegate(int exitCode)
                    {
                        BeginInvoke(new Action(delegate
                        {
                            SetInputsEnabled(true);
                            UpdateRunButtonText();
                            if (exitCode == 0)
                            {
                                UpdateStatusBadge("ok");
                                AppendLog(I18n.T(
                                    "[完成] 执行成功！如已开启永久 Telnet，默认凭据为 root / Zte521。",
                                    "[Done] Succeeded! Permanent Telnet credentials (if enabled): root / Zte521."));
                            }
                            else
                            {
                                UpdateStatusBadge("fail");
                                AppendLog(string.Format(
                                    I18n.T("[失败] 进程退出，返回码：{0}", "[Failed] Process exited with code: {0}"),
                                    exitCode));
                            }
                        }));
                    });
                UpdateRunButtonText();
            }
            catch (Exception ex)
            {
                SetInputsEnabled(true);
                UpdateRunButtonText();
                UpdateStatusBadge("fail");
                AppendLog("[Error] " + ex.Message);
            }
        }

        private void OnCopyCliClick(object sender, EventArgs e)
        {
            RunOptions opt = CollectOptions();
            string cmd = "zteonu.exe " + ZteRunner.BuildArguments(opt);
            try
            {
                Clipboard.SetText(cmd);
                AppendLog(I18n.T("[剪贴板] 已复制命令：", "[Clipboard] Copied: ") + cmd);
            }
            catch (Exception ex)
            {
                AppendLog("[Error] " + ex.Message);
            }
        }

        private void OnLaunchTelnetClick(object sender, EventArgs e)
        {
            string ip = _txtIp.Text.Trim();
            int port = (int)_numTelnetPort.Value;
            if (string.IsNullOrEmpty(ip)) ip = "192.168.1.1";

            string telnetExe = Path.Combine(Environment.SystemDirectory, "telnet.exe");
            if (!File.Exists(telnetExe))
            {
                string cmd = string.Format("telnet {0} {1}", ip, port);
                try { Clipboard.SetText(cmd); } catch { }
                MessageBox.Show(
                    I18n.T(
                        "当前系统未启用 Windows Telnet 客户端，已将连接命令复制到剪贴板：\n" + cmd + "\n\n你也可以在「启用或关闭 Windows 功能」中勾选 Telnet Client，或使用 PuTTY / MobaXterm / PowerShell 连接。",
                        "Windows Telnet Client is not enabled on this PC. The command has been copied to clipboard:\n" + cmd + "\n\nEnable 'Telnet Client' in Windows Features, or use PuTTY / MobaXterm."),
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            try
            {
                Process.Start("cmd.exe", string.Format("/k telnet {0} {1}", ip, port));
            }
            catch (Exception ex)
            {
                AppendLog("[Error] " + ex.Message);
            }
        }
    }
}
