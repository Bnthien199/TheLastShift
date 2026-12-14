using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using NUnit.Framework;
using TheLastShift.AI;
using TheLastShift.Progression;
using UnityEngine;

namespace TheLastShift.Tests
{
    public sealed class StealthAndScannerModeTests
    {
        // ---- Tiếng động và ngồi trốn ----

        [Test]
        public void CrouchingMakesNoFootsteps()
        {
            Assert.That(HospitalNoise.FootstepFor(1.3f, true), Is.Null);
            Assert.That(HospitalNoise.FootstepFor(5f, true), Is.Null);
            Assert.That(HospitalNoise.FootstepFor(0.05f, false), Is.Null);
            Assert.That(HospitalNoise.FootstepFor(3f, false), Is.EqualTo(NoiseKind.Footstep));
            Assert.That(HospitalNoise.FootstepFor(5f, false), Is.EqualTo(NoiseKind.Sprint));
        }

        [Test]
        public void LouderActionsCarryFurther()
        {
            Assert.That(HospitalNoise.RadiusOf(NoiseKind.Sprint), Is.GreaterThan(HospitalNoise.RadiusOf(NoiseKind.Footstep)));
            Assert.That(HospitalNoise.RadiusOf(NoiseKind.Document), Is.GreaterThan(HospitalNoise.RadiusOf(NoiseKind.Pickup)));
            Assert.That(HospitalNoise.RadiusOf(NoiseKind.Machine), Is.GreaterThan(HospitalNoise.RadiusOf(NoiseKind.Door)));
        }

        [Test]
        public void NoiseStaysOnItsFloor()
        {
            var reading201 = new NoiseEvent(new Vector3(-15.5f, 4f, 12f), HospitalNoise.RadiusOf(NoiseKind.Document), NoiseKind.Document);
            Assert.That(HospitalNoise.Audible(new Vector3(-10f, 5.5f, 9f), reading201, false), Is.True, "Watcher cùng tầng 2, cách ~6 m");
            Assert.That(HospitalNoise.Audible(new Vector3(-10f, 1.5f, 9f), reading201, false), Is.False, "tầng 1 ngay bên dưới");
            Assert.That(HospitalNoise.Audible(new Vector3(-10f, 9.5f, 9f), reading201, false), Is.False, "tầng 3 ngay bên trên");
        }

        [Test]
        public void WallsMuffleNoise()
        {
            var door = new NoiseEvent(Vector3.zero, 10f, NoiseKind.Door);
            var ear = new Vector3(8f, 1.5f, 0f);
            Assert.That(HospitalNoise.Audible(ear, door, false), Is.True);
            Assert.That(HospitalNoise.Audible(ear, door, true), Is.False, "10 m × 0,55 = 5,5 m < 8 m");
        }

        [Test]
        public void EmitReachesListenersAndIgnoresSilence()
        {
            int heard = 0; NoiseEvent last = default;
            System.Action<NoiseEvent> listener = n => { heard++; last = n; };
            HospitalNoise.Emitted += listener;
            try
            {
                HospitalNoise.Emit(new Vector3(1, 4, 2), NoiseKind.Keypad);
                HospitalNoise.Emit(Vector3.zero, 0f, NoiseKind.Footstep);
                HospitalNoise.Emit(Vector3.zero, float.NaN, NoiseKind.Footstep);
            }
            finally { HospitalNoise.Emitted -= listener; }
            Assert.That(heard, Is.EqualTo(1));
            Assert.That(last.Kind, Is.EqualTo(NoiseKind.Keypad));
            Assert.That(last.Radius, Is.EqualTo(HospitalNoise.RadiusOf(NoiseKind.Keypad)));
        }

        // ---- AR là luồng chính trên PC ----

        [TestCase(RuntimePlatform.WindowsPlayer, new string[0], RecoveryMode.PCScanner)]
        [TestCase(RuntimePlatform.WindowsEditor, new string[0], RecoveryMode.PCScanner)]
        [TestCase(RuntimePlatform.WindowsPlayer, new[] { "-echo-scanner" }, RecoveryMode.PCScanner)]
        [TestCase(RuntimePlatform.WindowsPlayer, new[] { "-echo-bench" }, RecoveryMode.WindowsBench)]
        [TestCase(RuntimePlatform.Android, new string[0], RecoveryMode.AndroidTechnology)]
        [TestCase(RuntimePlatform.OSXEditor, new string[0], RecoveryMode.WindowsBench)]
        public void PcDefaultsToArScanner(RuntimePlatform platform, string[] args, RecoveryMode expected) =>
            Assert.That(GameProgressionManager.DefaultMode(platform, args), Is.EqualTo(expected));

        static MissionRun AtRecovery(RecoveryMode mode)
        {
            var run = new MissionRun(mode);
            foreach (var id in new[] { "flashlight", "security_shift_101", "security_keycard", "fuse_01", "fuse_02", "power_restored", "patient_echo_017", "keypad_solved" })
                run.Observe(id);
            Assert.That(run.State(MissionStage.Recovery), Is.EqualTo(MissionState.Available));
            return run;
        }

        [Test]
        public void ScannerRunCanFallBackToBenchAndKeepsEarlierLearning()
        {
            var run = AtRecovery(RecoveryMode.PCScanner);
            var scannerRequest = run.BeginRecovery();
            Assert.That(scannerRequest.Mode, Is.EqualTo(RecoveryMode.PCScanner));
            int before = run.LearningActions.Count;
            Assert.That(before, Is.GreaterThan(0));

            Assert.That(run.FallBackToBench(), Is.True);
            Assert.That(run.Mode, Is.EqualTo(RecoveryMode.WindowsBench));
            Assert.That(run.IsActiveRequest(scannerRequest), Is.False, "yêu cầu AR cũ bị hủy");
            Assert.That(run.LearningActions.Count, Is.EqualTo(before));
            Assert.That(run.LearningActions.All(a => a.ExecutionMode == RecoveryMode.WindowsBench), Is.True);
            Assert.That(run.Objective, Does.Contain("bàn sửa chữa"));

            var bench = run.BeginRecovery();
            Assert.That(bench.Mode, Is.EqualTo(RecoveryMode.WindowsBench));
            var result = new RecoveryResult
            {
                Version = RecoveryRequest.Version, MissionId = RecoveryRequest.MissionId, RunId = run.RunId,
                RequestId = bench.RequestId, Mode = RecoveryMode.WindowsBench, Status = RecoveryStatus.Completed,
                BatteryAA = true, FunctionVerified = true, Polarity = true, Wired = true, SwitchClosed = true, CircuitPassed = true
            };
            Assert.That(run.Submit(bench, result), Is.True);
            Assert.That(run.Done(MissionStage.Recovery), Is.True);
            Assert.That(run.FallBackToBench(), Is.False, "chỉ chuyển được trước khi khôi phục xong");
        }

        [Test]
        public void OnlyScannerRunsFallBack()
        {
            Assert.That(AtRecovery(RecoveryMode.WindowsBench).FallBackToBench(), Is.False);
            Assert.That(AtRecovery(RecoveryMode.AndroidTechnology).FallBackToBench(), Is.False);
        }

        [Test]
        public void ScannerObjectiveTellsPlayerToPairPhone() =>
            Assert.That(AtRecovery(RecoveryMode.PCScanner).Objective, Does.Contain("ECHO Scanner"));

        // ---- Chọn mạng LAN khi máy có card ảo ----

        static ScannerConfiguration.LanCandidate Nic(string name, string ip, bool gateway, NetworkInterfaceType type = NetworkInterfaceType.Wireless80211, string description = "") =>
            new ScannerConfiguration.LanCandidate(name, description, type, gateway, IPAddress.Parse(ip));

        [Test]
        public void PicksRealWifiOverDockerAndWslAdapters()
        {
            var picked = ScannerConfiguration.PickLan(new[]
            {
                Nic("vEthernet (WSL)", "172.29.160.1", false, NetworkInterfaceType.Ethernet, "Hyper-V Virtual Ethernet Adapter"),
                Nic("vEthernet (Default Switch)", "172.18.0.1", false, NetworkInterfaceType.Ethernet),
                Nic("Wi-Fi", "192.168.1.23", true),
                Nic("Docker", "10.0.75.1", false, NetworkInterfaceType.Ethernet, "DockerNAT"),
            });
            Assert.That(picked, Is.EqualTo(IPAddress.Parse("192.168.1.23")));
        }

        [Test]
        public void PrefersAdapterWithGateway()
        {
            var picked = ScannerConfiguration.PickLan(new[]
            {
                Nic("Ethernet 2", "10.10.0.5", false, NetworkInterfaceType.Ethernet),
                Nic("Wi-Fi", "192.168.0.8", true),
            });
            Assert.That(picked, Is.EqualTo(IPAddress.Parse("192.168.0.8")));
        }

        [Test]
        public void PrefersWifiOverPhoneUsbTethering()
        {
            var picked = ScannerConfiguration.PickLan(new[]
            {
                Nic("Ethernet 3", "10.250.151.197", true, NetworkInterfaceType.Ethernet, "SAMSUNG Mobile USB Remote NDIS Network Device"),
                Nic("Wi-Fi", "192.168.1.4", true),
            });
            Assert.That(picked, Is.EqualTo(IPAddress.Parse("192.168.1.4")));
        }

        [Test]
        public void UsesUsbTetheringWhenItIsTheOnlyLan() =>
            Assert.That(ScannerConfiguration.PickLan(new[]
            {
                Nic("Ethernet 3", "10.250.151.197", true, NetworkInterfaceType.Ethernet, "SAMSUNG Mobile USB Remote NDIS Network Device"),
            }), Is.EqualTo(IPAddress.Parse("10.250.151.197")));

        [Test]
        public void AmbiguousOrPublicAddressesAreNotGuessed()
        {
            Assert.That(ScannerConfiguration.PickLan(new[] { Nic("Wi-Fi", "192.168.0.8", true), Nic("Ethernet", "192.168.1.9", true, NetworkInterfaceType.Ethernet) }), Is.Null);
            Assert.That(ScannerConfiguration.PickLan(new[] { Nic("Wi-Fi", "8.8.8.8", true) }), Is.Null);
            Assert.That(ScannerConfiguration.PickLan(new ScannerConfiguration.LanCandidate[0]), Is.Null);
        }
    }
}
