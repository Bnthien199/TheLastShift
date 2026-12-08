using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TheLastShift.Progression;
namespace TheLastShift.Tests
{
    public sealed class Journal015DataTests
    {
        [Test] public void EarlyEvidenceAndWindowsPracticeUseIndependentGates()
        {
            var run=new MissionRun(RecoveryMode.WindowsBench);
            var catalog=JournalCatalog.Records;
            Assert.That(catalog.Select(e=>e.Id),Is.Unique);
            Assert.That(catalog.Any(e=>e.Available(run,false,false)),Is.False);
            var record=typeof(MissionRun).GetMethod("Observe",BindingFlags.Instance|BindingFlags.NonPublic);
            record.Invoke(run,new object[]{"evidence_303"});
            Assert.That(catalog.Where(e=>e.Available(run,false,false)).Select(e=>e.Id),Is.EquivalentTo(new[]{"bed"}));
            Assert.That(run.Authorized301 || run.CanOpen205,Is.False);
            record.Invoke(run,new object[]{"windows_bench_completed"});
            int before=run.LearningActions.Count;
            for(int i=0;i<2;i++)
            {
                var available=catalog.Where(e=>e.Available(run,true,true)).Select(e=>e.Id).ToArray();
                Assert.That(available,Does.Contain("win"));Assert.That(available,Does.Contain("device"));
                Assert.That(available,Does.Not.Contain("ar"));Assert.That(available,Does.Not.Contain("recognition"));
                Assert.That(available,Does.Not.Contain("patient"));Assert.That(available,Does.Not.Contain("format"));
            }
            Assert.That(run.LearningActions.Count,Is.EqualTo(before));
        }
    }
}
