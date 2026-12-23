using System;
using System.Linq;
using BlockBreaker;
using NUnit.Framework;

/// <summary>The ball must never fly in a loop that the player can only watch.</summary>
public class StuckBallTests
{
    /// <summary>A ring no ball gets through, and one brick inside it so the round goes on.</summary>
    private static readonly Level Shut = Rally.Of(new Ring(2, "xxxxxxxxxxxxxx"), new Ring(0, "1..."));

    private static float SecondsUntilThePlayerCanPlayOn(Rally rally)
    {
        while (rally.Round.Time < 60f && rally.Count(What.PaddleHit) + rally.Count(What.BallLost) == 0) rally.Wait(Rally.Tick);
        return rally.Round.Time;
    }

    [Test]
    public void ABallThatFliesFlatBetweenTheWallsComesDown([Values] Rally.Window window, [Values(1u, 2u, 3u, 4u, 5u)] uint seed)
    {
        var field = Rally.In(window);
        var y = field.PaddleLine - 100f;
        var rally = new Rally(Shut, field, seed).Throw(field.DialX, y, field.DialX + 1f, y);

        Assert.That(SecondsUntilThePlayerCanPlayOn(rally), Is.LessThan(8f));
    }

    [Test]
    public void ABallBehindAShutRingAlwaysComesDownInTenSeconds([Values] Rally.Window window)
    {
        var field = Rally.In(window);
        var slowest = Enumerable.Range(1, 300)
            .Max(seed => SecondsUntilThePlayerCanPlayOn(new Rally(Shut, field, (uint)seed).Throw(field.DialX, field.Top + 15f, field.DialX, field.Top)));

        Assert.That(slowest, Is.LessThan(10f));
    }

    [Test]
    public void ABallThatGoesStraightUpAndDownLeavesItsLineWhenThePaddleRests([Values(1u, 2u, 3u, 4u, 5u)] uint seed)
    {
        var rally = new Rally(Shut, seed: seed).Throw(500f, 600f, 500f, 400f).Wait(12f);

        Assert.That(rally.Log.Count(h => h.What == What.WallHit) + rally.Count(What.BallLost), Is.GreaterThan(0));
    }

    [Test]
    public void NoBounceLeavesTheBallAlmostFlat()
    {
        var rally = new Rally(Shut, Rally.Tall, seed: 9);
        rally.Throw(20f, 500f, 370f, 480f);
        var flattest = 1f;
        var bounces = 0;
        for (var i = 0; i < 120 * 60; i++)
        {
            var before = rally.Log.Count;
            rally.Round.Step(Rally.Tick, new Controls(target: rally.Round.Ball.X + 20f), rally.Log);
            if (rally.Log.Count == before) continue;
            bounces++;
            flattest = Math.Min(flattest, Math.Abs(rally.Round.Ball.DirectionY));
        }

        Assert.That(bounces, Is.GreaterThan(50));
        Assert.That(flattest, Is.GreaterThan(0.2f));
    }
}
