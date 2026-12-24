using System.Collections.Generic;
using System.Linq;
using BlockBreaker;
using Kit;
using NUnit.Framework;

public class SessionTests
{
    private const float Frame = 1f / 60f;
    private static readonly Controls Away = new Controls(target: 0f);

    /// <summary>One brick that closes the whole ring, so the first ball breaks it.</summary>
    private static readonly Level Easy = Rally.Of(new Ring(1, "1"));
    /// <summary>A shut ring, so the ball only comes back.</summary>
    private static readonly Level Shut = Rally.Of(new Ring(1, "x"), new Ring(0, "1"));

    private static Session Open(bool calm, params Level[] levels) => new Session(levels, Rally.Wide, seed: 1, best: 0, calm: calm);

    private static Session Start(params Level[] levels) => Start(false, levels);

    private static Session Start(bool calm, params Level[] levels)
    {
        var session = Open(calm, levels);
        session.Advance(Frame, default, press: true);
        return session;
    }

    private static List<Happening> Play(Session session, float seconds, Controls controls = default)
    {
        var log = new List<Happening>();
        for (var left = seconds; left > 0f; left -= Frame)
        {
            session.Advance(Frame, controls, press: false);
            log.AddRange(session.Happenings);
        }
        return log;
    }

    private static List<Happening> Clear(Session session)
    {
        session.Advance(Frame, default, press: true);
        return Play(session, 1f);
    }

    private static List<Happening> Lose(Session session)
    {
        var log = new List<Happening>();
        for (var i = 0; i < 60 * 60 && session.Flow.Step == FlowStep.Playing; i++)
        {
            session.Advance(Frame, Away, press: session.Round.Ball.Held);
            log.AddRange(session.Happenings);
        }
        return log;
    }

    [Test]
    public void ThePressThatStartsTheGameLeavesTheBallOnThePaddle()
    {
        var session = Open(false, Easy);
        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Title));

        session.Advance(Frame, default, press: true);

        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Playing));
        Assert.That(session.Happenings.Select(h => h.What), Does.Contain(What.LevelStarted));
        Assert.That(session.Round.Ball.Held, Is.True);
    }

    [Test]
    public void TheNextPressSendsItOff()
    {
        var session = Start(Easy);

        session.Advance(Frame, default, press: true);

        Assert.That(session.Round.Ball.Held, Is.False);
        Assert.That(session.Happenings.Select(h => h.What), Does.Contain(What.Launched));
    }

    [Test]
    public void APressCountsOnAScreenFasterThanTheRules()
    {
        // At 240 frames a second only every other frame moves the round.
        var session = Start(Easy);
        session.Advance(1f / 240f, default, press: true);
        session.Advance(1f / 240f, default, press: false);
        session.Advance(1f / 240f, default, press: false);

        Assert.That(session.Round.Ball.Held, Is.False);
    }

    [Test]
    public void BreakingABrickScoresAndClearingPaysForEachBallLeft()
    {
        var session = Start(Easy, Easy);

        var log = Clear(session);

        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Cleared));
        Assert.That(log.Count(h => h.What == What.LevelCleared), Is.EqualTo(1));
        // 50 for the brick, and 3 x 500 for three balls.
        Assert.That(session.Score.Now, Is.EqualTo(1550));
    }

    [Test]
    public void TheNextLevelStartsWithAllBallsAndTheScoreSoFar()
    {
        var session = Start(Easy, Shut);
        Clear(session);
        Play(session, LevelFlow.ClearedFor);

        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Playing));
        Assert.That(session.Flow.Level, Is.EqualTo(1));
        Assert.That(session.Round.BallsLeft, Is.EqualTo(Round.Balls));
        Assert.That(session.Round.Ball.Held, Is.True);
        Assert.That(session.Score.Now, Is.EqualTo(1550));
    }

    [Test]
    public void ThreeLostBallsLoseTheLevel()
    {
        var session = Start(Shut);

        var log = Lose(session);

        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Lost));
        Assert.That(log.Count(h => h.What == What.Launched), Is.EqualTo(3));
        Assert.That(log.Count(h => h.What == What.LevelLost), Is.EqualTo(1));
    }

    [Test]
    public void PlayingALostLevelAgainGoesBackToTheScoreItStartedWith()
    {
        // The upper half can break, and the last brick is out of reach behind a shut ring.
        var tough = Rally.Of(new Ring(2, "3x"), new Ring(1, "x"), new Ring(0, "1"));
        var session = Start(Easy, tough);
        Clear(session);
        Play(session, LevelFlow.ClearedFor);
        session.Round.Ball.Send(500f, 100f, 0f, 1f);
        Play(session, 0.2f);
        Assert.That(session.Score.Now, Is.GreaterThan(1550));
        Lose(session);
        Play(session, 1f);

        session.Advance(Frame, default, press: true);

        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Playing));
        Assert.That(session.Flow.Level, Is.EqualTo(1));
        Assert.That(session.Score.Now, Is.EqualTo(1550));
        Assert.That(session.Round.Down, Is.EqualTo(0));
    }

    [Test]
    public void ANewGameAfterAWinStartsFromZero()
    {
        var session = Start(Easy);
        Clear(session);
        Play(session, 1f);
        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Won));

        session.Advance(Frame, default, press: true);
        session.Advance(Frame, default, press: true);

        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Playing));
        Assert.That(session.Score.Now, Is.EqualTo(0));
        Assert.That(session.Score.Best, Is.EqualTo(1550));
    }

    [TestCase(false, 0.08f)]
    [TestCase(true, 0f)]
    public void ABrokenBrickHoldsTheWorldStillUnlessThePlayerWantsLessMotion(bool calm, float held)
    {
        var session = Start(calm, Easy);

        Clear(session);

        Assert.That(session.Time - session.Round.Time, Is.EqualTo(held).Within(0.01f));
    }

    [Test]
    public void ALongFrameDoesNotSkipTheRound()
    {
        var session = Start(Shut);
        session.Advance(Frame, default, press: true);

        session.Advance(30f, Away, press: false);

        Assert.That(session.Round.Time, Is.LessThan(0.2f));
        Assert.That(session.Round.BallsLeft, Is.EqualTo(Round.Balls));
    }

    [Test]
    public void TurningTheScreenDuringALevelHoldsTheRound()
    {
        var session = Start(Shut);
        session.Advance(Frame, default, press: true);
        var (time, y) = (session.Round.Time, session.Round.Ball.Y);

        session.Resize(Rally.Tall);
        Play(session, 1f);

        Assert.That(session.Pause.Step, Is.EqualTo(PauseStep.Turned));
        Assert.That((session.Round.Time, session.Round.Ball.Y), Is.EqualTo((time, y)));
        Assert.That(session.Round.Field, Is.SameAs(Rally.Wide));
    }

    [Test]
    public void TurningItBackLetsThePlayerGoOnWithTheSameRound()
    {
        var session = Start(Shut);
        session.Advance(Frame, default, press: true);
        var round = session.Round;
        session.Resize(Rally.Tall);

        session.Resize(Rally.Wide);
        Assert.That(session.Pause.Step, Is.EqualTo(PauseStep.Menu));
        session.Advance(Frame, default, press: false, PauseChoice.GoOn);
        var time = round.Time;
        Play(session, 0.5f);

        Assert.That(session.Round, Is.SameAs(round));
        Assert.That(round.Time, Is.GreaterThan(time + 0.4f));
    }

    [Test]
    public void ATurnedScreenCanStartTheLevelAgainInItsNewShape()
    {
        var session = Start(Easy, Shut);
        Clear(session);
        Play(session, LevelFlow.ClearedFor);
        session.Resize(Rally.Tall);

        session.Advance(Frame, default, press: false, PauseChoice.StartAgain);

        Assert.That(session.Pause.IsOn, Is.False);
        Assert.That(session.Round.Field, Is.SameAs(Rally.Tall));
        Assert.That((session.Flow.Step, session.Flow.Level, session.Score.Now), Is.EqualTo((FlowStep.Playing, 1, 1550)));
        Assert.That(session.Round.Ball.Held, Is.True);
    }

    [Test]
    public void ABrowserBarThatComesOrGoesDoesNotStopTheLevel()
    {
        var session = new Session(new[] { Shut }, Rally.Tall, seed: 1, best: 0, calm: false);
        session.Advance(Frame, default, press: true);

        session.Resize(Rally.Short);

        Assert.That(session.Pause.IsOn, Is.False);
        Assert.That(session.Round.Field, Is.SameAs(Rally.Tall));
    }

    [Test]
    public void APhoneHeldSidewaysHoldsTheLevelUntilItIsUprightAgain()
    {
        var session = new Session(new[] { Shut }, Rally.Tall, seed: 1, best: 0, calm: false);
        session.Advance(Frame, default, press: true);
        session.Advance(Frame, default, press: true);
        var (round, time) = (session.Round, session.Round.Time);

        session.Resize(Rally.Wide, needsUpright: true);
        var log = Play(session, 2f);
        session.Halt();

        Assert.That(session.Pause.Step, Is.EqualTo(PauseStep.Upright));
        Assert.That((round.Time, log.Count), Is.EqualTo((time, 0)));

        session.Resize(Rally.Tall);
        Assert.That(session.Pause.Step, Is.EqualTo(PauseStep.Menu));
        session.Advance(Frame, default, press: false, PauseChoice.GoOn);
        Assert.That(session.Round, Is.SameAs(round));
        Assert.That(round.Time, Is.GreaterThan(time));
    }

    [Test]
    public void ATitleSeenSidewaysStartsAsSoonAsThePhoneIsUpright()
    {
        var session = new Session(new[] { Easy }, Rally.Wide, seed: 1, best: 0, calm: false);

        session.Resize(Rally.Wide, needsUpright: true);
        session.Advance(Frame, default, press: true);
        Assert.That((session.Flow.Step, session.Pause.Step), Is.EqualTo((FlowStep.Title, PauseStep.Upright)));

        session.Resize(Rally.Tall);
        Assert.That(session.Pause.IsOn, Is.False);
        Assert.That(session.Round.Field, Is.SameAs(Rally.Tall));
        session.Advance(Frame, default, press: true);
        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Playing));
    }

    [Test]
    public void ALostGameSeenSidewaysIsStillThereWhenThePhoneIsUpright()
    {
        var session = new Session(new[] { Shut }, Rally.Tall, seed: 1, best: 0, calm: false);
        session.Advance(Frame, default, press: true);
        Lose(session);

        session.Resize(Rally.Wide, needsUpright: true);
        Play(session, 1f);
        session.Resize(Rally.Short);

        Assert.That((session.Flow.Step, session.Pause.IsOn), Is.EqualTo((FlowStep.Lost, false)));
        Assert.That(session.Round.Field, Is.SameAs(Rally.Short));
    }

    [Test]
    public void AnEndScreenFillsATurnedScreenAndKeepsWhatIsLeft()
    {
        // The upper half can break, and the last brick is out of reach behind a shut ring.
        var session = Start(Rally.Of(new Ring(2, "1x"), new Ring(1, "x"), new Ring(0, "1")));
        session.Round.Ball.Send(500f, 70f, 0f, 1f);
        Lose(session);
        var (down, score, bricks) = (session.Round.Down, session.Score.Now, session.Round.Bricks.Count(b => b.Alive));
        Assert.That((session.Flow.Step, down), Is.EqualTo((FlowStep.Lost, 1)));

        session.Resize(Rally.Tall);

        var round = session.Round;
        Assert.That(round.Field, Is.SameAs(Rally.Tall));
        Assert.That((session.Flow.Step, round.Outcome, round.BallsLeft, round.Down, session.Score.Now, round.Bricks.Count(b => b.Alive)),
            Is.EqualTo((FlowStep.Lost, Outcome.Lost, 0, down, score, bricks)));
        Assert.That(round.Bricks.Select(b => b.X), Is.All.InRange(0f, Rally.Tall.Width));
        Assert.That(round.Paddle.X, Is.InRange(round.Paddle.Half, Rally.Tall.Width - round.Paddle.Half));
        Assert.That(session.Pause.IsOn, Is.False);
    }

    [Test]
    public void AScreenTurnedAfterALevelGetsTheNextOneInItsNewShape()
    {
        var session = Start(Easy, Easy);
        Clear(session);

        session.Resize(Rally.Tall);
        Assert.That((session.Flow.Step, session.Pause.IsOn, session.Round.Outcome), Is.EqualTo((FlowStep.Cleared, false, Outcome.Cleared)));
        Assert.That(session.Round.Field, Is.SameAs(Rally.Tall));
        Play(session, LevelFlow.ClearedFor);

        Assert.That((session.Flow.Step, session.Flow.Level, session.Score.Now), Is.EqualTo((FlowStep.Playing, 1, 1550)));
        Assert.That(session.Round.Field, Is.SameAs(Rally.Tall));
    }

    [Test]
    public void APauseHoldsEverythingUntilThePlayerGoesOn()
    {
        var session = Start(Shut);
        session.Advance(Frame, default, press: true);
        var (time, age, x) = (session.Round.Time, session.Flow.Age, session.Round.Paddle.X);

        session.Halt();
        var log = Play(session, 5f, Away);

        Assert.That((session.Round.Time, session.Flow.Age, session.Round.Paddle.X), Is.EqualTo((time, age, x)));
        // Sounds answer what happened, so a pause has to be silent.
        Assert.That(log, Is.Empty);

        session.Advance(Frame, default, press: false, PauseChoice.GoOn);
        Assert.That(session.Round.Time, Is.GreaterThan(time));
    }

    [Test]
    public void APressDoesNotReachThePausedGame()
    {
        var session = Start(Shut);
        session.Halt();

        session.Advance(Frame, default, press: true);

        Assert.That((session.Pause.Step, session.Round.Ball.Held), Is.EqualTo((PauseStep.Menu, true)));
    }

    [Test]
    public void StartingAgainGoesBackToTheStartOfTheSameLevel()
    {
        var session = Start(Easy, Shut);
        Clear(session);
        Play(session, LevelFlow.ClearedFor);
        session.Advance(Frame, default, press: true);
        Play(session, 0.5f);
        var round = session.Round;

        session.Halt();
        session.Advance(Frame, default, press: false, PauseChoice.StartAgain);

        Assert.That(session.Round, Is.Not.SameAs(round));
        Assert.That((session.Flow.Step, session.Flow.Level, session.Score.Now), Is.EqualTo((FlowStep.Playing, 1, 1550)));
        Assert.That(session.Round.Ball.Held, Is.True);
        Assert.That(session.Happenings.Select(h => h.What), Does.Contain(What.LevelStarted));
    }

    [Test]
    public void ALevelStartedAgainAfterItWasClearedPaysOnlyOnce()
    {
        var session = Start(Easy, Easy);
        Clear(session);
        Assert.That(session.Score.Now, Is.EqualTo(1550));

        session.Halt();
        session.Advance(Frame, default, press: false, PauseChoice.StartAgain);

        Assert.That((session.Flow.Step, session.Flow.Level, session.Score.Now), Is.EqualTo((FlowStep.Playing, 0, 0)));
    }

    [Test]
    public void ThePauseScreenLeadsBackToTheTitle()
    {
        var session = Start(Shut);
        session.Halt();

        session.Advance(Frame, default, press: false, PauseChoice.Title);

        Assert.That((session.Flow.Step, session.Pause.IsOn), Is.EqualTo((FlowStep.Title, false)));
        session.Advance(Frame, default, press: true);
        Assert.That((session.Flow.Step, session.Score.Now), Is.EqualTo((FlowStep.Playing, 0)));
    }

    [Test]
    public void ThereIsNothingToPauseOnTheTitleAndTheEndScreens()
    {
        var title = Open(false, Easy);
        title.Halt();
        Assert.That((title.CanPause, title.Pause.IsOn), Is.EqualTo((false, false)));

        var lost = Start(Shut);
        Assert.That(lost.CanPause, Is.True);
        Lose(lost);
        lost.Halt();
        Assert.That((lost.CanPause, lost.Pause.IsOn), Is.EqualTo((false, false)));
    }

    [Test]
    public void TheTitleTakesANewFieldAtOnce()
    {
        var session = Open(false, Easy);

        session.Resize(Rally.Tall);

        Assert.That(session.Round.Field, Is.SameAs(Rally.Tall));
    }

    [Test]
    public void BehindTheTitleTheGamePlaysItselfAndScoresNothing()
    {
        var session = Open(false, Easy);

        var log = Play(session, 180f);

        Assert.That(log.Count(h => h.What == What.BrickDown), Is.GreaterThan(30));
        Assert.That(log.Count(h => h.What == What.BallLost), Is.EqualTo(0));
        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Title));
        Assert.That(session.Score.Now, Is.EqualTo(0));
        Assert.That(session.Score.Best, Is.EqualTo(0));
    }

    [Test]
    public void BehindTheTitleABrokenDialIsBuiltAgain()
    {
        var session = Open(false, Easy);
        var rounds = new HashSet<Round>();

        for (var i = 0; i < 60 * 600 && rounds.Count < 2; i++)
        {
            session.Advance(Frame, default, press: false);
            rounds.Add(session.Round);
        }

        Assert.That(rounds.Count, Is.EqualTo(2));
    }
}
