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
            if (data["inbounds"].Length != 1 || data["outbounds"].Length != 1 ||
                data["inbounds"][0]["listen"] != "127.0.0.1" ||
                data["inbounds"][0]["port"] != 34567 ||
                data["inbounds"][0]["protocol"] != "http" ||
                data["outbounds"][0]["protocol"] != protocol)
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
        if (bound["outbounds"][0]["streamSettings"]["sockopt"]["interface"] != "以太网")
            throw new Exception("Unicode adapter");
        string nested = input.Replace("\"settings\":{}", "\"streamSettings\":{\"sockopt\":{\"tcpFastOpen\":true}}");
        dynamic parsed = json.DeserializeObject(Launcher.Config(nested, 3128, "Wi-Fi"));
        dynamic opts = parsed["outbounds"][0]["streamSettings"]["sockopt"];
        if (!opts["tcpFastOpen"] || opts["interface"] != "Wi-Fi") throw new Exception("Socket settings");
        if (Launcher.Config(nested, 3128).Contains("\"interface\"")) throw new Exception("Opt-in required");
        stopped = false;
        try { Launcher.Config(Launcher.Config(input, 3128, "Wi-Fi"), 3128, "Ethernet"); }
        catch (InvalidOperationException) { stopped = true; }
        if (!stopped) throw new Exception("Binding conflict");
        Console.WriteLine("Offline configuration and TUN compatibility tests passed.");
    }
}
