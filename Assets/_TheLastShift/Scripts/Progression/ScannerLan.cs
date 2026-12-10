using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace TheLastShift.Progression
{
    internal static class ScannerWire
    {
        const int MaximumFrame = 32768;
        static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        internal static bool FixedEquals(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        static byte[] Hmac(byte[] key, byte[] data)
        {
            using var mac = new HMACSHA256(key);
            return mac.ComputeHash(data);
        }

        static byte[] Tagged(byte[] key, string direction, byte[] json)
        {
            byte[] tag = Utf8.GetBytes("ECHO-SCANNER/1|" + direction + "|");
            var payload = new byte[tag.Length + json.Length];
            Buffer.BlockCopy(tag, 0, payload, 0, tag.Length);
            Buffer.BlockCopy(json, 0, payload, tag.Length, json.Length);
            return Hmac(key, payload);
        }

        internal static byte[] Decode(string value)
        {
            if (value == null || value.Length != 43) throw new InvalidDataException();
            var bytes = Convert.FromBase64String(value.Replace('-', '+').Replace('_', '/') + "=");
            if (ScannerSession.Base64Url(bytes) != value) throw new InvalidDataException();
            return bytes;
        }

        internal static byte[] Proof(byte[] key, string session, string clientNonce, string serverNonce, string direction, string operation)
        {
            using var data = new MemoryStream();
            foreach (string value in new[] { session, clientNonce, serverNonce, "1", direction, operation })
            {
                byte[] field = Utf8.GetBytes(value);
                WriteLength(data, field.Length);
                data.Write(field, 0, field.Length);
            }
            return Tagged(key, "proof", data.ToArray());
        }

        internal static byte[] TrafficKey(byte[] pairKey, byte[] pc, byte[] scanner, string direction)
        {
            var salt = new byte[64];
            Buffer.BlockCopy(pc, 0, salt, 0, 32);
            Buffer.BlockCopy(scanner, 0, salt, 32, 32);
            byte[] prk = Hmac(salt, pairKey);
            return Hmac(prk, Utf8.GetBytes("ECHO-SCANNER/1|traffic|" + direction + "\u0001"));
        }

        internal static void Write(NetworkStream stream, JObject value, byte[] key, string direction)
        {
            byte[] json = Utf8.GetBytes(value.ToString(Formatting.None));
            if (json.Length + 32 > MaximumFrame) throw new InvalidDataException();
            WriteLength(stream, json.Length + 32);
            stream.Write(Tagged(key, direction, json), 0, 32);
            stream.Write(json, 0, json.Length);
        }

        static void WriteLength(Stream stream, int size)
        {
            var header = new[] { (byte)(size >> 24), (byte)(size >> 16), (byte)(size >> 8), (byte)size };
            stream.Write(header, 0, header.Length);
        }

        internal static JObject Read(NetworkStream stream, byte[] key, string direction, int timeout, out byte[] raw)
        {
            var stopwatch = Stopwatch.StartNew();
            byte[] header = ReadBytes(stream, 4, timeout, stopwatch);
            int length = (header[0] << 24) | (header[1] << 16) | (header[2] << 8) | header[3];
            if (length <= 32 || length > MaximumFrame) throw new InvalidDataException();
            byte[] frame = ReadBytes(stream, length, timeout, stopwatch);
            raw = new byte[length - 32];
            Buffer.BlockCopy(frame, 32, raw, 0, raw.Length);
            var mac = new byte[32];
            Buffer.BlockCopy(frame, 0, mac, 0, mac.Length);
            if (!FixedEquals(mac, Tagged(key, direction, raw))) throw new InvalidDataException();
            using var reader = new JsonTextReader(new StringReader(Utf8.GetString(raw))) { MaxDepth = 12, DateParseHandling = DateParseHandling.None };
            var result = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            if (reader.Read()) throw new InvalidDataException();
            return result;
        }

        static byte[] ReadBytes(NetworkStream stream, int count, int timeout, Stopwatch stopwatch)
        {
            var bytes = new byte[count];
            for (int offset = 0; offset < count;)
            {
                int remaining = timeout - (int)stopwatch.ElapsedMilliseconds;
                if (remaining <= 0) throw new IOException();
                stream.ReadTimeout = remaining;
                int received = stream.Read(bytes, offset, count - offset);
                if (received == 0) throw new EndOfStreamException();
                offset += received;
            }
            return bytes;
        }
    }

    internal sealed class ScannerLan : IDisposable
    {
        readonly ScannerSession session;
        readonly TcpListener listener;
        readonly ConcurrentQueue<(Func<JObject> action, TaskCompletionSource<JObject> reply)> work = new();
        readonly object gate = new();
        volatile bool stopped;
        volatile JObject finalMessage;
        TcpClient client;
        public IPEndPoint Endpoint => (IPEndPoint)listener.LocalEndpoint;

        public ScannerLan(ScannerSession session, IPAddress address)
        {
            this.session = session;
            listener = new TcpListener(address, 0);
            listener.Start(2);
            _ = Task.Run(Listen);
        }

        public void Pump()
        {
            session.Tick();
            // Do not let a network peer monopolize one Unity update.
            for (int i = 0; i < 8 && work.TryDequeue(out var item); i++)
                if (!item.reply.Task.IsCompleted)
                    item.reply.TrySetResult(stopped ? null : item.action());
            if (session.Terminal) End(session.Snapshot("session.ended"));
        }

        // A connected Scanner gets the final snapshot on its next heartbeat.
        // No Unity object or session authority survives the overlay.
        public void End(JObject snapshot)
        {
            lock (gate)
            {
                if (stopped || finalMessage != null) return;
                finalMessage = snapshot;
                listener.Stop();
            }
            while (work.TryDequeue(out var item)) item.reply.TrySetResult(snapshot);
            _ = Task.Delay(6000).ContinueWith(_ => Dispose(), TaskScheduler.Default);
        }

        JObject OnMain(Func<JObject> action)
        {
            var reply = new TaskCompletionSource<JObject>(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (gate)
            {
                if (stopped) return null;
                if (finalMessage != null) return finalMessage;
                work.Enqueue((action, reply));
            }
            if (reply.Task.Wait(5000)) return reply.Task.Result;
            reply.TrySetResult(null);
            return null;
        }

        void Listen()
        {
            while (!stopped)
            {
                TcpClient socket;
                try { socket = listener.AcceptTcpClient(); }
                catch (SocketException) { return; }
                catch (InvalidOperationException) { return; }
                using (socket)
                {
                    lock (gate)
                    {
                        if (stopped) return;
                        client = socket;
                    }
                    bool established = false;
                    try
                    {
                        var stream = socket.GetStream();
                        stream.WriteTimeout = 5000;
                        var hello = ScannerWire.Read(stream, session.PairKey, "handshake-c2s", 5000, out _);
                        string op = ScannerSession.String(hello, "operation");
                        if (ScannerSession.String(hello, "type") != "hello" ||
                            ScannerSession.String(hello, "contract") != ScannerSession.Contract ||
                            ScannerSession.Integer(hello, "version") != ScannerSession.Version ||
                            ScannerSession.String(hello, "sessionId") != session.SessionId ||
                            op is not ("pair" or "reconnect")) continue;
                        string clientNonce = ScannerSession.String(hello, "clientNonce");
                        byte[] clientBytes = ScannerWire.Decode(clientNonce);
                        byte[] serverBytes = ScannerSession.RandomBytes(32);
                        string serverNonce = ScannerSession.Base64Url(serverBytes);
                        ScannerWire.Write(stream, new JObject
                        {
                            ["type"] = "challenge", ["sessionId"] = session.SessionId, ["serverNonce"] = serverNonce,
                            ["proof"] = ScannerSession.Base64Url(ScannerWire.Proof(session.PairKey, session.SessionId, clientNonce, serverNonce, "s2c", op))
                        }, session.PairKey, "handshake-s2c");
                        var proof = ScannerWire.Read(stream, session.PairKey, "handshake-c2s", 5000, out _);
                        if (ScannerSession.String(proof, "type") != "proof" ||
                            !ScannerWire.FixedEquals(ScannerWire.Decode(ScannerSession.String(proof, "proof")),
                                ScannerWire.Proof(session.PairKey, session.SessionId, clientNonce, serverNonce, "c2s", op))) continue;

                        var snapshot = OnMain(() => session.Establish(op, ScannerSession.String(hello, "deviceId"), ScannerSession.String(hello, "resumeToken")));
                        if (snapshot == null || ScannerSession.String(snapshot, "type") != "session") continue;
                        established = true;
                        byte[] incoming = ScannerWire.TrafficKey(session.PairKey, serverBytes, clientBytes, "c2s");
                        byte[] outgoing = ScannerWire.TrafficKey(session.PairKey, serverBytes, clientBytes, "s2c");
                        ScannerWire.Write(stream, snapshot, outgoing, "s2c");
                        while (!stopped)
                        {
                            var message = ScannerWire.Read(stream, incoming, "c2s", 15000, out var raw);
                            var response = OnMain(() => session.Receive(message, raw));
                            if (response == null) break;
                            ScannerWire.Write(stream, response, outgoing, "s2c");
                            if (ScannerSession.String(response, "phase") is "Completed" or "Cancelled" or "Expired") break;
                        }
                    }
                    catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException or
                                              JsonException or FormatException or DecoderFallbackException or InvalidDataException) { }
                    finally
                    {
                        if (established && !stopped && finalMessage == null) OnMain(() => { session.Disconnect(); return null; });
                        lock (gate) if (client == socket) client = null;
                    }
                }
            }
        }

        public void Dispose()
        {
            lock (gate)
            {
                if (stopped) return;
                stopped = true;
                listener.Stop();
                client?.Dispose();
            }
            while (work.TryDequeue(out var item)) item.reply.TrySetResult(null);
        }
    }
}
