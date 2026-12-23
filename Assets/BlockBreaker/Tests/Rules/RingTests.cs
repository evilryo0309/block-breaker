using System;
using System.Linq;
using BlockBreaker;
using NUnit.Framework;

public class RingTests
{
    private const float Quarter = (float)Math.PI / 2f;

    [Test]
    public void ASpinningRingCarriesItsBricksClockwise()
    {
        // A quarter of a turn a second takes the brick from 12 o'clock to 3 o'clock.
        var brick = new Rally(Rally.Of(new Ring(0, "1...", spin: Quarter))).Wait(1f).Round.Bricks.Single();

        Assert.That(brick.X, Is.EqualTo(500f + 97f).Within(1.5f));
        Assert.That(brick.Y, Is.EqualTo(246f).Within(1.5f));
    }

    [Test]
    public void APendulumSwingsToBothSidesAndComesBack()
    {
        var rally = new Rally(Rally.Of(new Ring(Ring.PendulumOrbit, "..x.", swing: 0.6f), new Ring(0, "1...")));
        var brick = rally.Round.Bricks[0];
        var places = Enumerable.Range(0, (int)(Ring.SwingFor * 120f)).Select(_ =>
        {
            rally.Wait(Rally.Tick);
            return brick.Arc.Middle - Quarter;
        }).ToArray();

        Assert.That(places.Max(), Is.EqualTo(0.6f).Within(0.01f));
        Assert.That(places.Min(), Is.EqualTo(-0.6f).Within(0.01f));
        Assert.That(places.Last(), Is.EqualTo(0f).Within(0.02f));
    }

    [Test]
    public void ABrickThatSweepsIntoTheBallPushesItAlong()
    {
        // The brick reaches 45 degrees to each side of 12 o'clock and comes round clockwise, towards a ball that hardly moves away.
        var rally = new Rally(Rally.Of(5f, new Ring(0, "1...", spin: 1f), new Ring(2, "1..."))).Throw(500f + 97f, 246f, 500f + 97f, 346f);

        rally.Until(What.BrickDown);

        Assert.That(rally.Count(What.BrickDown), Is.EqualTo(1));
        Assert.That(rally.Round.Ball.DirectionY, Is.GreaterThan(0f), "It still goes the way the ring turns.");
    }
}
