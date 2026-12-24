using BlockBreaker;
using NUnit.Framework;

public class FieldTests
{
    [Test]
    public void ADesktopWindowKeepsTheWallsInTheMiddle()
    {
        var field = Field.Fit(1360, 680);

        Assert.That(field.Tall, Is.False);
        Assert.That((field.Width, field.Height), Is.EqualTo((1280f, 680f)));
        Assert.That((field.Left, field.Right), Is.EqualTo((370f, 910f)));
        Assert.That(field.DialX, Is.EqualTo(640f));
    }

    [Test]
    public void OnAPhoneTheWallsAreTheEdgesOfTheScreen()
    {
        var field = Field.Fit(390, 844);

        Assert.That(field.Tall, Is.True);
        Assert.That((field.Width, field.Height), Is.EqualTo((390f, 844f)));
        Assert.That((field.Left, field.Right), Is.EqualTo((0f, 390f)));
    }

    [Test]
    public void AShorterPhoneGetsAWiderFieldSoTheBallKeepsItsWay()
    {
        var field = Field.Fit(390, 664);

        Assert.That(field.Height, Is.EqualTo(760f));
        Assert.That(field.Width / field.Height, Is.EqualTo(390f / 664f).Within(1e-4f));
    }

    [TestCase(844, 390, true)]
    [TestCase(844, 296, true)]
    [TestCase(932, 430, true)]
    [TestCase(390, 844, false)]
    [TestCase(320, 460, false)]
    [TestCase(1024, 768, false)]
    [TestCase(1440, 900, false)]
    public void APhoneHeldSidewaysIsTooLow(int width, int height, bool tooLow) => Assert.That(Field.TooLow(width, height), Is.EqualTo(tooLow));

    [TestCase(1920, 1080)]
    [TestCase(390, 844)]
    [TestCase(390, 664)]
    [TestCase(100, 1000)]
    [TestCase(3000, 400)]
    [TestCase(500, 500)]
    [TestCase(499, 500)]
    [TestCase(320, 460)]
    public void InAnyWindowTheBallCanGoAllTheWayAroundTheDial(int width, int height)
    {
        var field = Field.Fit(width, height);
        const float room = Ball.Radius * 2f + 6f;

        Assert.That(field.DialX - Ring.OuterOf(Ring.Orbits - 1) - field.Left, Is.GreaterThan(room), "beside it");
        Assert.That(field.DialY - Ring.OuterOf(Ring.Orbits - 1) - field.Top, Is.GreaterThan(room), "over it");
        Assert.That(field.PaddleLine - (field.DialY + Ring.OuterOf(Ring.PendulumOrbit)), Is.GreaterThan(120f), "under it");
        Assert.That(field.PaddleLine, Is.LessThan(field.Height - 40f));
    }
}
