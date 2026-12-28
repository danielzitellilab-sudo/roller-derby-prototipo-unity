namespace RollerDerby.League
{
    /// <summary>Tunable league values. Changing them only affects matches and seasons not yet played.</summary>
    public static class LeagueRules
    {
        public const int TeamCount = 8;

        public const int PointsPerWin = 3;
        public const int PointsPerDraw = 1;
        public const int PointsPerLoss = 0;

        public const int ForfeitPassesAgainst = 3;

        // Season prizes in wheels. They are added to the regular per-victory reward.
        public const int FirstPlacePrize = 600;
        public const int SecondPlacePrize = 300;
        public const int ThirdPlacePrize = 150;

        // Simulation: average passes per team between equal teams, and how much a rating gap tilts them.
        public const double SimulatedBasePasses = 3.0;
        public const double SimulatedRatingWeight = 0.18;
        public const int SimulatedMaxPasses = 12;

        public static int GetPrize(int position)
        {
            switch (position)
            {
                case 1: return FirstPlacePrize;
                case 2: return SecondPlacePrize;
                case 3: return ThirdPlacePrize;
                default: return 0;
            }
        }
    }
}
