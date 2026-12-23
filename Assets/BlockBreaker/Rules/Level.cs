using System.Collections.Generic;

namespace BlockBreaker
{
    public sealed class Level
    {
        /// <summary>Speed of the ball at the first brick and at the last, in units a second.</summary>
        public readonly float Speed, TopSpeed;
        public readonly IReadOnlyList<Ring> Rings;

        public Level(float speed, float topSpeed, params Ring[] rings)
        {
            Speed = speed;
            TopSpeed = topSpeed;
            Rings = rings;
        }
    }
}
