using System;
using BlockBreaker;
using NUnit.Framework;

/// <summary>A brick from radius 100 to 120, a tenth of a turn wide, straight below the center. Y points down.</summary>
public class ArcTests
{
    private const float Down = (float)Math.PI / 2f;
    private static readonly Arc Brick = new Arc(100f, 120f, Down, (float)Math.PI / 10f);

    [TestCase(0f, 128f, 0f, 1f, 2f, TestName = "from outside")]
    [TestCase(0f, 93f, 0f, -1f, 3f, TestName = "from inside")]
    public void ABallAtTheFaceIsPushedStraightAway(float x, float y, float normalX, float normalY, float depth)
    {
        Assert.That(Brick.Touches(x, y, 10f, out var touch), Is.True);

        Assert.That(touch.X, Is.EqualTo(normalX).Within(1e-4f));
        Assert.That(touch.Y, Is.EqualTo(normalY).Within(1e-4f));
        Assert.That(touch.Depth, Is.EqualTo(depth).Within(1e-3f));
    }

    [Test]
    public void ABallAtTheEndIsPushedAlongTheRing()
    {
        // The end is 18 degrees from straight down, so at radius 110 it is at (34.0, 104.6). The way out is 18 degrees up from flat.
        const float endX = 33.992f, endY = 104.616f, outX = 0.95106f, outY = -0.30902f;

        Assert.That(Brick.Touches(endX + outX * 6f, endY + outY * 6f, 10f, out var touch), Is.True);

        Assert.That(touch.X, Is.EqualTo(outX).Within(1e-3f));
        Assert.That(touch.Y, Is.EqualTo(outY).Within(1e-3f));
        Assert.That(touch.Depth, Is.EqualTo(4f).Within(1e-2f));
    }

    [TestCase(0f, 131f)]
    [TestCase(0f, 89f)]
    [TestCase(0f, -110f)]
    [TestCase(60f, 92f)]
    public void ABallFurtherAwayDoesNotTouch(float x, float y) => Assert.That(Brick.Touches(x, y, 10f, out _), Is.False);

    [Test]
    public void ABallThatSankIntoTheBrickLeavesByTheNearerFace()
    {
        Assert.That(Brick.Touches(0f, 117f, 10f, out var touch), Is.True);

        Assert.That(touch.Y, Is.EqualTo(1f).Within(1e-4f));
        Assert.That(touch.Depth, Is.EqualTo(13f).Within(1e-3f));
    }

    [Test]
    public void AnArcAcrossTheSeamOfTheAnglesIsStillOneArc()
    {
        // Straight to the left the angle jumps from half a turn to minus half a turn.
        var left = new Arc(100f, 120f, (float)Math.PI, 0.3f);

        Assert.That(left.Touches(-125f, 10f, 10f, out _), Is.True);
        Assert.That(left.Touches(-125f, -10f, 10f, out _), Is.True);
        Assert.That(new Arc(100f, 120f, (float)Math.PI * 3f, 0.3f).Touches(-125f, -10f, 10f, out _), Is.True);
    }
}
