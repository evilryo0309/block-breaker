using System;

namespace BlockBreaker
{
    /// <summary>The way out for a ball that touches something: a direction of length one, and how far.</summary>
    public readonly struct Touch
    {
        public readonly float X, Y, Depth;
        /// <summary>How fast the touched thing moves along that direction itself.</summary>
        public readonly float Push;

        public Touch(float x, float y, float depth, float push = 0f)
        {
            X = x;
            Y = y;
            Depth = depth;
            Push = push;
        }
    }

    /// <summary>A piece of a ring around the center of the dial. Angles grow clockwise from straight right.</summary>
    public readonly struct Arc
    {
        public const float Turn = (float)Math.PI * 2f;

        public readonly float Inner, Outer, Middle, Half;

        /// <param name="half">Half of its width, as an angle.</param>
        public Arc(float inner, float outer, float middle, float half)
        {
            Inner = inner;
            Outer = outer;
            Middle = middle;
            Half = half;
        }

        /// <summary>Whether a ball touches it. The ball's place is counted from the center of the dial.</summary>
        public bool Touches(float x, float y, float radius, out Touch touch)
        {
            touch = default;
            var far = (float)Math.Sqrt(x * x + y * y);
            if (far <= Inner - radius || far >= Outer + radius) return false;
            var side = (float)Math.IEEERemainder(Math.Atan2(y, x) - Middle, Turn);
            if (Math.Abs(side) <= Half)
            {
                var outward = far > (Inner + Outer) / 2f;
                var depth = radius + (outward ? Outer - far : far - Inner);
                var sign = outward ? 1f : -1f;
                touch = new Touch(x / far * sign, y / far * sign, depth);
                return true;
            }
            var end = Middle + Math.Sign(side) * Half;
            float endX = (float)Math.Cos(end), endY = (float)Math.Sin(end);
            var along = Math.Clamp(x * endX + y * endY, Inner, Outer);
            float awayX = x - endX * along, awayY = y - endY * along;
            var gap = (float)Math.Sqrt(awayX * awayX + awayY * awayY);
            if (gap >= radius || gap == 0f) return false;
            touch = new Touch(awayX / gap, awayY / gap, radius - gap);
            return true;
        }
    }
}
