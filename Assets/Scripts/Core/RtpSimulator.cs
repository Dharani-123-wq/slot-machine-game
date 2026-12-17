using System;

namespace SlotGame.Core
{
    /// <summary>Statistics produced by <see cref="RtpSimulator.Run"/>.</summary>
    public struct SimulationReport
    {
        public int Spins;
        public int Hits;
        public long TotalBet;
        public long TotalPayout;

        public double HitFrequency
        {
            get { return Spins == 0 ? 0 : (double)Hits / Spins; }
        }

        public double ReturnToPlayer
        {
            get { return TotalBet == 0 ? 0 : (double)TotalPayout / TotalBet; }
        }
    }

    /// <summary>
    /// Monte-Carlo helper used by the unit tests (and handy for designers): plays many spins at a fixed
    /// bet WITHOUT animation or a wallet, to verify that the observed RTP matches the maths.
    /// </summary>
    public static class RtpSimulator
    {
        public static SimulationReport Run(SlotRules rules, IRandomSource random, int spins, int bet)
        {
            var strips = new ReelStrip[SlotRules.ReelCount];
            for (int i = 0; i < strips.Length; i++) strips[i] = rules.BuildReelStrip();

            var machine = new SlotMachine(strips);
            var evaluator = new WinEvaluator(rules.PayTable);
            var report = new SimulationReport();

            for (int i = 0; i < spins; i++)
            {
                SpinResult result = evaluator.Evaluate(machine.Spin(random), bet);
                report.Spins++;
                report.TotalBet += bet;
                report.TotalPayout += result.Payout;
                if (result.IsWin) report.Hits++;
            }

            return report;
        }
    }
}
