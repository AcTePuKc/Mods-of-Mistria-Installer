using Garethp.ModsOfMistriaInstallerLib.Installer;
using ModsOfMistriaInstallerLibTests.Fixtures;
using ModsOfMistriaInstallerLibTests.TestUtils;

namespace ModsOfMistriaInstallerLibTests.Installer;

[TestFixture]
public class FontInstallerTest
{
    [Test]
    public void CopiesTtfFromFontsFolderIntoFlatArchive()
    {
        var mod = new MockMod(new Dictionary<string, object>
        {
            ["fonts/fnt_mistria_birdseed_bul.ttf"] = "font-test-payload"
        });
        var modifier = new MockFileModifier(new Dictionary<string, string>());

        Assert.That(mod.GetAllFiles(".ttf"), Is.EquivalentTo(new[] { "fonts/fnt_mistria_birdseed_bul.ttf" }));

        var reports = new List<string>();
        new FontInstaller(modifier).Install(mod, (message, _) => reports.Add(message));

        Assert.That(reports, Is.Not.Empty);
        Assert.That(modifier.Exists("fonts/fnt_mistria_birdseed_bul.ttf"), Is.True);

        Assert.That(
            modifier.GetFile("fonts/fnt_mistria_birdseed_bul.ttf"),
            Is.EqualTo("font-test-payload"));
        Assert.That(
            modifier.HasBinaryFile("assets/fonts/fnt_mistria_birdseed_bul.ttf"),
            Is.False,
            "1.0.9 archives are flat; fonts must not be written below the legacy assets/ wrapper");
    }

    [Test]
    public void IgnoresTtfOutsideFontsFolder()
    {
        var mod = new MockMod(new Dictionary<string, object>
        {
            ["images/not-a-font.ttf"] = "font-test-payload"
        });
        var modifier = new MockFileModifier(new Dictionary<string, string>());

        new FontInstaller(modifier).Install(mod, (_, _) => { });

        Assert.That(
            modifier.Exists("images/not-a-font.ttf"),
            Is.False);
    }
}
