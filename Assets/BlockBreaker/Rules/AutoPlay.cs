using System;

namespace BlockBreaker
{
    /// <summary>Holds the paddle under the ball, as the IsAutoPlay switch of the 2018 game did.</summary>
    public static class AutoPlay
    {
        public static Controls Steer(Round round)
        {
            // Off the middle, and never at the same place, or the ball would go straight up again.
            var place = 0.6f * (float)Math.Sin(round.Time * 1.3f);
            return new Controls(target: round.Ball.X - place * round.Paddle.Half);
        }
    }
}
