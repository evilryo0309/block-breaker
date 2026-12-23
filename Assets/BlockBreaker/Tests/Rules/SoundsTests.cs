using System;
using System.Linq;
using BlockBreaker;
using Kit;
using NUnit.Framework;

public class SoundsTests
{
    private static readonly Happening[] Everything = Enum.GetValues(typeof(What)).Cast<What>()
        .Select(what => new Happening(what))
        .Concat(Enumerable.Range(1, Round.LongestChain).Select(place => new Happening(What.BrickDown, points: place * Round.BrickPoints)))
        .ToArray();

    [Test]
    public void EverythingThatHappensMakesASound([Range(0, 21)] int number)
    {
        Assert.That(Everything.Length, Is.EqualTo(22), "The range above has to cover everything.");
        var sound = Sounds.For(Everything[number]);
        var samples = Synth.Render(sound.Notes, sound.Seconds);

        Assert.That(samples.Max(Math.Abs), Is.InRange(0.05f, 0.95f));
        Assert.That(sound.Notes.Max(n => n.Start + n.Length), Is.LessThanOrEqualTo(sound.Seconds + 1e-4f), "A note is cut off.");
    }

    [Test]
    public void EachBrickOfAChainSoundsHigherThanTheOneBefore()
    {
        var highest = Enumerable.Range(1, Round.LongestChain)
            .Select(place => Sounds.For(new Happening(What.BrickDown, points: place * Round.BrickPoints)))
            .Select(sound => sound.Notes.Where(n => n.Timbre == Timbre.Triangle).Max(n => n.From))
            .ToArray();

        Assert.That(highest, Is.Ordered.Ascending);
        Assert.That(highest, Is.Unique);
    }

    [Test]
    public void EverySoundIsReadyBeforeTheGameStarts() =>
        Assert.That(Everything.Select(happening => Sounds.For(happening)).Distinct(), Is.SubsetOf(Sounds.All));

    [Test]
    public void TheMusicLoopsWithoutAClickAndLeavesRoomForTheSounds()
    {
        var music = Synth.Render(Sounds.Music.Notes, Sounds.Music.Seconds, loop: true);

        Assert.That(music.Length, Is.EqualTo(20 * Synth.Rate));
        Assert.That(Math.Abs(music[0] - music[music.Length - 1]), Is.LessThan(0.02f));
        Assert.That(music.Max(Math.Abs), Is.InRange(0.3f, 0.9f));
    }
}
