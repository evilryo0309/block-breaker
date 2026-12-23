using System;
using System.Linq;
using BlockBreaker;
using NUnit.Framework;

public class BrickTests
{
    // On the wide field the dial is at (500, 246). A ball thrown up from (500, 600) meets the place at 6 o'clock first.
    private static Rally Upwards(Level level, int throws = 1)
    {
        var rally = new Rally(level);
        for (var i = 0; i < throws; i++) rally.Throw(500f, 420f, 500f, 246f).Wait(0.15f);
        return rally;
    }

    [Test]
    public void ARingHasOneBrickForEachLetterClockwiseFromTwelve()
    {
        var bricks = new Rally(Rally.Of(new Ring(0, "1.x3"))).Round.Bricks;

        // Orbit 0 lies from 88 to 106 around the dial. Three o'clock is empty.
        Assert.That(bricks.Select(b => (Math.Round(b.X), Math.Round(b.Y))), Is.EqualTo(new[] { (500d, 149d), (500d, 343d), (403d, 246d) }));
        Assert.That(bricks.Select(b => b.HitsLeft), Is.EqualTo(new[] { 1, 0, 3 }));
        Assert.That(bricks.Select(b => b.Breakable), Is.EqualTo(new[] { true, false, true }));
    }

    [Test]
    public void BricksSideBySideLeaveNoRoomForTheBall()
    {
        var bricks = new Rally(Rally.Of(new Ring(2, "11111111111111"))).Round.Bricks;

        var gap = (bricks[1].Arc.Middle - bricks[1].Arc.Half - bricks[0].Arc.Middle - bricks[0].Arc.Half) * bricks[0].Arc.Outer;
        Assert.That(gap, Is.InRange(3f, 8f));
    }

    [TestCase("..1.", 1)]
    [TestCase("..2.", 2)]
    [TestCase("..3.", 3)]
    public void ABrickBreaksAfterAsManyHitsAsItsLetter(string places, int hits)
    {
        var level = Rally.Of(new Ring(2, places), new Ring(0, "1..."));

        var almost = Upwards(level, hits - 1);
        Assert.That(almost.Round.Bricks[0].HitsLeft, Is.EqualTo(1));
        Assert.That(almost.Count(What.BrickHit), Is.EqualTo(hits - 1));

        var broken = Upwards(level, hits);
        Assert.That(broken.Round.Bricks[0].Alive, Is.False);
        Assert.That(broken.Round.Down, Is.EqualTo(1));
        Assert.That(broken.Count(What.BrickDown), Is.EqualTo(1));
        Assert.That(broken.Round.Ball.DirectionY, Is.GreaterThan(0f), "The ball comes back from the brick it breaks.");
    }

    [Test]
    public void TheBallFliesThroughThePlaceOfABrokenBrick()
    {
        var rally = Upwards(Rally.Of(new Ring(2, "..1."), new Ring(0, "1...")), throws: 2);

        // Behind the broken brick at 382 to 400 only the dial itself is in the way, at 312.
        Assert.That(rally.Count(What.BrickDown), Is.EqualTo(1));
        Assert.That(rally.Until(What.DialHit).Count(What.DialHit), Is.EqualTo(1));
        Assert.That(rally.Log.Last().Y, Is.EqualTo(246f + 66f).Within(1f));
    }

    [Test]
    public void AnUnbreakableBrickOnlyTurnsTheBallAround()
    {
        var rally = Upwards(Rally.Of(new Ring(2, "..x."), new Ring(0, "1...")), throws: 20);

        Assert.That(rally.Count(What.Blocked), Is.EqualTo(20));
        Assert.That(rally.Round.Bricks[0].Alive, Is.True);
        Assert.That(rally.Round.Down, Is.EqualTo(0));
        Assert.That(rally.Log.Sum(h => h.Points), Is.EqualTo(0));
    }

    [Test]
    public void TheRoundIsClearedWithTheLastBrickThatCanBreak()
    {
        var rally = Upwards(Rally.Of(new Ring(2, "x.1.")));

        Assert.That(rally.Round.Total, Is.EqualTo(1));
        Assert.That(rally.Round.Outcome, Is.EqualTo(Outcome.Cleared));
    }

    [Test]
    public void AClearedRoundCannotBeLost()
    {
        var rally = Upwards(Rally.Of(new Ring(2, "..1.")));
        rally.Round.Launch(rally.Log);
        for (var i = 0; i < 600; i++) rally.Round.Step(Rally.Tick, new Controls(target: 0f), rally.Log);

        Assert.That(rally.Round.Outcome, Is.EqualTo(Outcome.Cleared));
        Assert.That(rally.Round.BallsLeft, Is.EqualTo(3));
        Assert.That(rally.Count(What.BallLost), Is.EqualTo(0));
    }

    [Test]
    public void EachBrickBrokenBeforeThePaddleIsWorthMoreThanTheOneBefore()
    {
        // Ten hits have to be 10 points each, a break 50 times its place in the chain.
        var level = Rally.Of(new Ring(2, "..1."), new Ring(1, "..1."), new Ring(0, "1.2."));
        var rally = Upwards(level, throws: 4);

        Assert.That(rally.Log.Where(h => h.Points > 0).Select(h => (h.What, h.Points)), Is.EqualTo(new[]
        {
            (What.BrickDown, 50), (What.BrickDown, 100), (What.BrickHit, 10), (What.BrickDown, 150),
        }));
        Assert.That(rally.Round.Chain, Is.EqualTo(3));

        rally.Throw(500f, 600f, 500f, 640f).Until(What.PaddleHit);
        Assert.That(rally.Round.Chain, Is.EqualTo(0));
    }

    [Test]
    public void ALostBallEndsTheChain()
    {
        var rally = Upwards(Rally.Of(new Ring(2, "1.1.")));
        Assert.That(rally.Round.Chain, Is.EqualTo(1));

        rally.Throw(250f, 660f, 250f, 700f).Until(What.BallLost);

        Assert.That(rally.Round.Chain, Is.EqualTo(0));
    }

    [Test]
    public void ABrickFromTheTenthOnIsWorthTheSame()
    {
        var rally = new Rally(Rally.Of(new Ring(2, "111111111111")));
        for (var hour = 0; hour < 12; hour++)
        {
            float angle = (float)(hour * Math.PI / 6), outX = (float)Math.Sin(angle), outY = -(float)Math.Cos(angle);
            rally.Throw(500f + outX * 175f, 246f + outY * 175f, 500f, 246f).Wait(0.05f);
        }

        Assert.That(rally.Log.Select(h => h.Points).Where(p => p > 0), Is.EqualTo(new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450, 500, 500, 500 }));
    }

    [Test]
    public void TheBallGetsFasterAsTheBricksFall()
    {
        var level = new Level(400f, 600f, new Ring(2, "1.1."));
        var rally = Upwards(level);

        // Half of the bricks are down, so the ball is half way from 400 to 600.
        Assert.That(rally.Round.Speed, Is.EqualTo(500f).Within(0.01f));
    }
}
