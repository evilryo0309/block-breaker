using System.Collections.Generic;

namespace BlockBreaker
{
    public static class Levels
    {
        public static readonly IReadOnlyList<Level> All = new[]
        {
            // The two rows of fourteen from the first level of 2018, closed to rings.
            new Level(470f, 600f,
                new Ring(2, "11111111111111"),
                new Ring(1, "22222222222222")),

            // The second level of 2018: behind the same two rows, six bricks that take three hits.
            new Level(490f, 640f,
                new Ring(2, "11111111111111", spin: 0.15f),
                new Ring(1, "22222222222222", spin: -0.1f),
                new Ring(0, "3.3.3.3.3.3.")),

            // The six and the seven unbreakable bricks of the third, and a new ring between them. The seven turn, so the ball
            // has to find a gap.
            new Level(500f, 660f,
                new Ring(2, "x.x.x.x.x.x.x.", spin: 0.25f),
                new Ring(1, "111111111111"),
                new Ring(0, "3.3.3.3.3.3.", spin: -0.2f)),

            new Level(520f, 680f,
                new Ring(Ring.PendulumOrbit, "........x.......", swing: 0.7f),
                new Ring(2, "111111111111", spin: 0.3f),
                new Ring(1, "222222222222", spin: -0.3f),
                new Ring(0, "2.2.2.2.2.2.", spin: 0.3f)),
        };

        /// <summary>The bricks behind the title, where the game plays itself.</summary>
        public static readonly Level Demo = new Level(420f, 420f,
            new Ring(2, "111111111111", spin: 0.15f),
            new Ring(1, "111111111111", spin: -0.15f),
            new Ring(0, "1.1.1.1.1.1.", spin: 0.15f));
    }
}
