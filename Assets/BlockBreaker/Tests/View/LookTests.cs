using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BlockBreaker;
using Kit;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>Plays a whole game with each look and draws every screen into Logs/looks, so a new look can be seen without a build.</summary>
public class LookTests
{
    private const float Frame = 1f / 60f;

    private static readonly string[] Looks = AssetDatabase.FindAssets("t:Look").Select(AssetDatabase.GUIDToAssetPath).ToArray();

    [Test]
    public void ALookDrawsEveryScreen([ValueSource(nameof(Looks))] string path, [Values] bool tall, [Values] bool chinese)
    {
        var (width, height, ratio) = tall ? (780, 1688, 2f) : (1920, 1080, 1f);
        using var film = new Film(path, width, height, ratio, Levels.All, chinese ? Words.Zh : Words.En);
        var name = $"{(tall ? "tall" : "wide")}-{(chinese ? "zh" : "en")}";
        var session = film.Session;

        film.Run(4f);
        film.Shoot($"{name}-title");
        film.Press();
        film.Run(0.25f);
        film.Shoot($"{name}-opening");
        film.Run(1f);
        film.Shoot($"{name}-started");
        film.Run(1f);
        film.Shoot($"{name}-held");
        film.Press();
        film.Until(() => session.Round.Down >= 10, () => AutoPlay.Steer(session.Round));
        film.Run(0.16f);
        film.Shoot($"{name}-break");
        session.Halt();
        film.Shoot($"{name}-paused");
        session.Resize(tall ? Field.Fit(1024, 768) : Field.Fit(768, 1024));
        film.Shoot($"{name}-turned");
        session.Resize(session.Round.Field);
        film.Choose(PauseChoice.GoOn);
        film.Until(() => session.Flow.Step != FlowStep.Playing, () => new Controls(target: 0f), press: true);
        film.Run(1.5f);
        film.Shoot($"{name}-lost");

        Assert.That(session.Flow.Step, Is.EqualTo(FlowStep.Lost));
    }

    [Test]
    public void ALookAsksForAnUprightPhone([ValueSource(nameof(Looks))] string path, [Values] bool chinese)
    {
        using var film = new Film(path, 1688, 692, 2f, Levels.All, chinese ? Words.Zh : Words.En);
        film.Session.Resize(film.Session.Round.Field, needsUpright: true);
        film.Shoot($"low-{(chinese ? "zh" : "en")}-upright");
    }

    [Test]
    public void ALookDrawsEveryLevel([ValueSource(nameof(Looks))] string path, [Values(1, 2, 3, 4)] int level)
    {
        using var film = new Film(path, 780, 1688, 2f, new[] { Levels.All[level - 1] }, Words.Zh);
        var session = film.Session;
        film.Press();
        film.Run(1f);
        film.Press();
        film.Until(() => session.Round.Down >= 5, () => AutoPlay.Steer(session.Round), press: true);
        film.Shoot($"level-{level}");
        film.Until(() => session.Flow.Step != FlowStep.Playing, () => AutoPlay.Steer(session.Round), press: true);
        film.Run(1.5f);
        film.Shoot($"level-{level}-end");
    }

    private sealed class Film : IDisposable
    {
        private const int LongestWait = 60 * 60 * 10;

        private readonly Look look;
        private readonly Painter painter = new Painter(Shader.Find("Kit/Paint"));
        private readonly RenderTexture target;
        private readonly Stage stage;
        private readonly float ratio;

        public Session Session => stage.Session;

        /// <param name="ratio">Screen pixels in one pixel of the page.</param>
        public Film(string path, int width, int height, float ratio, IReadOnlyList<Level> levels, Words words)
        {
            this.ratio = ratio;
            look = AssetDatabase.LoadAssetAtPath<Look>(path);
            var session = new Session(levels, Field.Fit(width / ratio, height / ratio), seed: 7, best: 0, calm: false);
            stage = new Stage(session, words, calm: false) { Touch = height > width };
            target = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
        }

        public void Press() => stage.Advance(Frame, default, press: true);

        public void Choose(PauseChoice choice) => stage.Advance(Frame, default, press: false, choice);

        public void Run(float seconds)
        {
            for (var left = seconds; left > 0f; left -= Frame) stage.Advance(Frame, default, press: false);
        }

        public void Until(Func<bool> done, Func<Controls> controls, bool press = false)
        {
            for (var i = 0; !done(); i++)
            {
                Assert.That(i, Is.LessThan(LongestWait), "The game never got there.");
                stage.Advance(Frame, controls(), press && Session.Round.Ball.Held);
            }
        }

        public void Shoot(string moment)
        {
            var name = $"{look.name}-{moment}";
            var field = Session.Round.Field;
            RenderTexture.active = target;
            GL.Clear(true, true, Color.black);
            painter.Paint(View.Fit(target.width, target.height, field.Width, field.Height, ratio), () => look.Draw(painter, stage));
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = null;
            Directory.CreateDirectory("Logs/looks");
            File.WriteAllBytes($"Logs/looks/{name}.png", picture.EncodeToPNG());

            var colors = picture.GetPixels32().Distinct().Take(20).Count();
            UnityEngine.Object.DestroyImmediate(picture);
            Assert.That(colors, Is.EqualTo(20), $"{name} is close to empty");
            Assert.That(painter.Shapes.Vertices.Any(v => float.IsNaN(v.X) || float.IsNaN(v.Y)), Is.False, name);
        }

        public void Dispose()
        {
            painter.Dispose();
            target.Release();
        }
    }
}
