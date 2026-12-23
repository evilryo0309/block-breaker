using System;

namespace BlockBreaker
{
    /// <summary>One circle of bricks around the dial.</summary>
    public sealed class Ring
    {
        /// <summary>How many rings fit around the dial while the ball still gets past them.</summary>
        public const int Orbits = 3;
        /// <summary>Further out than any ring. Only a short brick fits here, below the dial.</summary>
        public const int PendulumOrbit = 4;
        public const float Thickness = 18f;
        public const char Empty = '.';
        /// <summary>Seconds a pendulum takes to swing to both sides and back.</summary>
        public const float SwingFor = 5f;

        private const float Innermost = 88f, Pitch = 24f;

        public readonly int Orbit;
        /// <summary>
        /// One letter for each place, clockwise from 12 o'clock: the hits its brick takes, x for a brick that cannot
        /// break, or a dot for no brick.
        /// </summary>
        public readonly string Places;

        private readonly float spin, swing;

        /// <param name="spin">How fast it turns, in radians a second. Clockwise is positive.</param>
        /// <param name="swing">How far it swings to each side like a pendulum, in radians.</param>
        public Ring(int orbit, string places, float spin = 0f, float swing = 0f)
        {
            Orbit = orbit;
            Places = places;
            this.spin = spin;
            this.swing = swing;
        }

        /// <summary>How far it has turned.</summary>
        internal float TurnAt(float time) => spin * time + swing * (float)Math.Sin(time * Arc.Turn / SwingFor);

        /// <summary>How fast it turns, in radians a second.</summary>
        internal float SpinAt(float time) => spin + swing * Arc.Turn / SwingFor * (float)Math.Cos(time * Arc.Turn / SwingFor);

        public static float InnerOf(int orbit) => Innermost + orbit * Pitch;
        public static float OuterOf(int orbit) => InnerOf(orbit) + Thickness;
    }
}
