using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    /// <summary>Guards the game's maths: the tuning must stay fair and the simulation must agree with it.</summary>
    public class RtpTests
    {
        [Test]
        public void TheoreticalRtp_IsBelowOneButCloseToIt()
        {
            double rtp = SlotRules.CreateDefault().TheoreticalReturnToPlayer();

            // A casino-style slot returns slightly less than 100 %. (Exact value: 97.9 %.)
            Assert.That(rtp, Is.InRange(0.95, 1.0));
        }

        [Test]
        public void TheoreticalHitFrequency_MatchesHandCalculation()
        {
            // 0.35^3 + 0.30^3 + 0.20^3 + 0.15^3 = 0.042875 + 0.027 + 0.008 + 0.003375
            Assert.AreEqual(0.08125, SlotRules.CreateDefault().TheoreticalHitFrequency(), 1e-9);
        }

        [Test]
        public void SimulatedRtp_MatchesTheory()
        {
            SlotRules rules = SlotRules.CreateDefault();

            SimulationReport report = RtpSimulator.Run(rules, new SystemRandomSource(2024), 1000000, 10);

            Assert.AreEqual(rules.TheoreticalReturnToPlayer(), report.ReturnToPlayer, 0.03);
            Assert.AreEqual(rules.TheoreticalHitFrequency(), report.HitFrequency, 0.002);
        }
    }
}
