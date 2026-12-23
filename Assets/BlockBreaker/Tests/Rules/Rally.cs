using System;
using System.Collections.Generic;
using System.Linq;
using BlockBreaker;
using Kit;

/// <summary>Runs a round the way the game does and keeps everything that happened.</summary>
public sealed class Rally
{
    public const float Tick = 1f / 120f;

    /// <summary>1000 x 680. The walls are at 230 and 770, the ceiling at 56, the dial at (500, 246), the paddle line at 630.</summary>
    public static readonly Field Wide = Field.Fit(1000, 680);
    public static readonly Field Tall = Field.Fit(390, 844);
    /// <summary>The same phone while the browser shows its address bar.</summary>
    public static readonly Field Short = Field.Fit(390, 664);

    public enum Window { Wide, Tall, Short }

    public static Field In(Window window) => window == Window.Wide ? Wide : window == Window.Tall ? Tall : Short;

    public readonly Round Round;
    public readonly List<Happening> Log = new List<Happening>();

    public Rally(Level level, Field field = null, uint seed = 1) => Round = new Round(level, field ?? Wide, new Dice(seed));

    public Rally Launch()
    {
        Round.Launch(Log);
        return this;
    }

    /// <summary>Puts the ball in flight at any place, on its way to <paramref name="toX"/>, <paramref name="toY"/>.</summary>
    public Rally Throw(float x, float y, float toX, float toY)
    {
        Round.Ball.Send(x, y, toX - x, toY - y);
        return this;
    }

    public Rally Run(float seconds, Func<Round, Controls> player)
    {
        for (var left = seconds; left > 0f && Round.Outcome == Outcome.Playing; left -= Tick) Round.Step(Tick, player(Round), Log);
        return this;
    }

    /// <summary>Plays with this player, who also sends off each ball.</summary>
    public Rally Run(float seconds, CarefulPlayer player)
    {
        var waited = 0f;
        for (var left = seconds; left > 0f && Round.Outcome == Outcome.Playing; left -= Tick)
        {
            if (Round.Ball.Held && Round.Time > 0.5f) Launch();
            var before = Log.Count;
            Round.Step(Tick, player.Play(Round), Log);
            waited = Log.Skip(before).Any(h => h.What is What.PaddleHit or What.BrickHit or What.BrickDown or What.BallLost) ? 0f : waited + Tick;
            LongestWait = Math.Max(LongestWait, waited);
        }
        return this;
    }

    /// <summary>The longest time in which the ball met neither the paddle nor a brick that can break.</summary>
    public float LongestWait { get; private set; }

    public Rally Wait(float seconds) => Run(seconds, _ => default);

    /// <summary>Runs until this happens, or for 20 seconds.</summary>
    public Rally Until(What what)
    {
        for (var i = 0; i < 20 * 120 && Count(what) == 0; i++) Round.Step(Tick, default, Log);
        return this;
    }

    public int Count(What what) => Log.Count(h => h.What == what);

    /// <summary>Bricks out of the way of a ball that flies near the walls or below the dial.</summary>
    public static Level Quiet(float speed = 480f) => Of(speed, new Ring(1, "1"));

    public static Level Of(params Ring[] rings) => Of(480f, rings);

    public static Level Of(float speed, params Ring[] rings) => new Level(speed, speed, rings);
}
