using NUnit.Framework;
using TheLastShift.Progression;
namespace TheLastShift.Tests
{
    public class RepairCircuitTests
    {
        [TestCase("cable")][TestCase("other")][TestCase("key")][TestCase("flashlight")][TestCase("plastic_card")]
        public void DistractorsCannotPowerLoad(string id)
        {
            var c=new RepairCircuit();
            Assert.That(c.Select(id),Is.False);Assert.That(c.Fit(true),Is.False);Assert.That(c.Fault(),Is.Not.Null);
        }
        [TestCase("battery_aa")][TestCase("battery_aaa")]
        public void BothPowerCellsFitSupplyBay(string id)
        {
            var c=new RepairCircuit();
            Assert.That(c.Select(id),Is.True);Assert.That(c.Fit(true),Is.True);
            c.Rotate();c.Connect(true,true);c.Connect(false,true);c.ToggleSwitch();
            Assert.That(c.Fault(),Is.Null);
        }
        [Test] public void PolarizedLoadNeedsBothLeadsAndClosedSwitch()
        {
            var c=new RepairCircuit();
            c.Select("battery_aa"); Assert.That(c.Fault(),Is.Not.Null);
            Assert.That(c.Fit(false),Is.False);c.Fit(true);Assert.That(c.Fault(),Is.Not.Null);
            c.Rotate();c.Connect(true,true);Assert.That(c.Fault(),Is.Not.Null);
            c.Connect(false,true);Assert.That(c.Fault(),Is.Not.Null);
            c.ToggleSwitch();Assert.That(c.Fault(),Is.Null);
            Assert.That(c.Rotate(),Is.False);Assert.That(c.Connect(true,false),Is.False);
            c.ToggleSwitch();c.Rotate();c.ToggleSwitch();Assert.That(c.Fault(),Is.Not.Null);
        }
    }
}
