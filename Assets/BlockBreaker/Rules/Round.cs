using System;
using System.Collections.Generic;
using System.Linq;
using Kit;

namespace BlockBreaker
{
    public enum Outcome { Playing, Cleared, Lost }

    /// <summary>One level from its first ball to its end. It knows nothing about Unity, the screen or the clock on the wall.</summary>
    public sealed class Round
    {
        public const int Balls = 3;
        public const int HitPoints = 10, BrickPoints = 50;
        /// <summary>From this brick of a chain on, each one is worth the same.</summary>
        public const int LongestChain = 10;

        // As in the 2018 game: 2 to the right for every 10 up.
        private const float LaunchX = 2f, LaunchY = -10f;

        // Three rules keep the ball out of endless loops. Each bounce turns it a little at random, as in the 2018 game.
        // No bounce leaves it flatter than Flattest. And after Patience seconds in which it met neither the paddle nor a
        // brick that can break, it bends down to the player, more with each second.
        private const float RandomTurn = 0.04f, Flattest = 0.26f, Patience = 4f, Bend = 2f;

        private readonly Level level;
        private readonly Dice dice;
        private readonly List<Brick> bricks = new List<Brick>();

        private float idle;

        public readonly Field Field;
        public readonly Paddle Paddle;
        public readonly Ball Ball;

        public Outcome Outcome { get; private set; }
        public float Time { get; private set; }
        public int BallsLeft { get; private set; } = Balls;
        public IReadOnlyList<Brick> Bricks => bricks;
        public int Down { get; private set; }
        /// <summary>How many bricks have to fall.</summary>
        public int Total { get; }
        /// <summary>Bricks broken since the ball last left the paddle.</summary>
        public int Chain { get; private set; }
        public float Speed => Curve.Mix(level.Speed, level.TopSpeed, Down / (float)Total);

        public Round(Level level, Field field, Dice dice)
        {
            this.level = level;
            this.dice = dice;
            Field = field;
            Paddle = new Paddle(field);
            Ball = new Ball();
            foreach (var ring in level.Rings)
                for (var place = 0; place < ring.Places.Length; place++)
                    if (ring.Places[place] != Ring.Empty) bricks.Add(new Brick(field, ring, place));
            Total = bricks.Count(brick => brick.Breakable);
            HoldBall();
        }

        private Round(Round ended, Field field)
        {
            level = ended.level;
            dice = ended.dice;
            Field = field;
            Paddle = new Paddle(field, ended.Paddle);
            Ball = ended.Ball;
            (Outcome, Time, BallsLeft, Down, Total, Chain) = (ended.Outcome, ended.Time, ended.BallsLeft, ended.Down, ended.Total, ended.Chain);
            foreach (var brick in ended.bricks) bricks.Add(new Brick(field, brick, Time));
            // The same place at the dial, or still under the edge when it was lost there.
            var x = Math.Clamp(Ball.X - ended.Field.DialX + field.DialX, field.Left + Ball.Radius, field.Right - Ball.Radius);
            var y = Outcome == Outcome.Lost ? field.Height + Ball.Radius * 2f : Ball.Y;
            Ball.Send(x, y, Ball.DirectionX, Ball.DirectionY);
        }

        /// <summary>A round that has ended, drawn on another field, with the bricks that are left.</summary>
        public Round MovedTo(Field field) => new Round(this, field);

        public void Launch(List<Happening> log)
        {
            if (!Ball.Held || Outcome != Outcome.Playing) return;
            Ball.Send(Ball.X, Ball.Y, LaunchX, LaunchY);
            log.Add(new Happening(What.Launched, Ball.X, Ball.Y));
        }

        public void Step(float dt, in Controls controls, List<Happening> log)
        {
            Time += dt;
            Paddle.Move(dt, controls);
            foreach (var brick in bricks)
            {
                brick.SinceHit += dt;
                brick.Settle(Time);
            }
            if (Ball.Held) HoldBall();
            else FlyBall(dt, log);
        }

        private void HoldBall()
        {
            idle = 0f;
            Ball.Hold(Paddle.X, Paddle.TopAt(Paddle.X) - Ball.Radius);
        }

        private void FlyBall(float dt, List<Happening> log)
        {
            idle += dt;
            if (idle > Patience) Ball.TurnDown(Bend * (idle - Patience) * dt);
            Ball.Fly(Speed * dt);
            HitWalls(log);
            HitDial(log);
            HitBricks(log);
            HitPaddle(log);
            if (Outcome == Outcome.Playing && Ball.Y > Field.Height + Ball.Radius) LoseBall(log);
        }

        private void HitWalls(List<Happening> log)
        {
            HitWall(new Touch(1f, 0f, Field.Left + Ball.Radius - Ball.X), log);
            HitWall(new Touch(-1f, 0f, Ball.X - Field.Right + Ball.Radius), log);
            HitWall(new Touch(0f, 1f, Field.Top + Ball.Radius - Ball.Y), log);
        }

        private void HitWall(in Touch touch, List<Happening> log)
        {
            if (touch.Depth > 0f) Bounce(touch, What.WallHit, log);
        }

        private void HitDial(List<Happening> log)
        {
            float x = Ball.X - Field.DialX, y = Ball.Y - Field.DialY;
            var far = (float)Math.Sqrt(x * x + y * y);
            var depth = Field.DialRadius + Ball.Radius - far;
            if (depth > 0f && far > 0f) Bounce(new Touch(x / far, y / far, depth), What.DialHit, log);
        }

        // One brick at a time: the one the ball is deepest in.
        private void HitBricks(List<Happening> log)
        {
            Brick hit = null;
            Touch way = default;
            foreach (var brick in bricks)
            {
                float x = Ball.X - Field.DialX, y = Ball.Y - Field.DialY;
                if (!brick.Alive || !brick.Arc.Touches(x, y, Ball.Radius, out var touch)) continue;
                if (hit != null && touch.Depth <= way.Depth) continue;
                hit = brick;
                // A turning ring moves at a right angle to the line from the dial.
                way = new Touch(touch.X, touch.Y, touch.Depth, brick.Ring.SpinAt(Time) * (touch.Y * x - touch.X * y));
            }
            if (hit != null && TurnAround(way)) Strike(hit, log);
        }

        private void Strike(Brick brick, List<Happening> log)
        {
            brick.TakeHit();
            if (!brick.Breakable)
            {
                log.Add(new Happening(What.Blocked, Ball.X, Ball.Y));
                return;
            }
            idle = 0f;
            if (brick.Alive)
            {
                log.Add(new Happening(What.BrickHit, Ball.X, Ball.Y, HitPoints));
                return;
            }
            Down++;
            Chain++;
            log.Add(new Happening(What.BrickDown, brick.X, brick.Y, BrickPoints * Math.Min(Chain, LongestChain)));
            if (Down == Total) Outcome = Outcome.Cleared;
        }

        private void HitPaddle(List<Happening> log)
        {
            if (!Paddle.Touches(Ball)) return;
            Paddle.Return(Ball);
            idle = 0f;
            Chain = 0;
            log.Add(new Happening(What.PaddleHit, Ball.X, Ball.Y + Ball.Radius));
        }

        private void Bounce(in Touch touch, What what, List<Happening> log)
        {
            if (TurnAround(touch)) log.Add(new Happening(what, Ball.X - touch.X * Ball.Radius, Ball.Y - touch.Y * Ball.Radius));
        }

        private bool TurnAround(in Touch touch)
        {
            if (!Ball.Bounce(touch, Speed)) return false;
            Ball.Turn((dice.Next() * 2f - 1f) * RandomTurn);
            Ball.KeepSteep(Flattest);
            return true;
        }

        private void LoseBall(List<Happening> log)
        {
            BallsLeft--;
            Chain = 0;
            log.Add(new Happening(BallsLeft == 0 ? What.LastBallLost : What.BallLost, Ball.X, Field.Height));
            if (BallsLeft == 0) Outcome = Outcome.Lost;
            else HoldBall();
        }
    }
}
