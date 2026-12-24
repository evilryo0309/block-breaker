using System.Linq;
using BlockBreaker;
using Kit;
using NUnit.Framework;

public class StageTests
{
    private const float Frame = 1f / 60f;

    private static readonly Level Easy = Rally.Of(new Ring(1, "1"));
    private static readonly Level Shut = Rally.Of(new Ring(1, "x"), new Ring(0, "1"));

    private static Stage Open(Level level, bool calm = false) =>
        new Stage(new Session(new[] { level, level }, Rally.Wide, seed: 1, best: 0, calm: calm), Words.En, calm);

    private static Stage Launch(Level level, bool calm = false)
    {
        var stage = Open(level, calm);
        stage.Advance(Frame, default, press: true);
        stage.Advance(Frame, default, press: true);
        return stage;
    }

    private static void Play(Stage stage, float seconds, Controls controls = default)
    {
        for (var left = seconds; left > 0f; left -= Frame) stage.Advance(Frame, controls, press: false);
    }

    private static void Until(Stage stage, What what)
    {
        for (var i = 0; i < 60 * 60 && stage.Session.Happenings.All(h => h.What != what); i++) stage.Advance(Frame, new Controls(target: 0f), press: false);
    }

    [Test]
    public void TheDialShowsTheYearOnTheTitleAndRollsToTheScore()
    {
        var stage = Open(Easy);
        Assert.That(stage.Digits.Now, Is.EqualTo(2018));

        stage.Advance(Frame, default, press: true);

        Assert.That((stage.Digits.Before, stage.Digits.Now), Is.EqualTo((2018, 0)));
        Assert.That(stage.Digits.Share, Is.LessThan(1f));
    }

    [TestCase(true, "Drag to move, tap to launch", "Tap to launch")]
    [TestCase(false, "Mouse or ← → to move, click or space to launch", "Click or press space")]
    public void ThePlayerReadsHowToPlayWithWhatIsAtHand(bool touch, string howTo, string launch)
    {
        var stage = Open(Easy);
        stage.Touch = touch;

        Assert.That(stage.HowTo, Is.EqualTo(howTo));
        Assert.That(stage.HowToLaunch, Is.EqualTo(launch));
    }

    [Test]
    public void TheProgressClimbsAsTheBricksFall()
    {
        var stage = Open(Easy);
        stage.Advance(Frame, default, press: true);
        Play(stage, 1f);
        Assert.That(stage.Progress, Is.EqualTo(0f).Within(0.01f));

        stage.Advance(Frame, default, press: true);
        Play(stage, 2f);

        Assert.That(stage.Session.Flow.Step, Is.EqualTo(FlowStep.Cleared));
        Assert.That(stage.Progress, Is.EqualTo(1f).Within(0.01f));
    }

    [Test]
    public void ABrokenBrickIsKeptWhileItsEffectPlaysAndThenForgotten()
    {
        var stage = Launch(Easy);
        Until(stage, What.BrickDown);

        Assert.That(stage.Effects.Single(e => e.What.What == What.BrickDown).Age, Is.EqualTo(0f));

        Play(stage, 2f);
        Assert.That(stage.Effects.Any(e => e.What.What == What.BrickDown), Is.False);
    }

    [Test]
    public void ALostBallShakesTheScreenMoreThanABrick()
    {
        var brick = Launch(Easy);
        Until(brick, What.BrickDown);
        var ball = Launch(Shut);
        Until(ball, What.BallLost);

        Assert.That(brick.Shake, Is.InRange(0.2f, 0.6f));
        Assert.That(ball.Shake, Is.EqualTo(1f));

        Play(ball, 0.3f);
        Assert.That(ball.Shake, Is.EqualTo(0f));
    }

    [Test]
    public void ReducedMotionNeverShakes()
    {
        var stage = Launch(Shut, calm: true);
        Until(stage, What.BallLost);

        Assert.That(stage.Shake, Is.EqualTo(0f));
    }

    [Test]
    public void TheTitleHoldsStillWhileTheGameBehindItPlays()
    {
        var stage = Open(Easy);

        for (var i = 0; i < 60 * 60; i++)
        {
            stage.Advance(Frame, default, press: false);
            Assert.That(stage.Shake, Is.EqualTo(0f));
        }
        Assert.That(stage.Session.Round.Down, Is.GreaterThan(0));
    }

    [Test]
    public void ABallInFlightLeavesAShortTrail()
    {
        var stage = Open(Shut);
        stage.Advance(Frame, default, press: true);
        Play(stage, 1f);
        Assert.That(stage.Trail, Is.Empty);

        stage.Advance(Frame, default, press: true);
        Play(stage, 0.3f);

        var ball = stage.Session.Round.Ball;
        Assert.That(stage.Trail.Count, Is.InRange(5, 15));
        Assert.That(stage.Trail.Last().What, Is.EqualTo((ball.X, ball.Y)));
    }

    [Test]
    public void NothingMovesBehindThePauseScreen()
    {
        var stage = Launch(Shut);
        Until(stage, What.WallHit);
        var (clock, age, trail) = (stage.Clock, stage.Effects[0].Age, stage.Trail.Count);

        stage.Session.Halt();
        Play(stage, 1f);

        Assert.That((stage.Clock, stage.Effects[0].Age, stage.Trail.Count), Is.EqualTo((clock, age, trail)));
    }

    [Test]
    public void ALevelThatStartsAgainShowsNoOldHits()
    {
        var stage = Launch(Easy);
        Until(stage, What.LevelCleared);

        stage.Session.Halt();
        stage.Advance(Frame, default, press: false, PauseChoice.StartAgain);

        Assert.That(stage.Effects.Select(e => e.What.What), Is.EqualTo(new[] { What.LevelStarted }));
        Assert.That(stage.Trail, Is.Empty);
        Assert.That(stage.Shake, Is.EqualTo(0f));
    }

    [Test]
    public void AHitIsNotDrawnInTheOldPlaceAfterTheScreenIsTurned()
    {
        var stage = Launch(Easy);
        Until(stage, What.LevelCleared);

        stage.Session.Resize(Rally.Tall);
        stage.Advance(Frame, default, press: false);

        Assert.That(stage.Session.Flow.Step, Is.EqualTo(FlowStep.Cleared));
        Assert.That(stage.Effects, Is.Empty);
        Assert.That(stage.Trail.Count, Is.LessThanOrEqualTo(1));
        Assert.That(stage.Shake, Is.EqualTo(0f));
    }
}
