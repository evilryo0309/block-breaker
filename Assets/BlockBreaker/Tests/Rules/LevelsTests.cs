using System.Linq;
using BlockBreaker;
using NUnit.Framework;

public class LevelsTests
{
    [Test]
    public void ThereAreFourAndEachHasANameInBothLanguages()
    {
        Assert.That(Levels.All.Count, Is.EqualTo(4));
        Assert.That(Words.Zh.LevelNames.Count, Is.EqualTo(4));
        Assert.That(Words.En.LevelNames.Count, Is.EqualTo(4));
    }

    // The scenes of 2018 hold 14, 14, 0 and 1 bricks, then 14, 14, 6 and 0, then 0, 0, 6 and 7. The remake leaves out the
    // one unbreakable brick of the first level, and adds a ring of twelve to the third.
    [TestCase(0, 14, 14, 0, 0)]
    [TestCase(1, 14, 14, 6, 0)]
    [TestCase(2, 12, 0, 6, 7)]
    public void TheFirstThreeGrewOutOfTheLevelsOfTheOriginal(int level, int once, int twice, int thrice, int never)
    {
        var bricks = new Rally(Levels.All[level]).Round.Bricks;

        Assert.That(new[] { 1, 2, 3, 0 }.Select(hits => bricks.Count(b => b.Hits == hits)), Is.EqualTo(new[] { once, twice, thrice, never }));
    }
}
