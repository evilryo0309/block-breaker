using System;

namespace BlockBreaker
{
    public sealed class Brick
    {
        private const char Unbreakable = 'x';
        /// <summary>Room between two bricks side by side, in units.</summary>
        private const float Gap = 5f;

        private readonly Field field;
        private readonly float home, half;

        public readonly Ring Ring;
        /// <summary>Its place on the ring, counted clockwise from 12 o'clock.</summary>
        public readonly int Place;
        /// <summary>Hits it takes to break. 0 when it cannot break.</summary>
        public readonly int Hits;

        public int HitsLeft { get; private set; }
        public bool Breakable => Hits > 0;
        public bool Alive => !Breakable || HitsLeft > 0;

        /// <summary>Seconds since the ball last hit it.</summary>
        public float SinceHit { get; internal set; } = 99f;

        /// <summary>Where it is now, counted from the center of the dial.</summary>
        public Arc Arc { get; private set; }
        public float X => field.DialX + (float)Math.Cos(Arc.Middle) * (Arc.Inner + Arc.Outer) / 2f;
        public float Y => field.DialY + (float)Math.Sin(Arc.Middle) * (Arc.Inner + Arc.Outer) / 2f;

        internal Brick(Field field, Ring ring, int place)
        {
            this.field = field;
            Ring = ring;
            Place = place;
            var letter = ring.Places[place];
            Hits = HitsLeft = letter == Unbreakable ? 0 : letter - '0';

            float inner = Ring.InnerOf(ring.Orbit), outer = Ring.OuterOf(ring.Orbit), step = Arc.Turn / ring.Places.Length;
            home = place * step - Arc.Turn / 4f;
            half = step / 2f - Gap / (inner + outer);
            Settle(0f);
        }

        internal Brick(Field field, Brick old, float time) : this(field, old.Ring, old.Place)
        {
            HitsLeft = old.HitsLeft;
            Settle(time);
        }

        internal void Settle(float time) =>
            Arc = new Arc(Ring.InnerOf(Ring.Orbit), Ring.OuterOf(Ring.Orbit), home + Ring.TurnAt(time), half);

        internal void TakeHit()
        {
            SinceHit = 0f;
            if (Breakable) HitsLeft--;
        }
    }
}
