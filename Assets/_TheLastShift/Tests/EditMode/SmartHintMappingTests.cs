using NUnit.Framework;
using System.Reflection;
using TheLastShift.Progression;

namespace TheLastShift.Tests
{
    public class SmartHintMappingTests
    {
        private static void Record(MissionRun r,params string[] facts)
        {
            var method=typeof(MissionRun).GetMethod("Observe",BindingFlags.NonPublic|BindingFlags.Instance);
            foreach(var fact in facts)method.Invoke(r,new object[]{fact});
        }
        private static void Check(MissionRun run,string expected,RepairCircuit circuit=null)
        {
            var entry=SmartHintCatalog.Resolve(run,null,circuit);
            Assert.That(entry.ObjectiveId,Is.EqualTo(expected));
            Assert.That(new[]{entry.Content(1),entry.Content(2),entry.Content(3)},Is.Unique);
            Assert.That(entry.HintId(1),Is.Not.EqualTo(entry.HintId(3)));
        }
        [TestCase(RecoveryMode.WindowsBench)]
        [TestCase(RecoveryMode.AndroidTechnology)]
        public void OrderedObjectivesAndEarlyEvidence(RecoveryMode mode)
        {
            var r=new MissionRun(mode);
            Record(r,"evidence_303"); Check(r,"shift");
            Record(r,"security_shift_101"); Check(r,"torch");
            Record(r,"flashlight"); Check(r,"card");
            Record(r,"security_keycard"); Check(r,"f01");
            Record(r,"fuse_01"); Check(r,"f02");
            Record(r,"fuse_02"); Check(r,"sheet");
            Record(r,"power_restored"); Check(r,"file");
            Assert.That(SmartHintCatalog.Resolve(r,null,null,true).Content(3),Does.Not.Contain("1408"));
            Record(r,"patient_echo_017"); Check(r,"date");
            Assert.That(SmartHintCatalog.Resolve(r,null,null,true).ObjectiveId,Is.EqualTo("code"));
            Record(r,"keypad_solved");
            if(mode==RecoveryMode.AndroidTechnology){Check(r,"android");return;}
            Check(r,"bench");
            var c=new RepairCircuit(); c.Select("usb_cable");Check(r,"component",c);
            c.Select("battery_aa");Check(r,"fit",c);
            c.Fit(true);Check(r,"polarity",c);c.ToggleSwitch();Check(r,"open",c);
            c.ToggleSwitch();c.Rotate();Check(r,"supply",c);c.Connect(true,true);Check(r,"returnlead",c);

            c.Connect(false,false);Check(r,"returnlead",c);c.Connect(false,true);Check(r,"switch",c);
            c.ToggleSwitch();Check(r,"test",c);
            Assert.That(r.Authorized301,Is.False);
            Record(r,"device_restored");Check(r,"station");
            Record(r,"station_used");Check(r,"compare");
            Assert.That(SmartHintCatalog.Resolve(r,null,null,false,true).ObjectiveId,Is.EqualTo("verify"));
            Assert.That(r.CanOpen205,Is.False);
            Record(r,"analysis_verified");Check(r,"unlock");
            Record(r,"isolation_unlocked");Check(r,"key");
            Record(r,"escape_key");Check(r,"exit");
            Record(r,"exit_open");Assert.That(SmartHintCatalog.Resolve(r),Is.Null);
            Record(r,"ending_started");Check(r,"ending");
        }
    }
}
