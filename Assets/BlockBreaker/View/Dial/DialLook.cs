using Kit;
using UnityEngine;

namespace BlockBreaker
{
    /// <summary>
    /// Look 1, the dial: the round date dial of the portfolio site hangs in the middle, and the bricks are rings around
    /// it. Amber is the player and what the player did. Bright purple is what has to break.
    /// </summary>
    [CreateAssetMenu(menuName = "Looks/Dial")]
    public sealed class DialLook : Look
    {
        private const float StripGap = 2.5f;
        private const float BuildFor = 0.45f, BuildSpread = 0.4f;
        private const float BreakScale = 0.62f;

        [Tooltip("Anybody, 118% wide: the score and English titles.")]
        [SerializeField] private Font wide;
        [Tooltip("Anybody, 100% wide: the points at a hit.")]
        [SerializeField] private Font narrow;
        [SerializeField] private Font serif;
        [SerializeField] private Font sans;

        public override void Draw(Painter painter, Stage stage)
        {
            var frame = new DialFrame(painter, stage);
            painter.Shapes.Push(frame.ShakeX, frame.ShakeY);
            DrawRoom(frame);
            foreach (var effect in stage.Effects) DrawBehind(frame, effect);
            DrawDial(frame);
            foreach (var brick in frame.Round.Bricks) DrawBrick(frame, brick);
            DrawPaddle(frame);
            DrawBall(frame);
            foreach (var effect in stage.Effects) DrawInFront(frame, effect);
            painter.Shapes.Pop();

            DrawStatus(frame);
            DrawWords(frame);
            DrawIris(frame);
            DrawButtons(frame);
        }

        /// <summary>What every part of one frame needs.</summary>
        private readonly struct DialFrame
        {
            public readonly Painter Painter;
            public readonly Stage Stage;
            public readonly float ShakeX, ShakeY;

            public DialFrame(Painter painter, Stage stage)
            {
                Painter = painter;
                Stage = stage;
                ShakeX = Mathf.Sin(stage.Clock * 95f) * 8f * stage.Shake;
                ShakeY = Mathf.Cos(stage.Clock * 71f) * 8f * stage.Shake;
            }

            public Shapes Shapes => Painter.Shapes;
            public View View => Painter.View;
            public LevelFlow Flow => Stage.Session.Flow;
            public Round Round => Stage.Session.Round;
            public Field Field => Round.Field;
            public Words Words => Stage.Words;

            public float Middle => Field.DialX;

            /// <summary>What the words are laid out in, so they are never too small to read.</summary>
            public float Unit => View.Unit;

            /// <summary>Where the words go: between the rings and the paddle.</summary>
            public float WordsY => (Field.DialY + Ring.OuterOf(Ring.PendulumOrbit) + Field.PaddleLine) / 2f;
        }

        private static void DrawRoom(in DialFrame frame)
        {
            var (shapes, view, field) = (frame.Shapes, frame.View, frame.Field);
            shapes.Poly(DialInk.Night, view.Left - 9f, view.Top - 9f, view.Right + 9f, view.Top - 9f, view.Right + 9f, view.Bottom + 9f, view.Left - 9f, view.Bottom + 9f);
            for (var radius = 230f; radius < 900f; radius += 95f) shapes.Ring(field.DialX, field.DialY, radius, 1f, DialInk.Orbit.Fade(0.8f));
            DrawDust(frame);

            foreach (var wall in new[] { field.Left, field.Right }) shapes.Line(wall, field.Top, wall, view.Bottom + 9f, 2f, DialInk.Tick);
            shapes.Line(field.Left - 1f, field.Top, field.Right + 1f, field.Top, 2f, DialInk.Tick);
            DrawRuler(frame);
        }

        // The specks go round the dial, near ones faster than far ones.
        private static void DrawDust(in DialFrame frame)
        {
            var time = frame.Stage.Calm ? 0f : frame.Stage.Clock;
            for (var i = 0; i < 40; i++)
            {
                var far = 190f + Curve.Scatter(i) * 560f;
                var angle = Curve.Scatter(i, 2) * Dial.Turn + time * 9f / far;
                frame.Shapes.Disc(frame.Field.DialX + Mathf.Cos(angle) * far, frame.Field.DialY + Mathf.Sin(angle) * far, i % 3 == 0 ? 1.4f : 1.1f, i % 3 == 0 ? DialInk.Tick : DialInk.Orbit);
            }
        }

        private static void DrawRuler(in DialFrame frame)
        {
            var (shapes, field) = (frame.Shapes, frame.Field);
            // On the smallest phones the buttons and the name of the level need its place.
            if (field.Tall && frame.Unit > 1.1f) return;
            const float apart = 18f;
            var count = Mathf.FloorToInt((field.Right - field.Left) / 2f / apart);
            for (var i = -count; i <= count; i++)
                shapes.Line(field.DialX + i * apart, field.Top - 5f, field.DialX + i * apart, field.Top - (i % 5 == 0 ? 15f : 10f), 1.5f, DialInk.Tick);
        }

        // Amber goes round the dial as the bricks fall, and the digits turn dark where it has passed.
        private void DrawDial(in DialFrame frame)
        {
            var (shapes, field) = (frame.Shapes, frame.Field);
            float x = field.DialX, y = field.DialY, radius = Field.DialRadius, hand = Dial.Up + Dial.Turn * frame.Stage.Progress;
            shapes.Disc(x, y, radius, DialInk.Disc);
            shapes.Pie(x, y, radius, Dial.Up, hand, DialInk.Now);
            foreach (var half in new[] { 0, 1 }) DrawScoreHalf(frame, half, Mathf.Clamp(frame.Stage.Progress * 2f - half, 0f, 1f));

            shapes.Ring(x, y, radius - 0.75f, 1.5f, DialInk.Tick);
            for (var i = 0; i < 60; i++)
            {
                var angle = Dial.Up + i / 60f * Dial.Turn;
                Dial.TickMark(shapes, x, y, angle, radius - (i % 5 == 0 ? 11f : 7f), radius - 3f, 1.5f, angle < hand ? DialInk.OnNow : DialInk.Tick);
            }
            Dial.TickMark(shapes, x, y, hand, radius - 16f, radius + 5f, 3f, DialInk.Light);
        }

        /// <param name="half">0 for the right half of the dial, 1 for the left.</param>
        /// <param name="passed">Share of this half the hand has passed.</param>
        private void DrawScoreHalf(in DialFrame frame, int half, float passed)
        {
            var (shapes, x, y) = (frame.Shapes, frame.Field.DialX, frame.Field.DialY);
            var side = half == 0 ? 1f : -1f;
            // Clip keeps one side of a line. This one runs along the hand, and its near side is what the hand has passed.
            float angle = Mathf.PI * passed, nearX = -Mathf.Cos(angle) * side, nearY = -Mathf.Sin(angle) * side;
            shapes.Clip(side, 0f, -side * x);
            shapes.Clip(nearX, nearY, -(nearX * x + nearY * y));
            if (passed > 0f) DrawScore(frame, DialInk.OnNow);
            shapes.Unclip();
            shapes.Clip(-nearX, -nearY, nearX * x + nearY * y);
            if (passed < 1f) DrawScore(frame, DialInk.Light);
            shapes.Unclip();
            shapes.Unclip();
        }

        private void DrawScore(in DialFrame frame, Ink ink) =>
            Dial.Digits(frame.Painter, wide, frame.Stage.Digits, frame.Field.DialX, frame.Field.DialY, 34f, 102f, ink);

        // One strip for each hit a brick takes. A hit puts the outer one out.
        private static void DrawBrick(in DialFrame frame, Brick brick)
        {
            if (!brick.Alive) return;
            var (shapes, field, arc) = (frame.Shapes, frame.Field, brick.Arc);
            var calm = frame.Stage.Calm;
            var start = BuildSpread * brick.Place / brick.Ring.Places.Length;
            var built = calm ? 1f : Curve.Out((frame.Stage.Session.Time - start) / BuildFor);
            var jolt = calm ? 0f : -5f * (1f - Curve.Out(brick.SinceHit / 0.25f));
            var flash = brick.SinceHit < 0.07f;
            float from = arc.Middle - arc.Half * built, to = arc.Middle + arc.Half * built;
            if (!brick.Breakable)
            {
                DrawWall(frame, brick, from, to, jolt, flash);
                return;
            }
            var strip = (arc.Outer - arc.Inner - StripGap * (brick.Hits - 1)) / brick.Hits;
            for (var i = 0; i < brick.Hits; i++)
            {
                var ink = i >= brick.HitsLeft ? DialInk.ThenDark : flash ? DialInk.Light : DialInk.Then;
                shapes.Arc(field.DialX, field.DialY, arc.Inner + jolt + strip / 2f + i * (strip + StripGap), from, to, strip, ink);
            }
        }

        // A brick that cannot break is a piece of the clock: a dull arc with ticks.
        private static void DrawWall(in DialFrame frame, Brick brick, float from, float to, float jolt, bool flash)
        {
            var (shapes, field, arc) = (frame.Shapes, frame.Field, brick.Arc);
            float middle = (arc.Inner + arc.Outer) / 2f + jolt, thick = arc.Outer - arc.Inner;
            shapes.Arc(field.DialX, field.DialY, middle, from, to, thick, flash ? DialInk.Light : DialInk.Tick);
            shapes.Arc(field.DialX, field.DialY, middle, from + 2.5f / middle, to - 2.5f / middle, thick - 5f, DialInk.Disc);
            var count = Mathf.Max(2, Mathf.RoundToInt((to - from) * middle / 9f));
            for (var i = 1; i < count; i++)
                Dial.TickMark(shapes, field.DialX, field.DialY, Mathf.Lerp(from, to, i / (float)count), middle - 3.5f, middle + 3.5f, 1.5f, DialInk.Tick);
        }

        private static void DrawPaddle(in DialFrame frame)
        {
            var (shapes, paddle) = (frame.Shapes, frame.Round.Paddle);
            var since = 1f;
            foreach (var effect in frame.Stage.Effects)
                if (effect.What.What == What.PaddleHit) since = Mathf.Min(since, effect.Age);
            var kick = 1f - Curve.Out(since / 0.25f);

            // The circle whose top meets the rules' curve at the middle and at both ends.
            var radius = (paddle.Half * paddle.Half + Paddle.Drop * Paddle.Drop) / (2f * Paddle.Drop);
            var half = Mathf.Asin((paddle.Half - Paddle.Thickness / 2f) / radius);
            var line = radius - Paddle.Thickness / 2f;
            float x = paddle.X, y = paddle.TopAt(paddle.X) + radius + (frame.Stage.Calm ? 0f : kick * 6f);
            shapes.Arc(x, y, line, Dial.Up - half, Dial.Up + half, Paddle.Thickness, DialInk.Now);
            foreach (var end in new[] { -half, half })
                shapes.Disc(x + Mathf.Sin(end) * line, y - Mathf.Cos(end) * line, Paddle.Thickness / 2f, DialInk.Now);
            if (kick > 0f) shapes.Arc(x, y, line, Dial.Up - half, Dial.Up + half, 5f * kick, DialInk.Light);
        }

        private static void DrawBall(in DialFrame frame)
        {
            var (shapes, ball) = (frame.Shapes, frame.Round.Ball);
            if (frame.Round.Outcome == Outcome.Lost) return;
            foreach (var place in frame.Stage.Trail)
            {
                var left = 1f - Curve.Clamp01(place.Age / Stage.KeepTrail);
                shapes.Disc(place.What.X, place.What.Y, Ball.Radius * (0.35f + 0.55f * left), DialInk.Now.Fade(0.6f * left));
            }
            if (ball.Held && frame.Flow.Step == FlowStep.Playing)
            {
                var step = frame.Stage.Calm ? 0f : Mathf.Repeat(frame.Stage.Clock * 1.6f, 1f);
                for (var i = 0; i < 4; i++)
                {
                    var far = (i + step) * 13f + 16f;
                    shapes.Disc(ball.X + far * 0.196f, ball.Y - far * 0.981f, 2.2f, DialInk.Light.Fade(0.8f - far / 90f));
                }
            }
            shapes.Disc(ball.X, ball.Y, Ball.Radius, DialInk.Light);
        }

        private static void DrawBehind(in DialFrame frame, in Moment<Happening> effect)
        {
            var (shapes, at, age) = (frame.Shapes, effect.What, effect.Age);
            switch (at.What)
            {
                case What.BrickDown:
                    Dial.Burst(shapes, at.X, at.Y, age, BreakScale, DialInk.Now);
                    break;
                case What.BallLost:
                    Dial.Burst(shapes, at.X, at.Y, age, 1.2f, DialInk.Then);
                    break;
                case What.LastBallLost:
                    Dial.Burst(shapes, at.X, at.Y, age, 2.2f, DialInk.Then);
                    break;
                case What.DialHit:
                    Ripple(shapes, frame.Field.DialX, frame.Field.DialY, age, Field.DialRadius, 20f, DialInk.Tick);
                    break;
            }
        }

        private void DrawInFront(in DialFrame frame, in Moment<Happening> effect)
        {
            var (shapes, at, age) = (frame.Shapes, effect.What, effect.Age);
            switch (at.What)
            {
                case What.WallHit:
                case What.DialHit:
                case What.Blocked:
                    Ripple(shapes, at.X, at.Y, age, 5f, 16f, DialInk.Light);
                    break;
                case What.PaddleHit:
                    Ripple(shapes, at.X, at.Y, age, 8f, 26f, DialInk.Now);
                    break;
                case What.BrickHit:
                    Ripple(shapes, at.X, at.Y, age, 10f, 28f, DialInk.Light);
                    break;
                case What.LastBallLost:
                    if (!frame.Stage.Calm) Dial.Shards(shapes, at.X, at.Y - 20f, age, effect.Number, 30f, 1.4f, DialInk.Now);
                    break;
                case What.BrickDown:
                    if (!frame.Stage.Calm) Dial.Shards(shapes, at.X, at.Y, age, effect.Number, 24f, BreakScale, DialInk.Then);
                    if (frame.Flow.Step != FlowStep.Title) DrawPoints(frame, at, age);
                    break;
            }
        }

        // The points grow with the chain, up to twice the size.
        private void DrawPoints(in DialFrame frame, in Happening down, float age)
        {
            if (age < 0.09f || age > 0.85f) return;
            var chain = Curve.Clamp01(down.Points / (float)(Round.BrickPoints * Round.LongestChain));
            var ink = DialInk.Light.Fade(1f - Curve.Seg(age, 0.65f, 0.85f));
            frame.Painter.Text(narrow, "+" + down.Points, down.X, down.Y + 7f - 16f * Curve.Out(Curve.Seg(age, 0.09f, 0.85f)), Mathf.Lerp(18f, 38f, chain), ink);
        }

        /// <summary>One ring that opens and gets thinner.</summary>
        private static void Ripple(Shapes shapes, float x, float y, float age, float from, float by, Ink ink)
        {
            var share = age / 0.35f;
            if (share < 1f) shapes.Ring(x, y, from + by * Curve.Out(share), 4f * (1f - share), ink);
        }

        private void DrawStatus(in DialFrame frame)
        {
            if (frame.Flow.Step == FlowStep.Title) return;
            var (view, unit) = (frame.View, frame.Unit);
            for (var i = 0; i < Round.Balls; i++)
                frame.Shapes.Disc(view.Left + (26f + i * 20f) * unit, view.Top + 27f * unit, Ball.Radius * unit, i < frame.Round.BallsLeft ? DialInk.Light : DialInk.ThenDark);
            var level = frame.Flow.Level;
            // A phone has no room to spare, so there it stands in the middle between the balls and the pause button.
            var x = frame.Field.Tall ? frame.Middle - 13f * unit : frame.Middle;
            Body(frame, string.Format(frame.Words.Level, level + 1) + "  " + frame.Words.LevelNames[level], x, view.Top + 31f * unit, 15f * unit, DialInk.Light.Fade(0.75f));
        }

        private void DrawWords(in DialFrame frame)
        {
            var (words, age, y) = (frame.Words, frame.Flow.Age, frame.WordsY);
            switch (frame.Flow.Step)
            {
                case FlowStep.Title:
                    DrawTitle(frame);
                    return;
                case FlowStep.Playing:
                    if (age < 1.9f) Title(frame, words.LevelNames[frame.Flow.Level], y, 46f, age - 0.25f, DialInk.Light.Fade(1f - Curve.Seg(age, 1.5f, 1.9f)));
                    else if (frame.Round.Ball.Held) Body(frame, frame.Stage.HowToLaunch, frame.Middle, y, frame.View.AtLeast(17f, 16f), DialInk.Now);
                    return;
                case FlowStep.Cleared:
                    Title(frame, words.Cleared, y, 54f, age - 0.5f, DialInk.Light);
                    if (age > 0.8f) frame.Painter.Text(narrow, "+" + frame.Round.BallsLeft * Session.PointsPerBallLeft, frame.Middle, y + 40f, 26f, DialInk.Now);
                    return;
                case FlowStep.Lost:
                    DrawEnd(frame, words.Lost, words.TryAgain);
                    return;
                case FlowStep.Won:
                    DrawEnd(frame, words.Won, words.PlayAgain);
                    return;
            }
        }

        private void DrawTitle(in DialFrame frame)
        {
            var (words, field, x) = (frame.Words, frame.Field, frame.Middle);
            var small = frame.View.AtLeast(15f, 16f);
            var start = field.PaddleLine - 52f;
            if (field.Tall)
            {
                for (var i = 0; i < Words.NameLines.Count; i++) frame.Painter.Text(wide, Words.NameLines[i], x, start - 71f - 10f * (frame.Unit - 1f) + (i - 1) * 45f, 50f, DialInk.Light);
                Body(frame, words.Subtitle, x, start - 44f, small, DialInk.Then);
            }
            else
            {
                frame.Painter.Text(wide, Words.Name, x, start - 78f, 50f, DialInk.Light);
                Body(frame, words.Subtitle, x, start - 48f, 16f * frame.Unit, DialInk.Then);
            }
            Headline(frame, words.Start, x, start, 28f, DialInk.Now);
            Body(frame, frame.Stage.HowTo, x, start + 27f, small, DialInk.Light.Fade(0.8f));
        }

        private void DrawEnd(in DialFrame frame, string title, string again)
        {
            var (words, age, y, x) = (frame.Words, frame.Flow.Age, frame.WordsY, frame.Middle);
            var score = frame.Stage.Session.Score;
            Title(frame, title, y - 22f, 54f, age - 0.5f, DialInk.Light);
            if (age < LevelFlow.EndRest) return;
            Body(frame, score.IsRecord ? words.Record : words.Best + "  " + score.Best, x, y + 8f, 16f * frame.Unit, score.IsRecord ? DialInk.Now : DialInk.Light.Fade(0.8f));
            Headline(frame, again, x, y + 48f, 26f, DialInk.Now);
        }

        /// <summary>A headline that rises into place.</summary>
        private void Title(in DialFrame frame, string text, float baseline, float size, float age, Ink ink)
        {
            if (age <= 0f) return;
            var share = frame.Stage.Calm ? 1f : Curve.Out(age / 0.6f);
            Headline(frame, text, frame.Middle, baseline + (1f - share) * 26f, size, ink.Fade(share * ink.A / 255f));
        }

        private void Headline(in DialFrame frame, string text, float x, float baseline, float size, Ink ink) =>
            frame.Painter.Text(frame.Words.Chinese ? serif : wide, text, x, baseline, frame.Words.Chinese ? size : size * 0.8f, ink);

        private void Body(in DialFrame frame, string text, float x, float baseline, float size, Ink ink) =>
            frame.Painter.Text(sans, text, x, baseline, size, ink);

        private static void DrawIris(in DialFrame frame)
        {
            var flow = frame.Flow;
            if (frame.Stage.Calm || flow.Step != FlowStep.Title && flow.Step != FlowStep.Playing) return;
            Dial.Iris(frame.Painter, frame.Field.DialX, frame.Field.DialY, flow.Age / Dial.IrisFor);
        }

        private void DrawButtons(in DialFrame frame)
        {
            var (session, words, stage) = (frame.Stage.Session, frame.Words, frame.Stage);
            var panel = new PausePanel(frame.Painter, words.Chinese ? serif : wide, sans, words.Chinese);
            if (session.Pause.IsOn) panel.Screen(PauseScreen.Lay(session.Pause, words.Pause, frame.View), stage.PauseDown);
            else if (session.CanPause) panel.PauseButton();
            panel.SoundButton(stage.Muted);
        }
    }
}
