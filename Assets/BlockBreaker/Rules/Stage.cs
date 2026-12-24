using System.Collections.Generic;
using Kit;

namespace BlockBreaker
{
    /// <summary>All a look needs to draw one frame: the session, and what recent hits still show.</summary>
    public sealed class Stage
    {
        /// <summary>The year of the first version. The dial shows it on the title.</summary>
        public const int FirstYear = 2018;

        /// <summary>Seconds the trail of the ball stays.</summary>
        public const float KeepTrail = 0.16f;

        private const float KeepEffects = 1.7f, ProgressFor = 0.7f, ShakeFor = 0.28f;
        private const float BrickShock = 0.4f;

        private readonly Moments<Happening> effects = new Moments<Happening>(KeepEffects);
        private readonly Moments<(float X, float Y)> trail = new Moments<(float X, float Y)>(KeepTrail);
        private readonly Glide progress = new Glide(ProgressFor);
        private float sinceShock = ShakeFor, shock;
        private Field field;

        public readonly Session Session;
        public readonly Words Words;
        /// <summary>True when the player asked the system for reduced motion.</summary>
        public readonly bool Calm;

        public readonly Odometer Digits = new Odometer(FirstYear);

        /// <summary>Seconds since the page opened. It never stops for a hit.</summary>
        public float Clock { get; private set; }

        /// <summary>True for a player who uses a finger, false for one with keys or a mouse.</summary>
        public bool Touch { get; set; }
        /// <summary>The line that explains the controls this player has.</summary>
        public string HowTo => Touch ? Words.HowToTouch : Words.HowToKeys;
        public string HowToLaunch => Touch ? Words.LaunchTouch : Words.LaunchKeys;
        public bool Muted { get; set; }
        /// <summary>The button on the pause screen that a finger is on.</summary>
        public PauseChoice? PauseDown { get; set; }

        public IReadOnlyList<Moment<Happening>> Effects => effects.All;

        /// <summary>Where the ball was a moment ago, oldest first.</summary>
        public IReadOnlyList<Moment<(float X, float Y)>> Trail => trail.All;

        /// <summary>Share of the level's bricks that are down, from 0 to 1.</summary>
        public float Progress => progress.Now;

        /// <summary>How hard the screen shakes: 1 right after a lost ball, less after a brick, 0 once it is still again.</summary>
        public float Shake
        {
            get
            {
                var left = Calm ? 0f : 1f - Curve.Clamp01(sinceShock / ShakeFor);
                return shock * left * left;
            }
        }

        public Stage(Session session, Words words, bool calm)
        {
            Session = session;
            Words = words;
            Calm = calm;
            field = session.Round.Field;
        }

        public void Advance(float dt, in Controls controls, bool press, PauseChoice? choice = null)
        {
            Session.Advance(dt, controls, press, choice);
            // The places of the hits so far mean nothing on another field.
            if (Session.Round.Field != field) ForgetHits();
            field = Session.Round.Field;
            if (Session.Pause.IsOn) return;

            Clock += dt;
            sinceShock += dt;
            effects.Tick(dt);
            trail.Tick(dt);
            progress.Tick(dt);
            Digits.Tick(dt);
            if (choice == PauseChoice.StartAgain || choice == PauseChoice.Title) ForgetHits();

            foreach (var happening in Session.Happenings)
            {
                effects.Add(happening);
                if (Session.Flow.Step == FlowStep.Title) continue;
                if (happening.What == What.BrickDown) Shock(BrickShock);
                if (happening.What == What.BallLost || happening.What == What.LastBallLost) Shock(1f);
            }
            var ball = Session.Round.Ball;
            if (!ball.Held) trail.Add((ball.X, ball.Y));
            progress.To(Session.Round.Down / (float)Session.Round.Total);
            Digits.Show(Session.Flow.Step == FlowStep.Title ? FirstYear : Session.Score.Now);
        }

        private void ForgetHits()
        {
            effects.Clear();
            trail.Clear();
            sinceShock = ShakeFor;
        }

        private void Shock(float strength)
        {
            shock = strength;
            sinceShock = 0f;
        }
    }
}
