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
        Console.WriteLine("6 offline configuration tests passed.");
    }
}
