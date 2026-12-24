using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kit;

namespace BlockBreaker
{
    /// <summary>Writes the game as JSON, so tools/play.mjs can play it in a real browser.</summary>
    public static class Probe
    {
        public static string Describe(Stage stage, in View view)
        {
            var session = stage.Session;
            var round = session.Round;
            var ball = round.Ball;
            var paddle = round.Paddle;
            var bricks = round.Bricks.Where(b => b.Alive && b.Breakable).Select(b => List(b.X, b.Y));
            return FormattableString.Invariant($"{{\"step\":\"{session.Flow.Step}\",\"howTo\":\"{stage.HowTo}\",\"level\":{session.Flow.Level},\"score\":{session.Score.Now},") +
                   $"\"balls\":{round.BallsLeft},\"down\":{round.Down},\"total\":{round.Total}," +
                   $"{PauseProbe.Describe(session.Pause, stage.Words.Pause, view, session.CanPause)}," +
                   FormattableString.Invariant($"\"width\":{round.Field.Width:0.0},\"height\":{round.Field.Height:0.0},\"left\":{round.Field.Left:0.0},\"right\":{round.Field.Right:0.0},") +
                   $"\"paddle\":{List(paddle.X, paddle.TopAt(paddle.X), paddle.Half)},\"held\":{(ball.Held ? "true" : "false")}," +
                   FormattableString.Invariant($"\"ball\":[{ball.X:0.0},{ball.Y:0.0},{ball.DirectionX:0.00},{ball.DirectionY:0.00}],\"bricks\":[{string.Join(",", bricks)}]}}");
        }

        private static string List(params float[] values) =>
            "[" + string.Join(",", values.Select(v => v.ToString("0.0", CultureInfo.InvariantCulture))) + "]";
    }
}
