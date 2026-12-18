using System;
using System.Web.Script.Serialization;

class Tests
{
    static void Main()
    {
        const string input = @"{""inbounds"":[{""protocol"":""tun""}],""outbounds"":[
            {""tag"":""direct"",""protocol"":""freedom""},
            {""tag"":""proxy"",""protocol"":""vless"",""settings"":{}}]}";
        foreach (var protocol in new[] { "vless", "vmess", "trojan", "shadowsocks" }) {
            var result = Launcher.Config(input.Replace("vless", protocol), 34567);
            dynamic data = new JavaScriptSerializer().DeserializeObject(result);
            if (data["inbounds"].Length != 1 || data["outbounds"].Length != 2 ||
                data["inbounds"][0]["listen"] != "127.0.0.1" ||
                data["inbounds"][0]["port"] != 34567 ||
                data["inbounds"][0]["protocol"] != "http" ||
                data["outbounds"][1]["protocol"] != protocol)
                throw new Exception("Unexpected config");
        }
        foreach (string invalid in new[] { input.Replace("proxy", "other"), input.Replace("vless", "freedom") }) {
            try { Launcher.Config(invalid, 34567); }
            catch (NotSupportedException) { continue; }
            throw new Exception("Unexpected acceptance");
        }
        if (Launcher.BestPhysicalRoute("7,20,30\n12,5,40") != 12 ||
            Launcher.BestPhysicalRoute("15,2,10\r\n6,5,7") != 6 ||
            Launcher.BestPhysicalRoute("bad\n3,-1,3\n8,0,35") != 8)
            throw new Exception("Route selection");
        bool stopped = false;
        try { Launcher.BestPhysicalRoute(""); }
        catch (InvalidOperationException) { stopped = true; }
        if (!stopped) throw new Exception("No valid device");
        var json = new JavaScriptSerializer();
        dynamic bound = json.DeserializeObject(Launcher.Config(input, 3128, "以太网"));
        if (bound["outbounds"][1]["streamSettings"]["sockopt"]["interface"] != "以太网")
            throw new Exception("Unicode adapter");
        string nested = input.Replace("\"settings\":{}", "\"streamSettings\":{\"sockopt\":{\"tcpFastOpen\":true}}");
        dynamic parsed = json.DeserializeObject(Launcher.Config(nested, 3128, "Wi-Fi"));
        dynamic opts = parsed["outbounds"][1]["streamSettings"]["sockopt"];
        if (!opts["tcpFastOpen"] || opts["interface"] != "Wi-Fi") throw new Exception("Socket settings");
        if (Launcher.Config(nested, 3128).Contains("\"interface\"")) throw new Exception("Opt-in required");
        stopped = false;
        try { Launcher.Config(Launcher.Config(input, 3128, "Wi-Fi"), 3128, "Ethernet"); }
        catch (InvalidOperationException) { stopped = true; }
        if (!stopped) throw new Exception("Binding conflict");
        string[] normal = Launcher.AllowedClients(@"C:\Apps\ChatGPT.exe", false);
        string[] probe = Launcher.AllowedClients("", true);
        if (probe.Length != 1 || !probe[0].EndsWith("/Tests.exe") ||
            Array.IndexOf(normal, probe[0]) >= 0 || normal[0] != "C:/Apps/ChatGPT.exe")
            throw new Exception("Client separation");
        dynamic access = json.DeserializeObject(Launcher.Config(input, 12345, null, normal));
        dynamic rules = access["routing"]["rules"];
        if (rules.Length != 2 || rules[0]["process"][0] != normal[0] ||
            rules[0]["outboundTag"] != "proxy" || rules[1]["network"] != "tcp,udp" ||
            rules[1]["outboundTag"] != "deny" || access["outbounds"][0]["protocol"] != "blackhole")
            throw new Exception("Missing process restrictions");
        if (Launcher.LocalProxyUrl("http", "10809") != "http://127.0.0.1:10809" ||
            Launcher.LocalProxyUrl("socks5", "10808") != "socks5://127.0.0.1:10808")
            throw new Exception("Unexpected local proxy URL");
        foreach (string port in new[] { "", "0", "65536", "-1", " 10808", "10808 --insecure" }) {
            stopped = false;
            try { Launcher.LocalProxyUrl("http", port); }
            catch (ArgumentException) { stopped = true; }
            if (!stopped) throw new Exception("Invalid local proxy port accepted");
        }
        stopped = false;
        try { Launcher.LocalProxyUrl("https", "10808"); }
        catch (ArgumentException) { stopped = true; }
        if (!stopped) throw new Exception("Unsupported local proxy protocol accepted");
        const string endpoint = "127.0.0.1:10808";
        if (!Launcher.AcceptLocalProbe("302 " + endpoint, endpoint, true) ||
            !Launcher.AcceptLocalProbe("403 " + endpoint, endpoint, false) ||
            Launcher.AcceptLocalProbe("403 " + endpoint, endpoint, true) ||
            Launcher.AcceptLocalProbe("500 " + endpoint, endpoint, false) ||
            Launcher.AcceptLocalProbe("200 127.0.0.1:10809", endpoint, true) ||
            Launcher.AcceptLocalProbe("200 192.0.2.1:10808", endpoint, true))
            throw new Exception("Local proxy response validation");
        dynamic legacy = json.DeserializeObject(Launcher.LegacyConfig(
            input.Replace("vless", "shadowsocks"), 3128));
        if (legacy["inbounds"].Length != 1 || legacy["inbounds"][0]["listen"] != "127.0.0.1" ||
            legacy["inbounds"][0]["protocol"] != "http" ||
            legacy["outbounds"].Length != 2 || legacy["outbounds"][0]["protocol"] != "blackhole" ||
            legacy["outbounds"][1]["protocol"] != "shadowsocks" ||
            legacy["routing"]["rules"][0]["port"] != "443" ||
            legacy["routing"]["rules"][1]["outboundTag"] != "deny" || legacy.ContainsKey("api"))
            throw new Exception("Unexpected legacy configuration");
        foreach (string invalid in new[] {
            input,
            input.Replace("vless", "vmess").Replace("\"settings\":{}", "\"proxySettings\":{\"tag\":\"other\"}"),
            input.Replace("\"direct\"", "\"proxy\"").Replace("vless", "vmess")
        }) {
            stopped = false;
            try { Launcher.LegacyConfig(invalid, 3128); }
            catch (NotSupportedException) { stopped = true; }
            if (!stopped) throw new Exception("Unsupported legacy outbound accepted");
        }
        string details = Launcher.ErrorDetails(new System.ComponentModel.Win32Exception(5, "private detail"));
        if (!details.Contains("5") || details.Contains("private detail") ||
            Launcher.ErrorDetails(new InvalidOperationException()) != "InvalidOperationException")
            throw new Exception("Windows error reporting");
        const string proxyUrl = "http://127.0.0.1:3128";
        var app = Launcher.AppStartInfo(@"C:\WindowsApps\chatgpt-desktop.exe", proxyUrl);
        if (app.UseShellExecute || app.Arguments != "--proxy-server=" + proxyUrl ||
            app.EnvironmentVariables["HTTPS_PROXY"] != proxyUrl ||
            app.EnvironmentVariables["NO_PROXY"] != "localhost,127.0.0.1,::1")
            throw new Exception("Desktop proxy settings");
        string runningExe = System.Windows.Forms.Application.ExecutablePath;
        if (!Launcher.Running(runningExe) ||
            Launcher.Running(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                System.IO.Path.GetFileName(runningExe))))
            throw new Exception("Running process identity");
        string testHome = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(testHome);
        string testEnv = System.IO.Path.Combine(testHome, ".env");
        try {
            using (Launcher.ProxyEnvironmentFile.Create(testHome, proxyUrl)) {
                if (!System.IO.File.ReadAllText(testEnv).Contains("HTTPS_PROXY=" + proxyUrl))
                    throw new Exception("Missing temporary Codex proxy");
                stopped = false;
                try { Launcher.ProxyEnvironmentFile.Create(testHome, proxyUrl); }
                catch (System.IO.IOException) { stopped = true; }
                if (!stopped) throw new Exception("Existing Codex environment was replaced");
            }
            if (System.IO.File.Exists(testEnv)) throw new Exception("Temporary Codex proxy was not removed");
            using (Launcher.ProxyEnvironmentFile.Create(testHome, proxyUrl))
                System.IO.File.AppendAllText(testEnv, "# user edit\n");
            if (!System.IO.File.ReadAllText(testEnv).EndsWith("# user edit\n"))
                throw new Exception("User edits to Codex environment were removed");
        } finally {
            System.IO.File.Delete(testEnv);
            System.IO.Directory.Delete(testHome);
        }
        Console.WriteLine("Offline configuration, TUN, local proxy and legacy V2Ray tests passed.");
    }
}
