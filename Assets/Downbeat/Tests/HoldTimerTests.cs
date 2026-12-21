using NUnit.Framework;

namespace Downbeat.Tests
{
    public class HoldTimerTests
    {
        [Test]
        public void FiresOnceAfterTheHoldTime()
        {
            var hold = new HoldTimer(1.0);
            Assert.IsFalse(hold.Update(true, 10.0));
            Assert.IsFalse(hold.Update(true, 10.99));
            Assert.IsTrue(hold.Update(true, 11.0));
            Assert.IsFalse(hold.Update(true, 12.0));
        }

        [Test]
        public void ReleaseRestartsTheTimer()
        {
            var hold = new HoldTimer(1.0);
            hold.Update(true, 0.0);
            Assert.IsFalse(hold.Update(false, 0.9));
            Assert.IsFalse(hold.Update(true, 1.0));
            Assert.IsFalse(hold.Update(true, 1.9));
            Assert.IsTrue(hold.Update(true, 2.0));
            hold.Update(false, 2.1);
            hold.Update(true, 3.0);
            Assert.IsTrue(hold.Update(true, 4.0));
        }
    }
}
