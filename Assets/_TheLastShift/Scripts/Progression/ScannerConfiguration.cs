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
                var candidates = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up && adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    .SelectMany(adapter => adapter.GetIPProperties().UnicastAddresses)
                    .Select(value => value.Address).Where(IsPrivateLan).Distinct().ToArray();
                if (candidates.Length != 1)
                    throw new InvalidOperationException("Chọn đúng IPv4 LAN của máy bằng -echo-scanner-bind.");
                config.Address = candidates[0];
            }
            string path = Argument("-echo-scanner-models");
            if (path == null || !File.Exists(path) || new FileInfo(path).Length > 65536)
                throw new InvalidOperationException("Cần tệp model manifest đã duyệt qua -echo-scanner-models.");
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
