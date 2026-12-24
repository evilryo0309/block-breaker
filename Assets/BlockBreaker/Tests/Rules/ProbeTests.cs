using System.Globalization;
using System.Threading;
using BlockBreaker;
using Kit;
using NUnit.Framework;

public class ProbeTests
{
    [Test]
    public void ItWritesTheGameAsJson()
    {
        var before = Thread.CurrentThread.CurrentCulture;
        try
        {
            // A culture with a decimal comma would break the JSON.
            Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
            var level = Rally.Of(new Ring(0, "1.x."));
            var stage = new Stage(new Session(new[] { level }, Rally.Wide, seed: 1, best: 0, calm: false), Words.En, calm: false) { Touch = true };
            stage.Advance(1f / 60f, default, press: true);

            Assert.That(Probe.Describe(stage, View.Fit(1000f, 680f, 1000f, 680f)), Is.EqualTo(
                "{\"step\":\"Playing\",\"howTo\":\"Drag to move, tap to launch\",\"level\":0,\"score\":0,\"balls\":3,\"down\":0,\"total\":1," +
                "\"paused\":null,\"buttons\":{\"Sound\":[970,30,56,56],\"Pause\":[914,30,56,56]}," +
                "\"width\":1000.0,\"height\":680.0,\"left\":230.0,\"right\":770.0,\"paddle\":[500.0,630.0,56.0]," +
                "\"held\":true,\"ball\":[500.0,623.0,0.00,0.00],\"bricks\":[[500.0,149.0]]}"));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = before;
        }
    }
}
