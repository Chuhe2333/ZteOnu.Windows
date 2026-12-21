using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;

namespace ZteOnuWindows
{
    internal sealed class NicItem
    {
        public string Name;
        public string Display;
        public string Mac;
        public string Ip;

        public override string ToString()
        {
            return Display;
        }
    }

    internal sealed class RunOptions
    {
        public string Ip;
        public int HttpPort;
        public int TelnetPort;
        public string User;
        public string Password;
        public string Proof;
        public string Iface;
        public string CustomMac;
        public int Mode; // 0 = temp only, 1 = --telnet, 2 = --telnet-restart
    }

    internal sealed class ZteRunner
    {
        public const string InstallDir = @"C:\Program Files\ZteOnu.Windows";
        public static readonly string InstalledExePath = Path.Combine(InstallDir, "ZteOnu.Windows.exe");
        private const string ResourceName = "ZteOnuWindows.zteonu.exe.gz";
        private Process _process;
        private readonly object _lock = new object();

        public bool IsRunning
        {
            get
            {
                lock (_lock)
                {
                    return _process != null && !_process.HasExited;
                }
            }
        }

        public static List<NicItem> GetNetworkAdapters(bool isZh)
        {
            List<NicItem> list = new List<NicItem>();
            list.Add(new NicItem
            {
                Name = "",
                Mac = "",
                Ip = "",
                Display = isZh ? "自动检测（按路由匹配网卡）" : "Auto-detect (by route to ONU)"
            });

            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < nics.Length; i++)
                {
                    NetworkInterface nic = nics[i];
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;

                    PhysicalAddress phys = nic.GetPhysicalAddress();
                    byte[] bytes = phys != null ? phys.GetAddressBytes() : null;
                    if (bytes == null || bytes.Length != 6) continue;

                    string mac = FormatMac(bytes);
                    string ip = "";
                    IPInterfaceProperties props = nic.GetIPProperties();
                    if (props != null && props.UnicastAddresses != null)
                    {
                        foreach (UnicastIPAddressInformation ua in props.UnicastAddresses)
                        {
                            if (ua.Address != null && ua.Address.AddressFamily == AddressFamily.InterNetwork)
                            {
                                ip = ua.Address.ToString();
                                break;
                            }
                        }
                    }

                    string label = string.IsNullOrEmpty(ip)
                        ? string.Format("{0}  [{1}]", nic.Name, mac)
                        : string.Format("{0}  ({1} · {2})", nic.Name, ip, mac);

                    list.Add(new NicItem
                    {
                        Name = nic.Name,
                        Mac = mac,
                        Ip = ip,
                        Display = label
                    });
                }
            }
            catch
            {
            }

            return list;
        }

        private static string FormatMac(byte[] bytes)
        {
            StringBuilder sb = new StringBuilder(17);
            for (int i = 0; i < bytes.Length; i++)
            {
                if (i > 0) sb.Append(':');
                sb.Append(bytes[i].ToString("X2"));
            }
            return sb.ToString();
        }

        public static string BuildArguments(RunOptions opt)
        {
            List<string> args = new List<string>();
            if (!string.IsNullOrEmpty(opt.Ip))
            {
                args.Add("-i");
                args.Add(Quote(opt.Ip.Trim()));
            }
            if (opt.HttpPort > 0 && opt.HttpPort != 8080)
            {
                args.Add("--port");
                args.Add(opt.HttpPort.ToString());
            }
            if (opt.TelnetPort > 0 && opt.TelnetPort != 23)
            {
                args.Add("--tp");
                args.Add(opt.TelnetPort.ToString());
            }
            if (!string.IsNullOrEmpty(opt.User))
            {
                args.Add("-u");
                args.Add(Quote(opt.User));
            }
            if (!string.IsNullOrEmpty(opt.Password))
            {
                args.Add("-p");
                args.Add(Quote(opt.Password));
            }
            if (!string.IsNullOrEmpty(opt.Proof))
            {
                args.Add("--proof");
                args.Add(Quote(opt.Proof));
            }
            if (!string.IsNullOrEmpty(opt.CustomMac))
            {
                args.Add("-m");
                args.Add(Quote(opt.CustomMac.Trim()));
            }
            else if (!string.IsNullOrEmpty(opt.Iface))
            {
                args.Add("--iface");
                args.Add(Quote(opt.Iface));
            }

            if (opt.Mode == 1)
            {
                args.Add("--telnet");
            }
            else if (opt.Mode == 2)
            {
                args.Add("--telnet-restart");
            }

            return string.Join(" ", args.ToArray());
        }

        private static string Quote(string s)
        {
            if (string.IsNullOrEmpty(s)) return "\"\"";
            if (s.IndexOf(' ') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('&') >= 0 || s.IndexOf('%') >= 0)
            {
                return "\"" + s.Replace("\"", "\\\"") + "\"";
            }
            return s;
        }

        public static void EnsureSelfInstalledAndShortcut(Action<string> log)
        {
            try
            {
                string currentExe = Assembly.GetExecutingAssembly().Location;
                Directory.CreateDirectory(InstallDir);

                if (!string.Equals(Path.GetFullPath(currentExe), Path.GetFullPath(InstalledExePath), StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(currentExe, InstalledExePath, true);
                    if (log != null)
                    {
                        log(I18n.T(
                            "[安装] 已自动同步程序至 " + InstalledExePath,
                            "[Install] Synced app to " + InstalledExePath));
                    }
                }

                string programsDir = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                string shortcutPath = Path.Combine(programsDir, "ZteOnu.Windows.lnk");
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType != null)
                {
                    object shell = Activator.CreateInstance(shellType);
                    object shortcut = shellType.InvokeMember(
                        "CreateShortcut",
                        BindingFlags.InvokeMethod,
                        null,
                        shell,
                        new object[] { shortcutPath });
                    Type scType = shortcut.GetType();
                    scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { InstalledExePath });
                    scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { InstallDir });
                    scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { InstalledExePath + ",0" });
                    scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { "ZteOnu.Windows" });
                    scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                }
            }
            catch (Exception ex)
            {
                if (log != null)
                {
                    log(I18n.T("[提示] 自动安装或创建快捷方式失败：", "[Warn] Auto-install/shortcut failed: ") + ex.Message);
                }
            }
        }

        public static string EnsureCoreExtracted()
        {
            string baseDir = InstallDir;
            try
            {
                Directory.CreateDirectory(baseDir);
            }
            catch
            {
                baseDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ZteOnu.Windows");
                Directory.CreateDirectory(baseDir);
            }

            string exePath = Path.Combine(baseDir, "zteonu.exe");
            Assembly asm = Assembly.GetExecutingAssembly();

            using (Stream resStream = asm.GetManifestResourceStream(ResourceName))
            {
                if (resStream == null)
                {
                    throw new FileNotFoundException("Embedded zteonu core resource not found.");
                }

                // Re-extract if missing or older than host exe
                DateTime hostTime = File.GetLastWriteTimeUtc(asm.Location);
                if (!File.Exists(exePath) || File.GetLastWriteTimeUtc(exePath) < hostTime || new FileInfo(exePath).Length < 100000)
                {
                    string tmpPath = exePath + ".tmp";
                    using (GZipStream gz = new GZipStream(resStream, CompressionMode.Decompress))
                    using (FileStream fs = File.Create(tmpPath))
                    {
                        gz.CopyTo(fs);
                    }
                    if (File.Exists(exePath))
                    {
                        File.Delete(exePath);
                    }
                    File.Move(tmpPath, exePath);
                }
            }

            return exePath;
        }

        public void Start(RunOptions opt, Action<string> onOutput, Action<int> onExit)
        {
            string exePath = EnsureCoreExtracted();
            string args = BuildArguments(opt);

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = exePath;
            psi.Arguments = args;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;

            Process proc = new Process();
            proc.StartInfo = psi;
            proc.EnableRaisingEvents = true;

            proc.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
            {
                if (e.Data != null && onOutput != null) onOutput(e.Data);
            };
            proc.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e)
            {
                if (e.Data != null && onOutput != null) onOutput(e.Data);
            };
            proc.Exited += delegate(object sender, EventArgs e)
            {
                int code = -1;
                try { code = proc.ExitCode; } catch { }
                lock (_lock)
                {
                    if (_process == proc) _process = null;
                }
                if (onExit != null) onExit(code);
            };

            lock (_lock)
            {
                _process = proc;
            }

            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
        }

        public void Stop()
        {
            lock (_lock)
            {
                if (_process != null && !_process.HasExited)
                {
                    try { _process.Kill(); } catch { }
                }
            }
        }
    }
}
