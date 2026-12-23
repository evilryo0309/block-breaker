using System.Linq;
using BlockBreaker;
using NUnit.Framework;

public class RoundTests
{
    [Test]
    public void TheBallRidesThePaddleUntilThePlayerSendsItOff()
    {
        var rally = new Rally(Rally.Quiet()).Run(1f, _ => new Controls(target: 700f));
        var ball = rally.Round.Ball;

        Assert.That(ball.Held, Is.True);
        Assert.That(ball.X, Is.EqualTo(700f).Within(0.01f));
        Assert.That(ball.Y, Is.EqualTo(630f - Ball.Radius).Within(0.01f));

        rally.Launch();

        Assert.That(ball.Held, Is.False);
        Assert.That(rally.Count(What.Launched), Is.EqualTo(1));
        // The 2018 game sent it off at 2 to the right for every 10 up.
        Assert.That(ball.DirectionX / -ball.DirectionY, Is.EqualTo(0.2f).Within(1e-4f));
    }

    [Test]
    public void ASecondLaunchDoesNothingToABallInFlight()
    {
        var rally = new Rally(Rally.Quiet()).Launch().Wait(0.2f);
        var before = rally.Round.Ball.Y;

        rally.Launch();

        Assert.That(rally.Round.Ball.Y, Is.EqualTo(before));
        Assert.That(rally.Count(What.Launched), Is.EqualTo(1));
    }

    [Test]
    public void TheBallFliesAtTheSpeedOfTheLevel()
    {
        var rally = new Rally(Rally.Quiet(speed: 480f)).Throw(300f, 600f, 300f, 400f).Wait(0.25f);

        // A quarter of a second at 480 a second.
        Assert.That(600f - rally.Round.Ball.Y, Is.EqualTo(120f).Within(0.5f));
    }

    [TestCase(270f, 500f, 230f, 460f, 1, -1, TestName = "the left wall")]
    [TestCase(730f, 500f, 770f, 460f, -1, -1, TestName = "the right wall")]
    [TestCase(270f, 120f, 300f, 56f, 1, 1, TestName = "the ceiling")]
    public void TheBallComesBackFrom(float x, float y, float toX, float toY, int wayX, int wayY)
    {
        var rally = new Rally(Rally.Quiet()).Throw(x, y, toX, toY).Until(What.WallHit);
        var ball = rally.Round.Ball;

        Assert.That(rally.Count(What.WallHit), Is.EqualTo(1));
        Assert.That(System.Math.Sign(ball.DirectionX), Is.EqualTo(wayX));
        Assert.That(System.Math.Sign(ball.DirectionY), Is.EqualTo(wayY));
        Assert.That(ball.X, Is.InRange(230f + Ball.Radius, 770f - Ball.Radius));
        Assert.That(ball.Y, Is.GreaterThanOrEqualTo(56f + Ball.Radius));
    }

    [TestCase(0f, 0f)]
    [TestCase(0.5f, 30f)]
    [TestCase(-0.5f, -30f)]
    [TestCase(1f, 60f)]
    public void WhereTheBallMeetsThePaddleSetsWhereItGoes(float place, float degrees)
    {
        var rally = new Rally(Rally.Quiet());
        var x = 500f + place * rally.Round.Paddle.Half;
        rally.Throw(x, 560f, x, 640f).Until(What.PaddleHit);
        var ball = rally.Round.Ball;

        Assert.That(ball.DirectionY, Is.LessThan(0f));
        Assert.That(System.Math.Atan2(ball.DirectionX, -ball.DirectionY) * 180 / System.Math.PI, Is.EqualTo(degrees).Within(0.5));
    }

    [Test]
    public void AMissedBallIsReplacedOnThePaddle()
    {
        var rally = new Rally(Rally.Quiet()).Throw(250f, 600f, 250f, 700f).Until(What.BallLost);

        Assert.That(rally.Round.BallsLeft, Is.EqualTo(2));
        Assert.That(rally.Round.Ball.Held, Is.True);
        Assert.That(rally.Round.Outcome, Is.EqualTo(Outcome.Playing));
        Assert.That(rally.Log.Last().X, Is.EqualTo(250f).Within(0.5f));
    }

    [Test]
    public void TheRoundIsLostWithTheThirdBall()
    {
        var rally = new Rally(Rally.Quiet());
        for (var i = 0; i < 3; i++) rally.Throw(250f, 600f, 250f, 700f).Wait(1f);

        Assert.That(rally.Round.BallsLeft, Is.EqualTo(0));
        Assert.That(rally.Round.Outcome, Is.EqualTo(Outcome.Lost));
        Assert.That(rally.Count(What.BallLost), Is.EqualTo(2));
        Assert.That(rally.Count(What.LastBallLost), Is.EqualTo(1));
    }
}
