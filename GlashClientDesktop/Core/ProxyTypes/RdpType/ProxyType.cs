using Glash.Client;
using Quick.Localize;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.Versioning;
using System.Text;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Avalonia.Controls;

namespace GlashClientDesktop.Core.ProxyTypes.RdpType
{
    [JsonSerializable(typeof(ProxyType))]
    internal partial class RDPSerializerContext : JsonSerializerContext { }

    public class ProxyType : AbstractProxyType
    {
        protected override JsonTypeInfo ProxyTypeJsonTypeInfo => RDPSerializerContext.Default.ProxyType;
        public override Control GetUI() => new UI() { DataContext = this };
        public override string[] GetFormerIds() => ["Glash.Blazor.Client.ProxyTypes.RDP", "GlashClientDesktop.Core.ProxyTypes.RDP"];
        public override string GetName() => Locale<ProxyType>.GetString("RDP");
        public override object GetIcon() => Avalonia.Application.Current.FindResource("SemiIconDesktop");
        [JsonIgnore]
        public string Text_User => Locale<ProxyType>.GetString("User");
        [JsonIgnore]
        public string Text_Password => Locale<ProxyType>.GetString("Password");

        [Required]
        public string User { get; set; }
        [Required]
        public string Password { get; set; }

        public override ProxyTypeButton[] GetButtons(ProxyRuleContext t)
        {
            return
            [
                new ProxyTypeButton(
                    Locale<ProxyType>.GetString("Start RDP"),
                    Avalonia.Application.Current.FindResource("SemiIconDesktop"),
                    ()=>StartRDP(t)
                    )
            ];
        }

        /// <summary>
        /// 获取RDP密码
        /// </summary>
        [SupportedOSPlatform("windows")]
        private static string GetRdpPassWord(string pw)
        {
            byte[] secret = Encoding.Unicode.GetBytes(pw);
            byte[] encryptedSecret = ProtectedData.Protect(secret, null, DataProtectionScope.LocalMachine);
            return BitConverter.ToString(encryptedSecret).Replace("-", string.Empty);
        }

        private string getRdpFileName(ProxyRuleContext t)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(t.Config.Name);
            sb.Append("-");
            sb.Append(t.Config.Agent);
            sb.Replace('.', '_');
            sb.Replace(' ', '_');
            foreach (var c in Path.GetInvalidFileNameChars())
                sb.Replace(c, '_');
            return sb.ToString();
        }

        private void StartRDP(ProxyRuleContext t)
        {
            if (OperatingSystem.IsWindows())
            {
                var content = $@"
full address:s:{GetLocalIPAddress(t.Config.LocalIPAddress)}:{t.LocalPort}
username:s:{User}
password 51:b:{GetRdpPassWord(Password)}
";
                var tmpFile = Path.Combine(Path.GetTempPath(), getRdpFileName(t));
                try
                {
                    File.WriteAllText(tmpFile, content);
                    var process = Process.Start("mstsc.exe", tmpFile);
                    WaitForProcessMainWindow(process);
                    if (File.Exists(tmpFile))
                        File.Delete(tmpFile);
                }
                catch
                {
                    File.Delete(tmpFile);
                    throw;
                }
            }
            else if (OperatingSystem.IsMacOS())
            {
                var process = Process.Start("open", ["-n", "-a", "Windows App", $"rdp://full%20address=s%3A{t.Config.LocalIPAddress}%3A{t.LocalPort}&username=s%3A{User}&password=s%3A{Password}"]);
                WaitForProcessMainWindow(process);
            }
            else if (OperatingSystem.IsLinux())
            {
                var content = $@"
[remmina]
password={Password}
username={User}
name={t.Config.Name}
protocol=RDP
server={GetLocalIPAddress(t.Config.LocalIPAddress)}:{t.LocalPort}
resolution_mode=1
viewmode=4
keyboard_grab=1";
                var tmpFile = Path.GetTempFileName() + ".remmina";
                try
                {
                    File.WriteAllText(tmpFile, content);
                    var process = Process.Start("remmina", [tmpFile]);
                    WaitForProcessMainWindow(process);
                    if (File.Exists(tmpFile))
                        File.Delete(tmpFile);
                }
                catch
                {
                    File.Delete(tmpFile);
                    throw;
                }
            }
            else
            {
                throw new NotImplementedException();
            }
        }
    }
}
