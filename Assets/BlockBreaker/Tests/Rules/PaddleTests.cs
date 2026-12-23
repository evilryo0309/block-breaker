using BlockBreaker;
using NUnit.Framework;

public class PaddleTests
{
    private const float Tick = Rally.Tick;

    private static Paddle Move(Field field, float seconds, Controls controls)
    {
        var paddle = new Paddle(field);
        for (var left = seconds; left > Tick / 2f; left -= Tick) paddle.Move(Tick, controls);
        return paddle;
    }

    [Test]
    public void ItStartsInTheMiddle() => Assert.That(new Paddle(Rally.Wide).X, Is.EqualTo(500f));

    [Test]
    public void TheKeysMoveItAtOneSpeed()
    {
        // A tenth of a second at 700 a second.
        Assert.That(Move(Rally.Wide, 0.1f, new Controls(steer: 1f)).X, Is.EqualTo(570f).Within(0.1f));
        Assert.That(Move(Rally.Wide, 0.1f, new Controls(steer: -1f)).X, Is.EqualTo(430f).Within(0.1f));
    }

    [Test]
    public void AFingerIsFollowedAlmostAtOnceAndNeverOvershot()
    {
        Assert.That(Move(Rally.Wide, 0.1f, new Controls(target: 700f)).X, Is.EqualTo(700f));
        Assert.That(Move(Rally.Wide, Tick, new Controls(target: 501f)).X, Is.EqualTo(501f));
    }

    [TestCase(-500f)]
    [TestCase(5000f)]
    public void ItStopsAtTheWalls(float target)
    {
        var paddle = Move(Rally.Wide, 1f, new Controls(target: target));

        Assert.That(paddle.X - paddle.Half, Is.GreaterThanOrEqualTo(230f));
        Assert.That(paddle.X + paddle.Half, Is.LessThanOrEqualTo(770f));
        Assert.That(System.Math.Abs(paddle.X - 500f) + paddle.Half, Is.EqualTo(270f).Within(0.01f));
    }
}
