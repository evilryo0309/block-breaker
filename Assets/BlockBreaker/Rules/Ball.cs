using System;

namespace BlockBreaker
{
    public sealed class Ball
    {
        public const float Radius = 7f;

        public float X { get; private set; }
        public float Y { get; private set; }

        /// <summary>Where it is going, as a direction of length one.</summary>
        public float DirectionX { get; private set; }
        public float DirectionY { get; private set; }

        /// <summary>True while it rides the paddle.</summary>
        public bool Held { get; private set; } = true;

        internal void Hold(float x, float y)
        {
            Held = true;
            X = x;
            Y = y;
        }

        /// <summary>Puts it in flight from this place in this direction.</summary>
        public void Send(float x, float y, float directionX, float directionY)
        {
            Held = false;
            X = x;
            Y = y;
            Head(directionX, directionY);
        }

        internal void Fly(float distance)
        {
            X += DirectionX * distance;
            Y += DirectionY * distance;
        }

        /// <summary>Pushes it out of what it touches and turns it around. False when it was already on its way out.</summary>
        internal bool Bounce(in Touch touch, float speed)
        {
            X += touch.X * touch.Depth;
            Y += touch.Y * touch.Depth;
            var into = DirectionX * touch.X + DirectionY * touch.Y - touch.Push / speed;
            if (into >= 0f) return false;
            Head(DirectionX - 2f * into * touch.X, DirectionY - 2f * into * touch.Y);
            return true;
        }

        internal void Turn(float angle)
        {
            float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
            Head(DirectionX * cos - DirectionY * sin, DirectionX * sin + DirectionY * cos);
        }

        /// <summary>Turns it towards straight down, by this angle at most.</summary>
        internal void TurnDown(float angle)
        {
            var left = (float)Math.Atan2(DirectionX, DirectionY);
            Turn(Math.Clamp(left, -angle, angle));
        }

        /// <summary>Makes it go up or down at least this share of its way.</summary>
        internal void KeepSteep(float share)
        {
            if (Math.Abs(DirectionY) >= share) return;
            var side = (float)Math.Sqrt(1f - share * share);
            Head(DirectionX < 0f ? -side : side, DirectionY < 0f ? -share : share);
        }

        private void Head(float directionX, float directionY)
        {
            var length = (float)Math.Sqrt(directionX * directionX + directionY * directionY);
            DirectionX = directionX / length;
            DirectionY = directionY / length;
        }
    }
}
