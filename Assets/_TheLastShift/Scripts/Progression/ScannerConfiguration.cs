using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using Newtonsoft.Json.Linq;

namespace TheLastShift.Progression
{
    internal sealed class ScannerConfiguration
    {
        readonly Dictionary<string, double> thresholds = new(StringComparer.Ordinal);
        public IPAddress Address { get; private set; }
        public double? Threshold(string version) => thresholds.TryGetValue(version, out double value) ? value : null;

        internal static string Argument(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length && !args[index + 1].StartsWith("-") ? args[index + 1] : null;
        }

        // Một địa chỉ IPv4 của card mạng, kèm thông tin để phân biệt card thật với card ảo (Docker, WSL, Hyper-V...).
        internal readonly struct LanCandidate
        {
            public readonly string Name, Description;
            public readonly NetworkInterfaceType Type;
            public readonly bool HasGateway;
            public readonly IPAddress Address;
            public LanCandidate(string name, string description, NetworkInterfaceType type, bool hasGateway, IPAddress address)
            { Name = name ?? ""; Description = description ?? ""; Type = type; HasGateway = hasGateway; Address = address; }
        }
        static readonly string[] virtualAdapterHints = { "vethernet", "wsl", "hyper-v", "virtualbox", "vmware", "docker", "vpn", "tap-", "tailscale", "zerotier", "bluetooth", "loopback", "npcap" };
        internal static bool LooksVirtual(LanCandidate c)
        {
            string text = (c.Name + " " + c.Description).ToLowerInvariant();
            return virtualAdapterHints.Any(text.Contains);
        }
        static readonly string[] usbTetheringHints = { "remote ndis", "rndis", "usb ethernet/rndis", "android usb ethernet", "iphone usb" };
        internal static bool LooksUsbTethering(LanCandidate c)
        {
            string text = (c.Name + " " + c.Description).ToLowerInvariant();
            return usbTetheringHints.Any(text.Contains);
        }
        // Chọn IPv4 LAN mà điện thoại cùng Wi-Fi có thể kết nối: ưu tiên card thật có gateway, Wi-Fi/Ethernet.
        internal static IPAddress PickLan(IEnumerable<LanCandidate> candidates)
        {
            var real = candidates.Where(c => c.Address != null && IsPrivateLan(c.Address) && !LooksVirtual(c)).ToArray();
            if (real.Length == 0) return null;
            // Điện thoại cắm cáp bật "chia sẻ kết nối qua USB" tạo thêm một card Ethernet có gateway;
            // nếu còn card khác (thường là Wi-Fi) thì bỏ card đó, vì Scanner chạy qua Wi-Fi.
            var notTethered = real.Where(c => !LooksUsbTethering(c)).ToArray();
            if (notTethered.Length > 0) real = notTethered;
            var ranked = real.OrderByDescending(c => c.HasGateway)
                .ThenByDescending(c => c.Type == NetworkInterfaceType.Wireless80211 || c.Type == NetworkInterfaceType.Ethernet)
                .ToArray();
            var best = ranked[0];
            // Hai card thật cùng hạng (ví dụ cắm dây và Wi-Fi cùng lúc) thì không tự đoán.
            if (ranked.Length > 1 && ranked[1].HasGateway == best.HasGateway &&
                (ranked[1].Type == NetworkInterfaceType.Wireless80211 || ranked[1].Type == NetworkInterfaceType.Ethernet) ==
                (best.Type == NetworkInterfaceType.Wireless80211 || best.Type == NetworkInterfaceType.Ethernet) &&
                !ranked[1].Address.Equals(best.Address)) return null;
            return best.Address;
        }
        static IEnumerable<LanCandidate> SystemCandidates()
        {
            foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus != OperationalStatus.Up || adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                var props = adapter.GetIPProperties();
                bool gateway = props.GatewayAddresses.Any(g => g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any));
                foreach (var unicast in props.UnicastAddresses)
                    if (unicast.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                        yield return new LanCandidate(adapter.Name, adapter.Description, adapter.NetworkInterfaceType, gateway, unicast.Address);
            }
        }

        // Tệp model mặc định khi không truyền -echo-scanner-models (StreamingAssets/EchoScanner/models.json).
        internal static string DefaultModelsPath { get; set; }

        internal static ScannerConfiguration Load()
        {
            var config = new ScannerConfiguration();
            string selected = Argument("-echo-scanner-bind");
            if (selected != null)
            {
                // TcpListener verifies that the requested address belongs to this host.
                if (!IPAddress.TryParse(selected, out var address) || !IsPrivateLan(address))
                    throw new InvalidOperationException("Địa chỉ -echo-scanner-bind phải là IPv4 LAN riêng.");
                config.Address = address;
            }
            else
            {
                config.Address = PickLan(SystemCandidates()) ??
                    throw new InvalidOperationException("Không tự chọn được mạng LAN (Wi-Fi) của máy. Chạy game với -echo-scanner-bind <IPv4 LAN>.");
            }
            string path = Argument("-echo-scanner-models") ?? DefaultModelsPath;
            if (path == null || !File.Exists(path) || new FileInfo(path).Length > 65536)
                throw new InvalidOperationException("Chưa có model nhận diện đã duyệt (StreamingAssets/EchoScanner/models.json hoặc -echo-scanner-models).");
            var root = JObject.Parse(File.ReadAllText(path));
            if (root["models"] is not JArray models || models.Count == 0)
                throw new InvalidOperationException("Model manifest phải có ít nhất một model được duyệt.");
            foreach (var entry in models)
            {
                if (entry is not JObject model) throw new InvalidOperationException("Model manifest không hợp lệ.");
                string modelVersion = ScannerSession.String(model, "modelVersion");
                string sha = ScannerSession.String(model, "sha256");
                var confidence = model["batteryAaMinConfidence"];
                if (string.IsNullOrWhiteSpace(modelVersion) || modelVersion.Length > 80 || sha?.Length != 64 ||
                    !sha.All(Uri.IsHexDigit) || confidence?.Type is not (JTokenType.Float or JTokenType.Integer))
                    throw new InvalidOperationException("Model manifest sai version, SHA-256 hoặc ngưỡng.");
                double score = (double)confidence;
                if (!(score > 0 && score <= 1) || config.thresholds.ContainsKey(modelVersion))
                    throw new InvalidOperationException("Ngưỡng hoặc phiên bản model không hợp lệ.");
                config.thresholds.Add(modelVersion, score);
            }
            return config;
        }

        static bool IsPrivateLan(IPAddress address)
        {
            byte[] bytes = address.GetAddressBytes();
            return bytes.Length == 4 && (bytes[0] == 10 || bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31 ||
                bytes[0] == 192 && bytes[1] == 168);
        }
    }
}
