using System;
using System.Collections.Generic;

namespace RollerDerby.League
{
    /// <summary>Small SplitMix64 generator. Unlike System.Random, its sequence is the same on every runtime.</summary>
    public sealed class LeagueRandom
    {
        private ulong state;

        public LeagueRandom(int seed, int stream = 0)
        {
            state = ((ulong)(uint)seed << 32) | (uint)stream;
        }

        public double NextDouble() { return (NextULong() >> 11) * (1.0 / (1UL << 53)); }

        public int Next(int maxExclusive) { return (int)(NextDouble() * maxExclusive); }

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Next(i + 1);
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }

        /// <summary>Poisson sample (Knuth), suitable for the small averages used by match scores.</summary>
        public int NextPoisson(double mean)
        {
            double limit = Math.Exp(-mean);
            double product = NextDouble();
            int count = 0;
            while (product > limit)
            {
                count++;
                product *= NextDouble();
            }
            return count;
        }

        private ulong NextULong()
        {
            unchecked
            {
                state += 0x9E3779B97F4A7C15UL;
                ulong z = state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }
    }
}
