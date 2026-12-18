using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Map = System.Collections.Generic.Dictionary<string, object>;

[assembly: System.Reflection.AssemblyVersion("0.3.2.0")]
[assembly: System.Reflection.AssemblyProduct("Codex Local Launcher")]

internal static class Launcher
{
    const string Title = "Codex Local Launcher";
    const string PackageFamily = "OpenAI.Codex_2p2nqsd0c76g0";
    const string PackageAppId = PackageFamily + "!App";
    static readonly string Settings = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CodexLocalLauncher", "folder.txt");
    static readonly string SystemDir = Environment.SystemDirectory;
    static string stage = "初始化";

    static ProcessStartInfo Hidden(string exe, string args)
    {
        return new ProcessStartInfo(exe, args) {
            UseShellExecute = false, CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(exe)
        };
    }

    static string ReadOutput(ProcessStartInfo info)
    {
        info.RedirectStandardOutput = true;
        using (var p = Process.Start(info)) {
            string output = p.StandardOutput.ReadToEnd().Trim();
            p.WaitForExit();
            if (p.ExitCode != 0) throw new InvalidOperationException();
            return output;
        }
    }

    static string FindApp()
    {
        stage = "未找到官方 Windows 应用，请检查 OpenAI.Codex 安装包";
        string shell = Path.Combine(SystemDir, @"WindowsPowerShell\v1.0\powershell.exe");
        string folder = ReadOutput(Hidden(shell,
            "-NoProfile -NonInteractive -Command \"(Get-AppxPackage -Name OpenAI.Codex).InstallLocation\""));
        if (String.IsNullOrEmpty(folder)) throw new FileNotFoundException();
        foreach (string name in new[] { "ChatGPT.exe", "Codex.exe" }) {
            string exe = Path.Combine(folder, "app", name);
            if (File.Exists(exe)) return exe;
        }
        throw new FileNotFoundException();
    }

    const uint ProcessQueryLimitedInformation = 0x1000;

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern IntPtr OpenProcess(uint access, bool inheritHandle, int processId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder path, ref int length);

    [DllImport("kernel32.dll")]
    static extern bool CloseHandle(IntPtr handle);

    internal static bool Running(string exe)
    {
        int session;
        using (var current = Process.GetCurrentProcess()) session = current.SessionId;
        var candidates = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe));
        try {
            foreach (var candidate in candidates) {
                try {
                    if (candidate.SessionId != session || candidate.HasExited) continue;
                } catch (InvalidOperationException) { continue; }
                catch (Win32Exception error) {
                    if (error.NativeErrorCode == 5) return true;
                    throw;
                }
                IntPtr handle = OpenProcess(ProcessQueryLimitedInformation, false, candidate.Id);
                if (handle == IntPtr.Zero) {
                    if (Marshal.GetLastWin32Error() == 5) return true;
                    continue;
                }
                try {
                    var path = new StringBuilder(32768);
                    int length = path.Capacity;
                    if (QueryFullProcessImageName(handle, 0, path, ref length)) {
                        if (String.Equals(path.ToString(), exe, StringComparison.OrdinalIgnoreCase)) return true;
                    } else if (Marshal.GetLastWin32Error() == 5) return true;
                } finally { CloseHandle(handle); }
            }
            return false;
        } finally {
            foreach (var candidate in candidates) candidate.Dispose();
        }
    }

    static bool Valid(string root)
    {
        return !String.IsNullOrWhiteSpace(root) && Path.IsPathRooted(root)
            && File.Exists(Path.Combine(root, "v2rayN.exe"))
            && File.Exists(Path.Combine(root, @"bin\xray\xray.exe"))
            && File.Exists(Path.Combine(root, @"binConfigs\config.json"));
    }

    static bool ValidLegacy(string root)
    {
        return !String.IsNullOrWhiteSpace(root) && Path.IsPathRooted(root)
            && File.Exists(Path.Combine(root, "v2rayN.exe"))
            && File.Exists(Path.Combine(root, "v2ray.exe"))
            && File.Exists(Path.Combine(root, "config.json"));
    }

    static string SelectRoot(bool reset)
    {
        stage = "请检查 v2rayN 目录，确认已用 Xray 节点连接过一次";
        if (!reset && File.Exists(Settings)) {
            string saved = File.ReadAllText(Settings).Trim();
            if (Valid(saved)) return saved;
        }
        using (var dialog = new OpenFileDialog()) {
            dialog.Title = "从你信任的安装目录选择 v2rayN.exe";
            dialog.Filter = "v2rayN|v2rayN.exe";
            if (dialog.ShowDialog() != DialogResult.OK) return null;
            string root = Path.GetDirectoryName(dialog.FileName);
            if (!Valid(root)) throw new DirectoryNotFoundException();
            Directory.CreateDirectory(Path.GetDirectoryName(Settings));
            File.WriteAllText(Settings, root);
            return root;
        }
    }

    // Only numeric data crosses PowerShell's console encoding boundary.
    internal static int BestPhysicalRoute(string rows)
    {
        int best = -1;
        long cost = long.MaxValue;
        foreach (var row in rows.Split('\n')) {
            var parts = row.Trim().Split(',');
            int index, route, nic;
            if (parts.Length != 3 || !Int32.TryParse(parts[0], out index) || index <= 0 ||
                !Int32.TryParse(parts[1], out route) || route < 0 ||
                !Int32.TryParse(parts[2], out nic) || nic < 0) continue;
            long total = (long)route + nic;
            if (total < cost || (total == cost && index < best)) {
                best = index;
                cost = total;
            }
        }
        if (best < 0) throw new InvalidOperationException();
        return best;
    }

    static string PhysicalAdapter()
    {
        stage = "无法确定可用的物理 IPv4 网卡，请检查默认网关或移除 --tun-compatible";
        string shell = Path.Combine(SystemDir, @"WindowsPowerShell\v1.0\powershell.exe");
        const string query =
            "$ErrorActionPreference='Stop';" +
            "$ids=@(Get-NetAdapter -Physical | Where-Object Status -eq 'Up' | Select-Object -ExpandProperty ifIndex);" +
            "$routes=Get-NetRoute -AddressFamily IPv4 -DestinationPrefix '0.0.0.0/0' -PolicyStore ActiveStore;" +
            "foreach($r in $routes){if($r.InterfaceIndex -in $ids -and $r.NextHop -ne '0.0.0.0'){" +
            "$ip=Get-NetIPInterface -AddressFamily IPv4 -InterfaceIndex $r.InterfaceIndex;" +
            "if($ip.ConnectionState -eq 'Connected'){ '{0},{1},{2}' -f $r.InterfaceIndex,$r.RouteMetric,$ip.InterfaceMetric }}}";
        int index = BestPhysicalRoute(ReadOutput(Hidden(shell,
            "-NoProfile -NonInteractive -Command \"" + query + "\"")));
        foreach (var adapter in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()) {
            if (adapter.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up ||
                !adapter.Supports(System.Net.NetworkInformation.NetworkInterfaceComponent.IPv4)) continue;
            if (adapter.GetIPProperties().GetIPv4Properties().Index == index) return adapter.Name;
        }
        throw new InvalidOperationException();
    }

    static Map Child(Map parent, string key)
    {
        if (!parent.ContainsKey(key) || parent[key] == null) parent[key] = new Map();
        return (Map)parent[key];
    }

    internal static string[] AllowedClients(string exe, bool test)
    {
        if (test) return new[] { Application.ExecutablePath.Replace('\\', '/') };
        string app = Path.GetDirectoryName(exe);
        string runtime = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                      "OpenAI", "Codex", "bin");
        var paths = new System.Collections.Generic.List<string> {
            exe.Replace('\\', '/'), Path.Combine(app, "resources", "codex.exe").Replace('\\', '/')
        };
        if (Directory.Exists(runtime)) {
            foreach (string dir in Directory.GetDirectories(runtime)) {
                string file = Path.Combine(dir, "codex.exe");
                if (File.Exists(file)) paths.Add(file.Replace('\\', '/'));
            }
        }
        return paths.ToArray();
    }

    // Only pass the selected outbound. Never copy the user's TUN, listeners or logs.
    internal static string Config(string source, int port, string adapter = null, string[] clients = null)
    {
        var json = new JavaScriptSerializer();
        var config = json.Deserialize<Map>(source);
        foreach (Map node in (IEnumerable)config["outbounds"]) {
            if (!node.ContainsKey("tag") || (string)node["tag"] != "proxy") continue;
            string protocol = (string)node["protocol"];
            if (Array.IndexOf(new[] { "vless", "vmess", "trojan", "shadowsocks" }, protocol) < 0)
                break;
            if (adapter != null) {
                var options = Child(Child(node, "streamSettings"), "sockopt");
                object old;
                if (options.TryGetValue("interface", out old) && !String.IsNullOrEmpty((string)old)
                    && !String.Equals((string)old, adapter, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Existing interface binding");
                options["interface"] = adapter;
            }
            return json.Serialize(new {
                log = new { loglevel = "none" },
                inbounds = new[] { new { listen = "127.0.0.1", port, protocol = "http", settings = new {} } },
                outbounds = new object[] { new { protocol = "blackhole", tag = "deny" }, node },
                routing = new { rules = new object[] {
                    new { type = "field", process = clients ?? new string[0], outboundTag = "proxy" },
                    new { type = "field", network = "tcp,udp", outboundTag = "deny" }
                } }
            });
        }
        throw new NotSupportedException();
    }

    static int FreePort()
    {
        var socket = new TcpListener(IPAddress.Loopback, 0);
        try {
            socket.Start();
            return ((IPEndPoint)socket.LocalEndpoint).Port;
        } finally { socket.Stop(); }
    }

    internal static string LegacyConfig(string source, int port)
    {
        var json = new JavaScriptSerializer();
        var config = json.Deserialize<Map>(source);
        var candidates = new List<Map>();
        foreach (Map node in (IEnumerable)config["outbounds"]) {
            object tag;
            if (node.TryGetValue("tag", out tag) && Equals(tag, "proxy")) candidates.Add(node);
        }
        if (candidates.Count != 1) throw new NotSupportedException();

        var outbound = candidates[0];
        var protocol = outbound["protocol"] as string;
        if ((protocol != "vmess" && protocol != "shadowsocks") || outbound.ContainsKey("proxySettings"))
            throw new NotSupportedException();
        return json.Serialize(new {
            log = new { loglevel = "none" },
            inbounds = new[] { new { listen = "127.0.0.1", port, protocol = "http", settings = new {} } },
            outbounds = new object[] { new { protocol = "blackhole", tag = "deny" }, outbound },
            routing = new { rules = new object[] {
                new { type = "field", network = "tcp", port = "443", outboundTag = "proxy" },
                new { type = "field", network = "tcp,udp", outboundTag = "deny" }
            } }
        });
    }

    static void StartCore(Process core, ProcessStartInfo start, string config, int port)
    {
        start.RedirectStandardInput = start.RedirectStandardOutput = start.RedirectStandardError = true;
        core.StartInfo = start;
        core.Start();
        core.BeginOutputReadLine();
        core.BeginErrorReadLine();
        byte[] bytes = Encoding.UTF8.GetBytes(config);
        core.StandardInput.BaseStream.Write(bytes, 0, bytes.Length);
        core.StandardInput.Close();
        for (int i = 0; i < 50 && !core.HasExited; i++) {
            try {
                using (var client = new TcpClient("127.0.0.1", port)) {
                    if (!core.WaitForExit(150)) return;
                }
            } catch (SocketException) { Thread.Sleep(100); }
        }
        throw new InvalidOperationException();
    }

    static ProcessStartInfo WithProxy(ProcessStartInfo info, string url)
    {
        foreach (string key in new[] { "HTTP_PROXY", "HTTPS_PROXY", "ALL_PROXY", "WSS_PROXY", "WS_PROXY" })
            info.EnvironmentVariables[key] = url;
        info.EnvironmentVariables["NO_PROXY"] = "localhost,127.0.0.1,::1";
        return info;
    }

    static void Probe(string url)
    {
        stage = "HTTPS 自检失败，请检查节点和 Xray 进程路由支持";
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        var req = (HttpWebRequest)WebRequest.Create("https://chatgpt.com/");
        req.Proxy = new WebProxy(url, false);
        req.Method = "HEAD";
        req.Timeout = 15000;
        req.AllowAutoRedirect = false;
        req.KeepAlive = false;
        using (var response = (HttpWebResponse)req.GetResponse()) {
            int code = (int)response.StatusCode;
            if (code < 200 || code >= 400) throw new InvalidOperationException();
        }
    }

    internal static string LocalProxyUrl(string protocol, string portText)
    {
        int port;
        if ((protocol != "http" && protocol != "socks5") ||
            !Int32.TryParse(portText, NumberStyles.None, CultureInfo.InvariantCulture, out port) ||
            port < 1 || port > 65535)
            throw new ArgumentException("请指定 http 或 socks5，以及 1 到 65535 的本机代理端口");
        return protocol + "://127.0.0.1:" + port.ToString(CultureInfo.InvariantCulture);
    }

    internal static bool AcceptLocalProbe(string output, string endpoint, bool strict)
    {
        string[] fields = output.Trim().Split(' ');
        int code;
        return fields.Length == 2 && fields[1] == endpoint &&
            Int32.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out code) &&
            code >= 200 && code < (strict ? 400 : 500);
    }

    static void ProbeLocal(string url, bool strict)
    {
        stage = "本机代理 HTTPS 检查失败，请核对客户端是否运行、代理协议及端口";
        var endpoint = new Uri(url);
        string curl = Path.Combine(SystemDir, "curl.exe");
        if (!File.Exists(curl)) {
            stage = "找不到 Windows 自带的 curl.exe，无法检查本机代理";
            throw new FileNotFoundException();
        }
        string proxy = endpoint.Scheme == "socks5" ? "socks5h://" + endpoint.Authority : url;
        string output = ReadOutput(Hidden(curl, "-q --silent --head --http1.1 --proxy " + proxy +
            " --noproxy \"\" --max-time 15 --output NUL --write-out \"%{http_code} %{remote_ip}:%{remote_port}\"" +
            " https://chatgpt.com/"));
        if (!AcceptLocalProbe(output, endpoint.Authority, strict))
            throw new InvalidOperationException();
    }

    static void Launch(string exe, string url, Process core, bool activatePackage = false)
    {
        stage = "Windows 无法启动官方 ChatGPT / Codex 应用";
        using (var proxyFile = activatePackage ? ProxyEnvironmentFile.Create(StandardCodexHome(), url) : null)
        using (var p = activatePackage ? ActivateOfficialPackage(url) : StartOfficialApp(exe, url)) {
            if (core == null) return;
            stage = "启动器无法等待官方应用进程";
            while (!p.WaitForExit(1000))
                if (core.HasExited) {
                    stage = "独立代理内核意外退出，退出码 " + core.ExitCode;
                    throw new InvalidOperationException();
                }
            if (p.ExitCode != 0) {
                stage = "官方应用进程退出，退出码 " + p.ExitCode;
                throw new InvalidOperationException();
            }
            Thread.Sleep(1500);
            stage = "启动器无法监视官方应用或独立代理进程";
            while (Running(exe))
                if (core.WaitForExit(1000)) {
                    stage = "独立代理内核意外退出，退出码 " + core.ExitCode;
                    throw new InvalidOperationException();
                }
        }
    }

    static string StandardCodexHome()
    {
        string configured = Environment.GetEnvironmentVariable("CODEX_HOME", EnvironmentVariableTarget.User);
        if (String.IsNullOrWhiteSpace(configured))
            configured = Environment.GetEnvironmentVariable("CODEX_HOME", EnvironmentVariableTarget.Machine);
        return String.IsNullOrWhiteSpace(configured)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex")
            : Environment.ExpandEnvironmentVariables(configured);
    }

    // The Windows activation service does not use ProcessStartInfo's environment.
    // Codex reads its own dotenv file when starting its backend.
    internal sealed class ProxyEnvironmentFile : IDisposable
    {
        readonly string path;
        readonly string content;

        ProxyEnvironmentFile(string path, string content)
        {
            this.path = path;
            this.content = content;
        }

        internal static ProxyEnvironmentFile Create(string codexHome, string url)
        {
            stage = "无法创建 Codex 临时代理设置。现有 .env 文件会保留";
            string path = Path.Combine(codexHome, ".env");
            string content = "# Codex Local Launcher temporary proxy settings\n" +
                "HTTP_PROXY=" + url + "\nHTTPS_PROXY=" + url + "\nALL_PROXY=" + url +
                "\nWSS_PROXY=" + url + "\nWS_PROXY=" + url +
                "\nNO_PROXY=localhost,127.0.0.1,::1\n";
            byte[] bytes = Encoding.UTF8.GetBytes(content);
            bool created = false;
            try {
                using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read)) {
                    created = true;
                    file.Write(bytes, 0, bytes.Length);
                }
            } catch {
                if (created) File.Delete(path);
                throw;
            }
            return new ProxyEnvironmentFile(path, content);
        }

        public void Dispose()
        {
            // Preserve any user edits made while the app was running.
            if (File.Exists(path) && File.ReadAllText(path) == content) File.Delete(path);
        }
    }

    [ComImport, Guid("2e941141-7f97-4756-ba1d-9decde894a3d"),
        InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ApplicationActivationManager
    {
        [PreserveSig]
        int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string appId,
            [MarshalAs(UnmanagedType.LPWStr)] string arguments, uint options, out uint processId);
    }

    static Process ActivateOfficialPackage(string url)
    {
        stage = "Windows 无法通过商店入口激活官方 ChatGPT / Codex 应用";
        var clsid = new Guid("45ba127d-10a8-46ea-8ab7-56ea9078943c");
        var manager = (ApplicationActivationManager)Activator.CreateInstance(Type.GetTypeFromCLSID(clsid));
        try {
            uint processId;
            int result = manager.ActivateApplication(PackageAppId, "--proxy-server=" + url, 0, out processId);
            if (result < 0) Marshal.ThrowExceptionForHR(result);
            return Process.GetProcessById((int)processId);
        } finally { Marshal.ReleaseComObject(manager); }
    }

    internal static ProcessStartInfo AppStartInfo(string exe, string url)
    {
        var app = WithProxy(Hidden(exe, "--proxy-server=" + url), url);
        app.CreateNoWindow = false;
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (Directory.Exists(profile)) app.WorkingDirectory = profile;
        return app;
    }

    static Process StartOfficialApp(string exe, string url)
    {
        try {
            return Process.Start(AppStartInfo(exe, url));
        } catch (Win32Exception error) {
            if (error.NativeErrorCode != 5) throw;
            // MSIX can deny direct CreateProcess on the installed executable.
            // Use this package's registered execution alias, not a PATH lookup or shell launch.
            string alias = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Microsoft", "WindowsApps", PackageFamily, "chatgpt-desktop.exe");
            if (!File.Exists(alias) || (File.GetAttributes(alias) & FileAttributes.ReparsePoint) == 0)
                throw;
            stage = "Windows 无法通过官方应用执行别名启动 ChatGPT / Codex";
            return Process.Start(AppStartInfo(alias, url));
        }
    }

    internal static string ErrorDetails(Exception error)
    {
        var native = error as Win32Exception;
        if (native == null) return error.GetType().Name;
        return "Windows 错误 " + native.NativeErrorCode + "：" +
            new Win32Exception(native.NativeErrorCode).Message;
    }

    [STAThread]
    static int Main(string[] args)
    {
        bool bind = Array.IndexOf(args, "--tun-compatible") >= 0;
        bool activatePackage = Array.IndexOf(args, "--msix-activation-test") >= 0;
        args = Array.FindAll(args, value => value != "--tun-compatible" && value != "--msix-activation-test");
        bool test = args.Length > 0 && args[0] == "--test";
        int modeIndex = test ? 1 : 0;
        bool local = args.Length > modeIndex && args[modeIndex] == "--local-proxy";
        bool legacy = args.Length > modeIndex && args[modeIndex] == "--legacy-v2ray";
        bool quiet = test && (local || legacy || args.Length == 2);
        try {
            if (activatePackage && (!legacy || test)) {
                stage = "--msix-activation-test 只用于启动旧版 V2Ray 独立模式";
                throw new ArgumentException();
            }
            string localUrl = null;
            if (local) {
                stage = "用法： [--test] --local-proxy http|socks5 端口。此模式不支持 --tun-compatible";
                if (bind || args.Length != modeIndex + 3) throw new ArgumentException();
                localUrl = LocalProxyUrl(args[modeIndex + 1], args[modeIndex + 2]);
            }
            string legacyRoot = null;
            if (legacy) {
                stage = "用法： [--test] --legacy-v2ray \"旧版 v2rayN 目录\"。此模式不支持 --tun-compatible";
                if (bind || args.Length != modeIndex + 2) throw new ArgumentException();
                legacyRoot = args[modeIndex + 1];
                if (!ValidLegacy(legacyRoot)) {
                    stage = "旧版 v2rayN 目录中需要 v2rayN.exe、v2ray.exe 和生成的 config.json";
                    if (quiet) Console.Error.WriteLine(stage);
                    else MessageBox.Show(stage, Title);
                    return 4;
                }
            }
            Application.EnableVisualStyles();
            bool owner;
            using (var gate = new Mutex(true, @"Local\CodexLocalLauncher-" + (test ? "Test" : "App"), out owner)) {
                if (!owner) {
                    if (!quiet) MessageBox.Show("启动器已在运行，请检查托盘。", Title);
                    return 2;
                }
                string exe = (local || legacy) && test ? null : FindApp();
                if (!test && Running(exe)) {
                    MessageBox.Show("请先从托盘完全退出 ChatGPT / Codex，再打开启动器。", Title);
                    return 2;
                }
                if (local) {
                    ProbeLocal(localUrl, test);
                    if (!test) Launch(exe, localUrl, null);
                    return 0;
                }
                string root = legacy ? legacyRoot : quiet ? args[1] : SelectRoot(Array.IndexOf(args, "--setup") >= 0);
                if (root == null) return 3;
                if (!legacy && !Valid(root)) return 4;
                int port = FreePort();
                string url = "http://127.0.0.1:" + port;
                ProcessStartInfo start;
                string config;
                if (legacy) {
                    stage = "无法读取旧版 v2rayN 的单个 VMess 或 Shadowsocks 节点";
                    config = LegacyConfig(File.ReadAllText(Path.Combine(root, "config.json")), port);
                    stage = "独立 V2Ray 启动失败，请检查旧版内核";
                    start = Hidden(Path.Combine(root, "v2ray.exe"), "-config=stdin:");
                } else {
                    string adapter = bind ? PhysicalAdapter() : null;
                    stage = "无法读取 proxy 节点，请在 v2rayN 选择单个受支持的 Xray 节点";
                    config = Config(File.ReadAllText(Path.Combine(root, @"binConfigs\config.json")), port, adapter, AllowedClients(exe, test));
                    stage = "独立 Xray 启动失败，请确认内核支持 process 进程路由，并检查节点配置";
                    start = Hidden(Path.Combine(root, @"bin\xray\xray.exe"), "run -format json -c stdin:");
                }
                using (var core = new Process()) {
                    try {
                        StartCore(core, start, config, port);
                        if (test) {
                            if (legacy) ProbeLocal(url, true);
                            else Probe(url);
                        } else Launch(exe, url, core, activatePackage);
                    } finally {
                        try {
                            if (!core.HasExited) { core.Kill(); core.WaitForExit(3000); }
                        } catch (InvalidOperationException) { }
                    }
                }
                if (test && !quiet) MessageBox.Show("HTTPS 自检通过。独立测试进程已退出。", Title);
                return 0;
            }
        } catch (Exception ex) {
            if (quiet && (local || legacy)) Console.Error.WriteLine(stage + " (" + ErrorDetails(ex) + ")");
            if (!quiet) MessageBox.Show(stage + "\n" + ErrorDetails(ex), Title);
            return 1;
        }
    }
}
