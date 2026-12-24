using System;

namespace BlockBreaker
{
    /// <summary>The room the ball flies in, and the view around it: 1209 x 680 on a desktop, 390 x 844 on a phone. Y points down.</summary>
    public sealed class Field
    {
        private const float WideHeight = 680f, NarrowestWide = 760f, WidestWide = 1280f;
        private const float TallWidth = 390f, ShortestTall = 760f, TallestTall = 844f;
        private const float WidestRoom = 540f;
        private const float LowestWide = 480f;

        public const float DialRadius = 66f;

        public readonly bool Tall;
        public readonly float Width, Height;

        /// <summary>The two walls and the ceiling. There is no floor.</summary>
        public readonly float Left, Right, Top;
        public readonly float PaddleLine;
        /// <summary>The center of the dial, which the bricks circle.</summary>
        public readonly float DialX, DialY;

        private Field(bool tall, float width, float height)
        {
            Tall = tall;
            Width = width;
            Height = height;
            var room = Math.Min(width, WidestRoom);
            Left = (width - room) / 2f;
            Right = Left + room;
            Top = 56f;
            PaddleLine = height - (tall ? 150f : 50f);
            DialX = width / 2f;
            DialY = Top + 190f;
        }

        /// <summary>True for a phone held sideways, in pixels of the page. The rings alone are higher than its screen.</summary>
        public static bool TooLow(float pixelWidth, float pixelHeight) => pixelWidth > pixelHeight && pixelHeight < LowestWide;

        /// <summary>The field that fills a window of this shape, or comes closest to it.</summary>
        public static Field Fit(float pixelWidth, float pixelHeight)
        {
            var shape = pixelWidth / pixelHeight;
            if (shape >= 1f) return new Field(false, Math.Clamp(WideHeight * shape, NarrowestWide, WidestWide), WideHeight);
            var height = Math.Clamp(TallWidth / shape, ShortestTall, TallestTall);
            return new Field(true, Math.Max(TallWidth, height * shape), height);
        }
    }
}
