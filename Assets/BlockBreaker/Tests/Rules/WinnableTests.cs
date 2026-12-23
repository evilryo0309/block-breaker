using System;
using System.Linq;
using BlockBreaker;
using Kit;
using NUnit.Framework;

/// <summary>A player who watches the ball clears each level, in a fair time, and never waits long for the ball.</summary>
public class WinnableTests
{
    private const int Games = 20;

    [Test]
    public void ACarefulPlayerUsuallyClearsEveryLevel([Range(0, 3)] int level, [Values] Rally.Window window)
    {
        var games = Enumerable.Range(1, Games).Select(seed =>
        {
            var player = new CarefulPlayer((uint)seed);
            return new Rally(Levels.All[level], Rally.In(window), (uint)seed).Run(400f, player);
        }).ToArray();

        var cleared = games.Where(g => g.Round.Outcome == Outcome.Cleared).ToArray();
        var seconds = games.Average(g => g.Round.Time);
        TestContext.WriteLine($"level {level + 1}, {window}: {cleared.Length} of {Games} cleared, {seconds:0} s on average, {games.Max(g => g.Round.Time):0} s at most, " +
                              $"{cleared.Average(g => g.Round.BallsLeft):0.0} balls left, {cleared.Average(g => g.Log.Sum(h => h.Points)):0} points, longest wait {games.Max(g => g.LongestWait):0.0} s");
        Assert.That(cleared.Length, Is.GreaterThanOrEqualTo(14));
        Assert.That(seconds, Is.InRange(20f, 100f));
        Assert.That(games.Max(g => g.LongestWait), Is.LessThan(8f), "The ball flew too long without meeting the paddle or a brick that can break.");
    }
}

/// <summary>Looks at the ball seven times a second, guesses where it lands with some error, and meets it with a part of the paddle.</summary>
public sealed class CarefulPlayer
{
    private const float LookEvery = 0.15f, Error = 22f;

    private readonly Dice dice;
    private float nextLook, target, place;

    public CarefulPlayer(uint seed) => dice = new Dice(seed + 1000);

    public Controls Play(Round round)
    {
        if (round.Time < nextLook) return new Controls(target: target);
        nextLook = round.Time + LookEvery;
        var ball = round.Ball;
        if (ball.DirectionY <= 0f)
        {
            place = (dice.Next() * 2f - 1f) * 0.75f * round.Paddle.Half;
            return new Controls(target: target = ball.X);
        }
        target = Landing(round) + place + (dice.Next() * 2f - 1f) * Error;
        return new Controls(target: target);
    }

    private static float Landing(Round round)
    {
        var (ball, field) = (round.Ball, round.Field);
        float left = field.Left + Ball.Radius, room = field.Right - field.Left - Ball.Radius * 2f;
        var x = ball.X - left + (field.PaddleLine - ball.Y) * ball.DirectionX / ball.DirectionY;
        x = Math.Abs(x) % (room * 2f);
        return left + (x > room ? room * 2f - x : x);
    }
}
