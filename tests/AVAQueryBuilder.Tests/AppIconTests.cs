using Avalonia.Controls;
using AVAQueryBuilder;

namespace AVAQueryBuilder.Tests;

/// <summary>The icon: on every window, in the program, and the Linux desktop entry (install-desktop).</summary>
public sealed class AppIconTests
{
    [Fact]
    public void EveryWindow_WearsTheIcon() => HeadlessApp.Run(() =>
    {
        // Every window class the app has, made: App.axaml's style gives each the icon.
        var windowTypes = typeof(MainWindow).Assembly.GetTypes()
            .Where(t => typeof(Window).IsAssignableFrom(t) && !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) is not null)
            .ToList();
        Assert.True(windowTypes.Count >= 12, $"only {windowTypes.Count} window types found");
        foreach (var type in windowTypes)
        {
            var window = (Window)Activator.CreateInstance(type)!;
            Assert.True(window.Icon is not null, $"{type.Name} has no icon");
            window.Close();
        }
        // The windows built in code (Connect an Agent, Database Connections, the chat's) are plain Windows,
        // styled when shown.
        var plain = new Window();
        plain.Show();
        Assert.NotNull(plain.Icon);
        plain.Close();
    });

    [Fact]
    public void TheProgram_CarriesThePictureForTheDesktopEntry()
    {
        using var png = typeof(DesktopEntry).Assembly.GetManifestResourceStream("AppIcon.png");
        Assert.NotNull(png);
        var header = new byte[8];
        png.ReadExactly(header);
        Assert.Equal(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A }, header);
    }

    [Fact]
    public void TheEntry_RunsTheProgram_WithItsIcon_AndMatchesItsWindow()
    {
        var lines = DesktopEntry.Text("/opt/AVAQueryBuilder/AVAQueryBuilder", "/home/me/.local/share/icons/hicolor/512x512/apps/avaquerybuilder.png").Split('\n');
        Assert.Equal("[Desktop Entry]", lines[0]);
        Assert.Contains("Name=AVAQueryBuilder", lines);
        Assert.Contains("Exec=\"/opt/AVAQueryBuilder/AVAQueryBuilder\"", lines);
        Assert.Contains("TryExec=/opt/AVAQueryBuilder/AVAQueryBuilder", lines);
        Assert.Contains("Icon=/home/me/.local/share/icons/hicolor/512x512/apps/avaquerybuilder.png", lines);
        Assert.Contains("Categories=Development;Database;", lines);
        Assert.Contains("StartupWMClass=AVAQueryBuilder", lines);
    }

    [Theory]
    [InlineData("/opt/My Tools/AVAQueryBuilder", "\"/opt/My Tools/AVAQueryBuilder\"")]
    [InlineData("/opt/a\"b/AVAQueryBuilder", "\"/opt/a\\\\\"b/AVAQueryBuilder\"")]
    [InlineData("/opt/$HOME/AVAQueryBuilder", "\"/opt/\\\\$HOME/AVAQueryBuilder\"")]
    [InlineData("/opt/100%/AVAQueryBuilder", "\"/opt/100%%/AVAQueryBuilder\"")]
    public void Exec_QuotesThePath_AsTheSpecSays(string path, string expected) =>
        Assert.Equal(expected, DesktopEntry.Quote(path));

    [Fact]
    public void Install_WritesTheEntryAndIcon_AndUninstallTakesThemAway()
    {
        var home = Directory.CreateTempSubdirectory();
        try
        {
            var written = DesktopEntry.Install(home.FullName, "/opt/AVAQueryBuilder/AVAQueryBuilder", [1, 2, 3]);
            Assert.Equal([Path.Combine(home.FullName, "applications", "avaquerybuilder.desktop"),
                          Path.Combine(home.FullName, "icons", "hicolor", "512x512", "apps", "avaquerybuilder.png")], written);
            Assert.Contains("Icon=" + written[1], File.ReadAllText(written[0]));
            DesktopEntry.Install(home.FullName, "/elsewhere/AVAQueryBuilder", [4]);       // after moving: replaced
            Assert.Contains("TryExec=/elsewhere/AVAQueryBuilder", File.ReadAllText(written[0]));
            Assert.Equal(written, DesktopEntry.Uninstall(home.FullName));
            Assert.Empty(DesktopEntry.Uninstall(home.FullName));
        }
        finally { home.Delete(recursive: true); }
    }

    [Fact]
    public void TheCommands_AreRecognised_AndTheDataFolderIsXdgs()
    {
        Assert.True(DesktopEntry.IsCommand(["install-desktop"]));
        Assert.True(DesktopEntry.IsCommand(["UNINSTALL-DESKTOP"]));
        Assert.False(DesktopEntry.IsCommand(["--mcp"]));
        Assert.False(DesktopEntry.IsCommand([]));
        Assert.Equal("/data", DesktopEntry.DataHome("/data", "/home/me"));
        Assert.Equal(Path.Combine("/home/me", ".local", "share"), DesktopEntry.DataHome(null, "/home/me"));
        Assert.Equal(Path.Combine("/home/me", ".local", "share"), DesktopEntry.DataHome("relative", "/home/me"));
    }
}
