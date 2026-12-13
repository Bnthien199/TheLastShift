using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace TheLastShift.AR
{
    /// <summary>Phone-side client for the authenticated ECHO Scanner v1 protocol.</summary>
    public sealed class EchoScannerTcpClient : IDisposable
    {
        const int MaximumFrame = 32768;
        static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        static readonly Stopwatch MonotonicClock = Stopwatch.StartNew();

        readonly JObject pairing;
        readonly BlockingCollection<JObject> outgoing = new(new ConcurrentQueue<JObject>());
        readonly ConcurrentQueue<JObject> incoming = new();
        readonly CancellationTokenSource cancel = new();
        readonly object gate = new();
        JObject latest;
        Thread worker;
        volatile bool connected;
        string deviceId, resumeToken;
        byte[] trafficUp, trafficDown;

        public event Action<JObject> Message;
        public event Action<string> ConnectionChanged;
        public bool Connected => connected;
        public JObject LatestSnapshot { get { lock (gate) return latest == null ? null : (JObject)latest.DeepClone(); } }

        public EchoScannerTcpClient(string pairingJson)
        {
            pairing = JObject.Parse(pairingJson ?? throw new ArgumentNullException(nameof(pairingJson)));
            if ((string)pairing["contract"] != "echo-scanner" || (int?)pairing["version"] != 1 ||
                !System.Net.IPAddress.TryParse((string)pairing["address"], out var address) || address.AddressFamily != AddressFamily.InterNetwork ||
                (int?)pairing["port"] is not int port || port < 1 || port > 65535 ||
                string.IsNullOrEmpty((string)pairing["sessionId"]) || string.IsNullOrEmpty((string)pairing["pairKey"]))
                throw new InvalidDataException("QR ghép cặp không đúng ECHO Scanner v1.");
            var expiry = DateTimeOffset.Parse((string)pairing["expiresAtUtc"], System.Globalization.CultureInfo.InvariantCulture);
            if (expiry <= DateTimeOffset.UtcNow) throw new InvalidDataException("QR ghép cặp đã hết hạn.");
        }

        public void Start()
        {
            if (worker != null) return;
            worker = new Thread(Run) { IsBackground = true, Name = "ECHO Scanner LAN" };
            worker.Start();
        }

        public bool Send(string type, JObject payload)
        {
            var snapshot = LatestSnapshot;
            if (!connected || snapshot == null || string.IsNullOrEmpty(type) || payload == null) return false;
            foreach (string field in new[] { "resumeToken", "eventId", "payload", "status", "reason", "originalStatus" }) snapshot.Remove(field);
            snapshot["type"] = type;
            snapshot["eventId"] = Guid.NewGuid().ToString("N");
            snapshot["payload"] = payload.DeepClone();
            return outgoing.TryAdd(snapshot);
        }

        public void Pump()
        {
            while (incoming.TryDequeue(out var message))
            {
                string kind = (string)message["_localEvent"];
                message.Remove("_localEvent");
                if (kind == "connection") ConnectionChanged?.Invoke((string)message["text"]);
                else
                {
                    string type = (string)message["type"];
                    if (type is "session" or "snapshot" or "ack")
                    {
                        lock (gate)
                        {
                            if (latest == null) latest = (JObject)message.DeepClone();
                            else
                            {
                                foreach (var property in message.Properties()) latest[property.Name] = property.Value?.DeepClone();
                            }
                            if ((string)message["deviceId"] is string id) deviceId = id;
                            if ((string)message["resumeToken"] is string token) resumeToken = token;
                        }
                    }
                    Message?.Invoke(message);
                }
            }
        }

        void PublishConnection(string text) => incoming.Enqueue(new JObject { ["_localEvent"] = "connection", ["text"] = text });

        void Run()
        {
            while (!cancel.IsCancellationRequested)
            {
                try
                {
                    using var socket = new TcpClient();
                    var address = System.Net.IPAddress.Parse((string)pairing["address"]);
                    socket.Connect(address, (int)pairing["port"]);
                    socket.ReceiveTimeout = 16000;
                    socket.SendTimeout = 5000;
                    using var stream = socket.GetStream();
                    Establish(stream);
                    connected = true;
                    PublishConnection("Kết nối PC thành công.");
                    long lastHeartbeat = MonotonicClock.ElapsedMilliseconds;
                    while (!cancel.IsCancellationRequested && socket.Connected)
                    {
                        if (outgoing.TryTake(out var message, 250, cancel.Token))
                        {
                            Write(stream, message, TrafficKey("c2s"), "c2s");
                            var reply = Read(stream, TrafficKey("s2c"), "s2c");
                            incoming.Enqueue(reply);
                            lastHeartbeat = MonotonicClock.ElapsedMilliseconds;
                            if ((string)reply["phase"] is "Completed" or "Cancelled" or "Expired") return;
                        }
                        else if (MonotonicClock.ElapsedMilliseconds - lastHeartbeat >= 5000)
                        {
                            var snapshot = LatestSnapshot ?? new JObject();
                            foreach (string field in new[] { "resumeToken", "eventId", "payload", "status", "reason", "originalStatus" }) snapshot.Remove(field);
                            snapshot["type"] = "heartbeat";
                            Write(stream, snapshot, TrafficKey("c2s"), "c2s");
                            incoming.Enqueue(Read(stream, TrafficKey("s2c"), "s2c"));
                            lastHeartbeat = MonotonicClock.ElapsedMilliseconds;
                        }
                    }
                }
                catch (OperationCanceledException) { break; }
                catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException or
                                           JsonException or FormatException or CryptographicException or InvalidDataException)
                {
                    connected = false;
                    PublishConnection("Mất kết nối với PC; đang thử kết nối lại.");
                    if (cancel.Token.WaitHandle.WaitOne(1500)) break;
                }
                finally { connected = false; }
            }
        }

        void Establish(NetworkStream stream)
        {
            byte[] pairKey = Decode((string)pairing["pairKey"]);
            byte[] clientNonce = RandomBytes(32);
            string clientToken = Base64Url(clientNonce);
            bool reconnect = !string.IsNullOrEmpty(deviceId) && !string.IsNullOrEmpty(resumeToken);
            string operation = reconnect ? "reconnect" : "pair";
            var hello = new JObject
            {
                ["type"] = "hello", ["contract"] = "echo-scanner", ["version"] = 1,
                ["sessionId"] = (string)pairing["sessionId"], ["operation"] = operation,
                ["clientNonce"] = clientToken
            };
            if (reconnect) { hello["deviceId"] = deviceId; hello["resumeToken"] = resumeToken; }
            Write(stream, hello, pairKey, "handshake-c2s");
            var challenge = Read(stream, pairKey, "handshake-s2c");
            string serverToken = (string)challenge["serverNonce"];
            if ((string)challenge["type"] != "challenge" || !FixedEquals(Decode((string)challenge["proof"]),
                Proof(pairKey, (string)pairing["sessionId"], clientToken, serverToken, "s2c", operation)))
                throw new InvalidDataException("Bắt tay ECHO Scanner không hợp lệ.");
            Write(stream, new JObject { ["type"] = "proof", ["proof"] = Base64Url(Proof(pairKey,
                (string)pairing["sessionId"], clientToken, serverToken, "c2s", operation)) }, pairKey, "handshake-c2s");
            JObject session = Read(stream, TrafficKey(pairKey, Decode(serverToken), clientNonce, "s2c"), "s2c");
            if ((string)session["type"] != "session" || (string)session["contract"] != "echo-scanner")
                throw new InvalidDataException("PC từ chối phiên ECHO Scanner.");
            lock (gate)
            {
                latest = session;
                deviceId = (string)session["deviceId"];
                resumeToken = (string)session["resumeToken"];
                trafficUp = TrafficKey(pairKey, Decode(serverToken), clientNonce, "c2s");
                trafficDown = TrafficKey(pairKey, Decode(serverToken), clientNonce, "s2c");
            }
            incoming.Enqueue((JObject)session.DeepClone());
        }

        byte[] TrafficKey(string direction)
        {
            lock (gate) return direction == "c2s" ? trafficUp : trafficDown;
        }
        static byte[] TrafficKey(byte[] pairKey, byte[] server, byte[] client, string direction)
        {
            // The reconnect loop already negotiated fresh nonces. Store those on the pairing object for this socket.
            if (server == null || client == null) throw new InvalidOperationException("Traffic keys must be initialized by handshake.");
            var salt = new byte[64]; Buffer.BlockCopy(server, 0, salt, 0, 32); Buffer.BlockCopy(client, 0, salt, 32, 32);
            byte[] prk = Hmac(salt, pairKey);
            return Hmac(prk, Utf8.GetBytes("ECHO-SCANNER/1|traffic|" + direction + "\u0001"));
        }

        static byte[] RandomBytes(int n) { var b = new byte[n]; using var r = RandomNumberGenerator.Create(); r.GetBytes(b); return b; }
        static byte[] Hmac(byte[] key, byte[] data) { using var h = new HMACSHA256(key); return h.ComputeHash(data); }
        static byte[] Tagged(byte[] key, string direction, byte[] json)
        {
            byte[] label = Utf8.GetBytes("ECHO-SCANNER/1|" + direction + "|");
            var bytes = new byte[label.Length + json.Length]; Buffer.BlockCopy(label, 0, bytes, 0, label.Length); Buffer.BlockCopy(json, 0, bytes, label.Length, json.Length);
            return Hmac(key, bytes);
        }
        static byte[] Proof(byte[] key, string session, string client, string server, string direction, string op)
        {
            using var data = new MemoryStream();
            foreach (string value in new[] { session, client, server, "1", direction, op })
            {
                byte[] field = Utf8.GetBytes(value); WriteLength(data, field.Length); data.Write(field, 0, field.Length);
            }
            return Tagged(key, "proof", data.ToArray());
        }
        static byte[] Decode(string value)
        {
            if (value == null || value.Length != 43) throw new InvalidDataException("Token ECHO Scanner sai định dạng.");
            var bytes = Convert.FromBase64String(value.Replace('-', '+').Replace('_', '/') + "=");
            if (Base64Url(bytes) != value) throw new InvalidDataException("Token ECHO Scanner sai định dạng.");
            return bytes;
        }
        static string Base64Url(byte[] data) => Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        static bool FixedEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false; int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i]; return diff == 0;
        }
        static void WriteLength(Stream s, int n) { s.WriteByte((byte)(n >> 24)); s.WriteByte((byte)(n >> 16)); s.WriteByte((byte)(n >> 8)); s.WriteByte((byte)n); }
        static void Write(NetworkStream stream, JObject json, byte[] key, string direction)
        {
            byte[] data = Utf8.GetBytes(json.ToString(Formatting.None));
            if (data.Length + 32 > MaximumFrame) throw new InvalidDataException("Gói ECHO Scanner quá lớn.");
            WriteLength(stream, data.Length + 32); stream.Write(Tagged(key, direction, data), 0, 32); stream.Write(data, 0, data.Length);
        }
        static JObject Read(NetworkStream stream, byte[] key, string direction)
        {
            var header = ReadBytes(stream, 4); int length = (header[0] << 24) | (header[1] << 16) | (header[2] << 8) | header[3];
            if (length <= 32 || length > MaximumFrame) throw new InvalidDataException("Độ dài gói ECHO Scanner không hợp lệ.");
            byte[] frame = ReadBytes(stream, length); var mac = new byte[32]; Buffer.BlockCopy(frame, 0, mac, 0, 32);
            var json = new byte[length - 32]; Buffer.BlockCopy(frame, 32, json, 0, json.Length);
            if (!FixedEquals(mac, Tagged(key, direction, json))) throw new InvalidDataException("Chữ ký gói ECHO Scanner không hợp lệ.");
            using var reader = new JsonTextReader(new StringReader(Utf8.GetString(json))) { MaxDepth = 12, DateParseHandling = DateParseHandling.None };
            JObject result = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            if (reader.Read()) throw new InvalidDataException("Dữ liệu thừa trong gói ECHO Scanner."); return result;
        }
        static byte[] ReadBytes(NetworkStream stream, int size)
        {
            var buffer = new byte[size]; int offset = 0;
            while (offset < size) { int n = stream.Read(buffer, offset, size - offset); if (n == 0) throw new EndOfStreamException(); offset += n; }
            return buffer;
        }

        public void Dispose()
        {
            cancel.Cancel(); outgoing.CompleteAdding();
            if (worker != null && worker.IsAlive) worker.Join(1000);
            connected = false;
        }
    }
}
