using NUnit.Framework;
using SFE.SimCore.Process;

namespace SFE.SimCore.Tests
{
    /// <summary>ZWILLIS Erkenntnis in MG3 (Spec 006 FB-10): Engpass und ruhigste Station aus der Auslastung.</summary>
    public class FactoryInsightTests
    {
        [Test]
        public void Insight_NamesTheBottleneckAndTheMostIdleStation()
        {
            var day = new DayResult { Utilization = new[] { 0.4, 0.95, 0.2, 0.6 }, Bottleneck = 1 };
            Assert.IsTrue(FactoryInsight.TryFrom(day, out var i));
            Assert.AreEqual(1, i.Busiest);
            Assert.AreEqual(0.95, i.BusyShare, 1e-12);
            Assert.AreEqual(2, i.Idlest);
            Assert.AreEqual(0.8, i.IdleShare, 1e-12);
        }

        [Test]
        public void Insight_NeverNamesTheSameStationTwice()
        {
            var day = new DayResult { Utilization = new[] { 0.1, 0.1 }, Bottleneck = 0 };
            Assert.IsTrue(FactoryInsight.TryFrom(day, out var i));
            Assert.AreNotEqual(i.Busiest, i.Idlest);
        }

        [Test]
        public void Insight_NeedsTwoStations()
        {
            Assert.IsFalse(FactoryInsight.TryFrom(new DayResult { Utilization = new[] { 0.5 }, Bottleneck = 0 }, out _));
        }
    }
}
