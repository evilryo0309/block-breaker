using System;

namespace BlockBreaker
{
    public sealed class Paddle
    {
        public const float Speed = 700f;
        /// <summary>How much lower the ends are than the middle.</summary>
        public const float Drop = 6f;
        public const float Thickness = 14f;

        private const float FollowSpeed = 3000f;
        private const float Reach = Ball.Radius * 0.7f;
        // A ball at the very end of the paddle leaves this far from straight up.
        private const float Widest = (float)Math.PI / 3f;

        private readonly Field field;

        public float X { get; private set; }
        /// <summary>Half of its width.</summary>
        public float Half { get; }

        public Paddle(Field field)
        {
            this.field = field;
            X = field.DialX;
            Half = field.Tall ? 46f : 56f;
        }

        internal Paddle(Field field, Paddle old) : this(field)
        {
            float room = old.field.Right - old.field.Left, share = (old.X - old.field.Left) / room;
            X = Math.Clamp(field.Left + share * (field.Right - field.Left), field.Left + Half, field.Right - Half);
        }

        public void Move(float dt, in Controls controls)
        {
            var to = X + controls.Steer * Speed * dt;
            if (controls.Target is { } target) to = X + Math.Clamp(target - X, -FollowSpeed * dt, FollowSpeed * dt);
            X = Math.Clamp(to, field.Left + Half, field.Right - Half);
        }

        /// <summary>Height of its upper side. It is curved like the dial.</summary>
        public float TopAt(float x)
        {
            var place = PlaceOf(x);
            return field.PaddleLine + Drop * place * place;
        }

        internal bool Touches(Ball ball)
        {
            if (ball.DirectionY <= 0f || Math.Abs(ball.X - X) > Half + Reach) return false;
            var under = ball.Y + Ball.Radius - TopAt(ball.X);
            return under >= 0f && under <= Thickness + Ball.Radius;
        }

        /// <summary>Sends the ball up. The player aims with the place where the ball lands.</summary>
        internal void Return(Ball ball)
        {
            var lean = PlaceOf(ball.X) * Widest;
            ball.Send(ball.X, TopAt(ball.X) - Ball.Radius, (float)Math.Sin(lean), -(float)Math.Cos(lean));
        }

        // -1 at the left end, 1 at the right end.
        private float PlaceOf(float x) => Math.Clamp((x - X) / Half, -1f, 1f);
    }
}
