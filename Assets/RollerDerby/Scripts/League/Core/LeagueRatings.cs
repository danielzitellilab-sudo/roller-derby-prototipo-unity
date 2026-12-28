using System;
using System.Collections.Generic;

namespace RollerDerby.League
{
    /// <summary>
    /// Turns raw team averages into ratings with mean 0 and deviation 1 against a reference group.
    /// Catalog averages are very close to each other, so the raw values would not produce favourites.
    /// </summary>
    public static class LeagueRatings
    {
        private const double MaxRating = 2.5;

        /// <param name="reference">Stat vectors of the comparison group.</param>
        /// <param name="target">Stat vector to rate, in the same stat order.</param>
        public static float Rate(IList<float[]> reference, float[] target)
        {
            double[] referenceScores = new double[reference.Count];
            double targetScore = 0;
            for (int stat = 0; stat < target.Length; stat++)
            {
                double[] values = new double[reference.Count];
                for (int i = 0; i < values.Length; i++) values[i] = reference[i][stat];
                GetDistribution(values, out double mean, out double deviation);
                if (deviation < 1e-6) continue;
                for (int i = 0; i < values.Length; i++) referenceScores[i] += (values[i] - mean) / deviation;
                targetScore += (target[stat] - mean) / deviation;
            }

            GetDistribution(referenceScores, out double scoreMean, out double scoreDeviation);
            if (scoreDeviation < 1e-6) return 0f;
            double rating = (targetScore - scoreMean) / scoreDeviation;
            return (float)Math.Max(-MaxRating, Math.Min(MaxRating, rating));
        }

        private static void GetDistribution(double[] values, out double mean, out double deviation)
        {
            mean = 0;
            deviation = 0;
            if (values.Length == 0) return;
            foreach (double value in values) mean += value;
            mean /= values.Length;
            foreach (double value in values) deviation += (value - mean) * (value - mean);
            deviation = Math.Sqrt(deviation / values.Length);
        }
    }
}
