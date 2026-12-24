using System;
using System.Collections.Generic;
using Kit;

namespace BlockBreaker
{
    /// <summary>A whole visit: the title, the levels in order, the score, and the pause after each hit.</summary>
    public sealed class Session
    {
        public const int PointsPerBallLeft = 500;

        private const float Step = 1f / 120f;
        private const float LongestFrame = 0.1f;
        private const float HoldOnHit = 0.03f, HoldOnBreak = 0.08f;

        private readonly IReadOnlyList<Level> levels;
        private readonly Dice dice;
        private readonly bool calm;
        private readonly HitStop hitStop = new HitStop();
        private readonly List<Happening> happenings = new List<Happening>();

        private Field field;
        private float owed;
        private int scoreAtStart;

        public LevelFlow Flow { get; }
        public ScoreBoard Score { get; }
        public Round Round { get; private set; }
        public Pause Pause { get; } = new Pause();

        /// <summary>True on the screens where there is a level to pause.</summary>
        public bool CanPause => Flow.Step == FlowStep.Playing || Flow.Step == FlowStep.Cleared;

        /// <summary>Seconds of real time since the round began. The round's own clock falls behind it at each hit.</summary>
        public float Time { get; private set; }

        /// <summary>What happened during the last <see cref="Advance"/>.</summary>
        public IReadOnlyList<Happening> Happenings => happenings;

        /// <param name="calm">True when the player asked the system for reduced motion.</param>
        public Session(IReadOnlyList<Level> levels, Field field, uint seed, int best, bool calm)
        {
            this.levels = levels;
            this.field = field;
            this.calm = calm;
            dice = new Dice(seed);
            Flow = new LevelFlow(levels.Count);
            Score = new ScoreBoard(best);
            Open(Levels.Demo);
        }

        /// <summary>
        /// A round in play keeps its field, so a turned phone cannot move the walls around the ball. The level waits until
        /// the player turns it back or starts again. The other screens take the new field at once.
        /// </summary>
        /// <param name="needsUpright">True when the screen is too low for the game.</param>
        public void Resize(Field next, bool needsUpright = false)
        {
            field = next;
            if (Flow.Step == FlowStep.Title) Open(Levels.Demo);
            else if (Flow.Step != FlowStep.Playing) Round = Round.MovedTo(next);
            Pause.KeepUpright(needsUpright, CanPause);
            if (!needsUpright) Pause.Turn(Flow.Step == FlowStep.Playing && Round.Field.Tall != next.Tall);
        }

        /// <summary>Opens the pause screen. It stays closed where there is nothing to pause.</summary>
        public void Halt()
        {
            if (CanPause) Pause.Open();
        }

        /// <param name="choice">What the player chose on the pause screen in this frame.</param>
        public void Advance(float dt, in Controls controls, bool press, PauseChoice? choice = null)
        {
            dt = Math.Min(dt, LongestFrame);
            happenings.Clear();
            if (Pause.IsOn && !Resume(choice)) return;
            var before = Flow.Step;
            Flow.Tick(dt);
            if (press) Flow.Press();
            if (Flow.Step != before) Enter();
            else if (press && Flow.Step == FlowStep.Playing) Round.Launch(happenings);
            Time += dt;
            Play(dt, controls);
        }

        /// <returns>True when the game runs again.</returns>
        private bool Resume(PauseChoice? choice)
        {
            if (!(choice is PauseChoice chosen) || !Pause.Take(chosen)) return false;
            if (chosen == PauseChoice.GoOn) return true;
            Score.ReturnTo(scoreAtStart);
            if (chosen == PauseChoice.StartAgain) Flow.Restart();
            else Flow.Leave();
            Enter();
            return true;
        }

        private void Enter()
        {
            if (Flow.Step == FlowStep.Title)
            {
                Open(Levels.Demo);
                return;
            }
            if (Flow.Step != FlowStep.Playing) return;
            if (Flow.Level == 0) Score.ReturnTo(0);
            else if (Round.Outcome == Outcome.Lost) Score.ReturnTo(scoreAtStart);
            scoreAtStart = Score.Now;
            Open(levels[Flow.Level]);
            happenings.Add(new Happening(What.LevelStarted));
        }

        private void Open(Level level)
        {
            Round = new Round(level, field, dice);
            Time = 0f;
            owed = 0f;
        }

        private void Play(float dt, in Controls controls)
        {
            var demo = Flow.Step == FlowStep.Title;
            if (demo && Round.Outcome != Outcome.Playing) Open(Levels.Demo);
            if (demo) Round.Launch(happenings);
            owed += hitStop.Pass(dt);
            while (owed >= Step)
            {
                owed -= Step;
                var from = happenings.Count;
                Round.Step(Step, demo ? AutoPlay.Steer(Round) : controls, happenings);
                for (var i = from; i < happenings.Count; i++) Answer(happenings[i], demo);
                if (Flow.Step == FlowStep.Playing) Judge();
            }
        }

        private void Answer(in Happening happening, bool demo)
        {
            if (!demo) Score.Add(happening.Points);
            if (calm) return;
            if (happening.What == What.BrickHit) hitStop.Hold(HoldOnHit);
            if (happening.What == What.BrickDown || happening.What == What.LastBallLost) hitStop.Hold(HoldOnBreak);
        }

        private void Judge()
        {
            if (Round.Outcome == Outcome.Lost)
            {
                Flow.Lose();
                happenings.Add(new Happening(What.LevelLost));
            }
            else if (Round.Outcome == Outcome.Cleared)
            {
                Flow.Clear();
                var bonus = Round.BallsLeft * PointsPerBallLeft;
                Score.Add(bonus);
                happenings.Add(new Happening(What.LevelCleared, points: bonus));
            }
        }
    }
}
