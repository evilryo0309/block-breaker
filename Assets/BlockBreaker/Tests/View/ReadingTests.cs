using System;
using System.Collections.Generic;
using System.Linq;
using BlockBreaker;
using Kit;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>Draws the screens with words at the sizes of real windows, and reads where the look puts the words and how large.</summary>
public class ReadingTests
{
    private const float Frame = 1f / 60f;
    // A space has nothing in it, but the font gives it a box of two pixels.
    private const float SpaceBox = 2.5f;
    /// <summary>The row at the top of the screen, which is not between the bricks and the paddle.</summary>
    private const float TopRow = 48f;
    /// <summary>Half of the drawing on a corner button, without the empty edge around it.</summary>
    private const float Icon = 13f;

    private static readonly string[] Looks = AssetDatabase.FindAssets("t:Look").Select(AssetDatabase.GUIDToAssetPath).ToArray();

    private static readonly (int Width, int Height)[] Windows =
    {
        (1440, 900),
        // Phones, with and without the bars of the page and of the browser.
        (390, 844), (360, 696), (390, 664), (360, 596),
        // A tablet both ways, and the lowest window that still gets the game.
        (768, 1024), (1024, 768), (1000, 480),
    };

    public enum Moment { Title, Opening, Held, Cleared, Lost, Won }

    /// <summary>One brick that closes the whole ring, so the first ball breaks it.</summary>
    private static readonly Level Easy = new Level(480f, 480f, new Ring(1, "1"));

    private RenderTexture target;
    private Painter painter;

    [SetUp]
    public void OpenPainter()
    {
        painter = new Painter(Shader.Find("Kit/Paint"));
        target = new RenderTexture(16, 16, 0, RenderTextureFormat.ARGB32);
        RenderTexture.active = target;
    }

    [TearDown]
    public void ClosePainter()
    {
        RenderTexture.active = null;
        painter.Dispose();
        target.Release();
    }

    [Test]
    public void EveryLineHasRoomBetweenTheBricksAndThePaddle(
        [ValueSource(nameof(Looks))] string path, [ValueSource(nameof(Windows))] (int, int) window, [Values] Moment moment, [Values] bool chinese)
    {
        var (field, view, words) = Draw(path, window, moment, chinese);
        var rings = field.DialY + Ring.OuterOf(moment == Moment.Title ? Ring.Orbits - 1 : Ring.PendulumOrbit);
        // The score on the dial has the bricks around it.
        var lines = LinesOf(words.Where(box => box.yMin > view.Top + TopRow * view.Unit && box.yMin > field.DialY + Field.DialRadius));

        Assert.That(lines.Count, Is.EqualTo(LinesAt(moment, field)), "two lines run into each other");
        Assert.That(lines[0].yMin, Is.GreaterThan(rings), "on the bricks");
        Assert.That(lines.Last().yMax, Is.LessThan(field.PaddleLine - Ball.Radius * 2f), "on the ball or the paddle");
        Assert.That(lines.Min(line => line.xMin), Is.GreaterThan(view.Left + 8f * view.Pixel), "cut on the left");
        Assert.That(lines.Max(line => line.xMax), Is.LessThan(view.Right - 8f * view.Pixel), "cut on the right");
    }

    [Test]
    public void TheNameOfTheLevelStaysClearOfTheBallsAndTheButtons(
        [ValueSource(nameof(Looks))] string path, [ValueSource(nameof(Windows))] (int, int) window, [Values(0, 1, 2, 3)] int level, [Values] bool chinese)
    {
        var (_, view, words) = Draw(path, window, Moment.Held, chinese, level);
        var name = Around(words.Where(box => box.yMax < view.Top + TopRow * view.Unit));

        Assert.That(name.xMin, Is.GreaterThan(view.Left + (26f + 2f * 20f + Ball.Radius) * view.Unit), "on the balls");
        Assert.That(name.xMax, Is.LessThan(Corner.X(view, CornerButton.Pause) - Icon * view.Unit), "on the pause button");
        Assert.That(name.yMin, Is.GreaterThan(view.Top), "cut at the top");
    }

    // The letters "p" and "T" of the hints stand 0.93 of the size of the font apart, and a box has a pixel of room on each side.
    [Test]
    public void AHintIsNeverSmallerThanSixteenPixels(
        [ValueSource(nameof(Looks))] string path, [ValueSource(nameof(Windows))] (int, int) window, [Values(Moment.Title, Moment.Held)] Moment moment)
    {
        var (field, view, words) = Draw(path, window, moment, chinese: false);

        var last = LinesOf(words.Where(box => box.yMin > field.DialY + Field.DialRadius)).Last();

        Assert.That(last.height / view.Pixel, Is.GreaterThanOrEqualTo(14.5f));
    }

    private static int LinesAt(Moment moment, Field field)
    {
        switch (moment)
        {
            case Moment.Title: return field.Tall ? 5 : 4;
            case Moment.Cleared: return 2;
            case Moment.Lost:
            case Moment.Won: return 3;
            default: return 1;
        }
    }

    private (Field, View, IReadOnlyList<Rect>) Draw(string path, (int Width, int Height) window, Moment moment, bool chinese, int level = 0)
    {
        var field = Field.Fit(window.Width, window.Height);
        var view = View.Fit(window.Width, window.Height, field.Width, field.Height);
        var stage = PlayTo(moment, field, chinese, level);
        painter.Paint(view, () => AssetDatabase.LoadAssetAtPath<Look>(path).Draw(painter, stage));
        return (field, view, WordsOn(painter.Shapes));
    }

    private static Stage PlayTo(Moment moment, Field field, bool chinese, int level)
    {
        var last = moment == Moment.Cleared || moment == Moment.Won ? Easy : Levels.All[level];
        var levels = Enumerable.Repeat(Easy, level).Append(last).Concat(moment == Moment.Won ? Array.Empty<Level>() : new[] { Easy }).ToArray();
        var stage = new Stage(new Session(levels, field, seed: 7, best: 0, calm: false), chinese ? Words.Zh : Words.En, calm: false) { Touch = field.Tall };
        void Run(float seconds, bool press = false)
        {
            for (var left = seconds; left > 0f; left -= Frame) stage.Advance(Frame, default, press && stage.Session.Round.Ball.Held);
        }

        var flow = stage.Session.Flow;
        if (moment == Moment.Title)
        {
            Run(1.5f);
            return stage;
        }
        stage.Advance(Frame, default, press: true);
        while (flow.Level < level) Run(Frame, press: true);
        if (moment == Moment.Opening) Run(1.3f);
        if (moment == Moment.Held) Run(2.5f);
        if (moment == Moment.Opening || moment == Moment.Held) return stage;
        while (flow.Step == FlowStep.Playing) stage.Advance(Frame, moment == Moment.Lost ? new Controls(target: 0f) : default, stage.Session.Round.Ball.Held);
        Run(1.8f);
        return stage;
    }

    // Every font has its own material, and material 0 holds the shapes. Two triangles make a letter.
    private static IReadOnlyList<Rect> WordsOn(Shapes shapes)
    {
        var words = new List<Rect>();
        foreach (var batch in shapes.Batches.Where(batch => batch.Material != 0))
            for (var i = batch.Start; i < batch.Start + batch.Count; i += 3)
            {
                Vertex a = shapes.Vertices[shapes.Triangles[i]], b = shapes.Vertices[shapes.Triangles[i + 1]], c = shapes.Vertices[shapes.Triangles[i + 2]];
                if (a.Ink.A == 0) continue;
                var box = Rect.MinMaxRect(Mathf.Min(a.X, b.X, c.X), Mathf.Min(a.Y, b.Y, c.Y), Mathf.Max(a.X, b.X, c.X), Mathf.Max(a.Y, b.Y, c.Y));
                if (box.width > SpaceBox || box.height > SpaceBox) words.Add(box);
            }
        return words;
    }

    /// <summary>The words that stand side by side, from the top of the screen to the bottom.</summary>
    private static IReadOnlyList<Rect> LinesOf(IEnumerable<Rect> words)
    {
        var lines = new List<Rect>();
        foreach (var box in words.OrderBy(box => box.yMin))
        {
            var last = lines.Count - 1;
            if (last < 0 || box.yMin > lines[last].yMax) lines.Add(box);
            else lines[last] = Around(new[] { lines[last], box });
        }
        return lines;
    }

    private static Rect Around(IEnumerable<Rect> boxes)
    {
        var all = boxes.ToArray();
        return Rect.MinMaxRect(all.Min(box => box.xMin), all.Min(box => box.yMin), all.Max(box => box.xMax), all.Max(box => box.yMax));
    }
}
