using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using TheLastShift.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastShift.Tests
{
    // Observations are synthetic here only. ScannerIntegrationTests covers the real TCP exchange.
    internal static class Scanner204PlaySupport
    {
        internal static IEnumerator Solve(GameProgressionManager manager, Func<string, IEnumerator> press)
        {
            var run = manager.Missions;
            var qr = GameObject.Find("ScannerPairingQr")?.GetComponent<RawImage>();
            Assert.That(qr, Is.Not.Null, manager.Workstation.ScannerStartError);
            Assert.That(qr.texture, Is.Not.Null);
            Assert.That(GameObject.Find("Inspection camera"), Is.Null);
            Assert.That(manager.Hints.Current.ObjectiveId, Is.EqualTo("scanner"));
            var session = (ScannerSession)typeof(FieldWorkstation).GetField("scanner",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(manager.Workstation);
            Assert.That(session.Establish("pair", null, null), Is.Not.Null);
            Assert.That(qr.gameObject.activeSelf, Is.False);
            var marker = new JObject
            {
                ["markerId"] = ScannerSession.Marker, ["clueId"] = ScannerSession.Clue,
                ["trackingStatus"] = "Tracking", ["trackedForMs"] = 600, ["cluePresented"] = true
            };
            Assert.That((string)Send(session, "marker.clue_discovered", marker)["reason"], Is.EqualTo("PHASE_STALE"));
            var recognition = new JObject
            {
                ["modelVersion"] = "integration-fixture", ["predictedClassId"] = "battery_aa",
                ["confidence"] = .95, ["acceptedByModel"] = true
            };
            Assert.That((string)Send(session, "recognition.result", recognition)["status"], Is.EqualTo("accepted"));
            Assert.That(run.Authorized301, Is.False);
            yield return press("Lưu và truyền dữ liệu");
            Assert.That(session.Phase, Is.EqualTo(ScannerPhase.VerifyFunction));
            yield return press("Cấp điện cho tải");
            Assert.That(session.Phase, Is.EqualTo(ScannerPhase.ScanMarker));
            Assert.That(GameObject.Find("Inspection camera"), Is.Null);
            Assert.That((string)Send(session, "marker.clue_discovered", marker)["status"], Is.EqualTo("accepted"));
            Assert.That(run.Authorized301, Is.False);
            Assert.That(GameObject.Find("FieldWorkstation").GetComponentsInChildren<Button>()
                .Any(x => x.GetComponentInChildren<Text>().text == "Pin AA"), Is.False);
            yield return press("Lắp vào cổng dữ liệu");
            yield return press("Lắp vào khoang nguồn");
            yield return press("Kiểm tra thiết bị");
            Assert.That(run.Authorized301, Is.False);
            yield return press("Đảo chiều pin");
            yield return press("Cầm dây P"); yield return press("Cọc IN");
            yield return press("Cầm dây OUT"); yield return press("Cọc R");
            yield return press("Đổi trạng thái công tắc");
            yield return press("Kiểm tra thiết bị");
            Assert.That(run.Authorized301, Is.True);
            Assert.That(run.Has("ar_clue_discovered"), Is.True);
            Assert.That(run.Has("windows_bench_completed"), Is.False);
        }

        static JObject Send(ScannerSession session, string type, JObject payload)
        {
            var message = session.Snapshot(type);
            message["eventId"] = Guid.NewGuid().ToString("N");
            message["payload"] = payload;
            return session.Receive(message, Encoding.UTF8.GetBytes(message.ToString(Newtonsoft.Json.Formatting.None)));
        }
    }
}
