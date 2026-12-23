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
    public void ATurnedPhoneGetsItsNewFieldAtTheNextLevel()
    {
        var session = Start(Easy, Easy);
        session.Resize(Rally.Tall);
        Clear(session);
        Assert.That(session.Round.Field, Is.SameAs(Rally.Wide));

        Play(session, LevelFlow.ClearedFor);

        Assert.That(session.Round.Field, Is.SameAs(Rally.Tall));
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
