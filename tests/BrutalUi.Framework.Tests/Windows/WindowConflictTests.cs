using System;
using Brutal.Numerics;
using BrutalUi.Core;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The tests of the panel-conflict checks: a panel in two places is an error.
/// <see cref="WindowManager.Register(WindowDefinition)"/> rejects a panel that a registered mode or another window
/// holds, and <see cref="UiManager.Register(ModeDefinition)"/> rejects a panel that a window holds.
/// </summary>
/// <remarks>
/// <para>
/// Each test uses a fresh <see cref="WindowScene"/>. The fixture holds the modes <c>play</c>, <c>menu</c>, and
/// <c>map</c>, each with its own panel, and the windows <c>a</c>, <c>b</c>, and <c>c</c>, each with its claimed
/// panel. A test registers its own panels, windows, and modes with test-local names, in the manner of the
/// <c>AddWindow</c> helper of <see cref="WindowModeTests"/>.
/// </para>
/// <para>
/// The command rule: the fixture holds nine commands, three for each window. A rejected register leaves the count
/// unchanged and stores no command, and the free re-register adds exactly three. A rejected mode call stores no
/// mode, and the rejected mode name registers again with another panel.
/// </para>
/// </remarks>
public sealed class WindowConflictTests
{
    /// <summary>The message of a window whose panel a registered mode holds.</summary>
    private const string ModeHoldsPanelMessage =
        "A registered mode holds the panel of this window. Put the panel in one window or in one mode slot.";

    /// <summary>The message of a window whose panel another window holds.</summary>
    private const string AnotherWindowHoldsPanelMessage =
        "Another window holds the panel of this window. Give each window its own panel.";

    /// <summary>The message of a mode that names a panel a window holds.</summary>
    private const string ModeNamesWindowPanelMessage =
        "A mode names a panel that a window holds. Put the panel in one window or in one mode slot.";

    /// <summary>The message of a window name that the manager cannot resolve.</summary>
    private const string UnknownWindowMessage = "No registered window holds the name.";

    /// <summary>The message of a mode name that the <see cref="UiManager"/> cannot resolve.</summary>
    private const string UnknownModeNameMessage = "No registered mode holds the name.";

    /// <summary>Registers a panel whose factory builds one plain element.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="panel">The UTF-8 name of the panel.</param>
    /// <param name="slot">The preferred slot name. Window panels use <c>none</c>, and mode panels use <c>main</c>.</param>
    private static void AddPanel(WindowScene scene, ReadOnlySpan<byte> panel, ReadOnlySpan<byte> slot)
    {
        scene.Ui.Register(new PanelDefinition(panel, slot, _ => new Element()));
    }

    /// <summary>Registers a content panel named after the window, then a window of 200 by 150 with no mode list.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="name">The UTF-8 name of the window.</param>
    private static void AddWindow(WindowScene scene, ReadOnlySpan<byte> name)
    {
        byte[] panel = [.. name, .. ".panel"u8];
        AddPanel(scene, panel, "none"u8);
        scene.Windows.Register(NewWindow(name, panel));
    }

    /// <summary>Creates a definition for a window with the given panel and no mode list.</summary>
    /// <param name="name">The UTF-8 name of the window.</param>
    /// <param name="panel">The UTF-8 name of the content panel.</param>
    /// <returns>The definition.</returns>
    private static WindowDefinition NewWindow(ReadOnlySpan<byte> name, ReadOnlySpan<byte> panel)
    {
        return new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = name,
            Panel = panel,
            DefaultPosition = new float2(400f, 400f),
            DefaultSize = new float2(200f, 150f),
        });
    }

    /// <summary>Creates a definition for a mode of the layout <c>wide</c> with one placement of the panel.</summary>
    /// <param name="mode">The UTF-8 name of the mode.</param>
    /// <param name="panel">The UTF-8 name of the panel.</param>
    /// <returns>The definition.</returns>
    private static ModeDefinition NewMode(ReadOnlySpan<byte> mode, ReadOnlySpan<byte> panel)
    {
        ModePanel[] entries = [new ModePanel("main"u8, panel)];
        return new ModeDefinition(mode, "wide"u8, entries);
    }

    [Fact]
    public void AWindowThatRepeatsAModePanelThrowsAndLeavesTheNameFree()
    {
        WindowScene scene = new();
        AddPanel(scene, "g.panel"u8, "none"u8);
        int before = scene.Commands.Count;

        ArgumentException e = Assert.Throws<ArgumentException>("window",
            () => scene.Windows.Register(NewWindow("g"u8, "play.panel"u8)));

        Assert.StartsWith(ModeHoldsPanelMessage, e.Message);
        Assert.Equal(before, scene.Commands.Count);
        Assert.False(scene.Commands.Contains("window.open.g"u8));
        Assert.False(scene.Commands.Contains("window.close.g"u8));
        Assert.False(scene.Commands.Contains("window.toggle.g"u8));
        ArgumentException fault = Assert.Throws<ArgumentException>("name", () => scene.Windows.IsOpen("g"u8));
        Assert.StartsWith(UnknownWindowMessage, fault.Message);

        scene.Windows.Register(NewWindow("g"u8, "g.panel"u8));
        Assert.Equal(before + 3, scene.Commands.Count);
        Assert.True(scene.Commands.Contains("window.open.g"u8));
        Assert.False(scene.Windows.IsOpen("g"u8));
    }

    [Fact]
    public void AWindowThenAModeThatRepeatsItsPanelThrowsAndLeavesTheModeNameFree()
    {
        WindowScene scene = new();
        AddWindow(scene, "h"u8);
        AddPanel(scene, "free.panel"u8, "main"u8);
        int before = scene.Commands.Count;

        ArgumentException e = Assert.Throws<ArgumentException>("mode",
            () => scene.Ui.Register(NewMode("later"u8, "h.panel"u8)));

        Assert.StartsWith(ModeNamesWindowPanelMessage, e.Message);
        Assert.Equal(before, scene.Commands.Count);
        ArgumentException fault = Assert.Throws<ArgumentException>("name", () => scene.Ui.SetMode("later"u8));
        Assert.StartsWith(UnknownModeNameMessage, fault.Message);

        scene.Ui.Register(NewMode("later"u8, "free.panel"u8));
        scene.Ui.SetMode("later"u8);
        scene.Settle();
        Assert.NotNull(scene.Ui.CurrentMode);
        Assert.True(scene.Ui.CurrentMode!.Name.SequenceEqual("later"u8));
    }

    [Fact]
    public void ASecondWindowOnOnePanelThrowsAndLeavesTheNameFree()
    {
        WindowScene scene = new();
        AddWindow(scene, "k"u8);
        AddPanel(scene, "free.panel"u8, "none"u8);
        int before = scene.Commands.Count;

        ArgumentException e = Assert.Throws<ArgumentException>("window",
            () => scene.Windows.Register(NewWindow("m"u8, "k.panel"u8)));

        Assert.StartsWith(AnotherWindowHoldsPanelMessage, e.Message);
        Assert.Equal(before, scene.Commands.Count);
        Assert.False(scene.Commands.Contains("window.open.m"u8));
        Assert.False(scene.Commands.Contains("window.close.m"u8));
        Assert.False(scene.Commands.Contains("window.toggle.m"u8));
        ArgumentException fault = Assert.Throws<ArgumentException>("name", () => scene.Windows.IsOpen("m"u8));
        Assert.StartsWith(UnknownWindowMessage, fault.Message);

        scene.Windows.Register(NewWindow("m"u8, "free.panel"u8));
        Assert.Equal(before + 3, scene.Commands.Count);
        Assert.True(scene.Commands.Contains("window.toggle.m"u8));
        Assert.False(scene.Windows.IsOpen("k"u8));
        Assert.False(scene.Windows.IsOpen("m"u8));
    }

    [Fact]
    public void AModeThatRepeatsThePanelOfAnotherModeStaysValid()
    {
        WindowScene scene = new();
        AddPanel(scene, "shared.panel"u8, "main"u8);

        scene.Ui.Register(NewMode("x1"u8, "shared.panel"u8));
        scene.Ui.Register(NewMode("x2"u8, "shared.panel"u8));

        scene.Ui.SetMode("x2"u8);
        scene.Settle();
        Assert.NotNull(scene.Ui.CurrentMode);
        Assert.True(scene.Ui.CurrentMode!.Name.SequenceEqual("x2"u8));
    }

    [Fact]
    public void AModeThatNamesAFixtureWindowPanelThrowsAndTheModeNameStaysFree()
    {
        WindowScene scene = new();
        AddPanel(scene, "free.panel"u8, "main"u8);
        int before = scene.Commands.Count;

        ArgumentException e = Assert.Throws<ArgumentException>("mode",
            () => scene.Ui.Register(NewMode("later"u8, "a.panel"u8)));

        Assert.StartsWith(ModeNamesWindowPanelMessage, e.Message);
        Assert.Equal(before, scene.Commands.Count);

        scene.Ui.Register(NewMode("later"u8, "free.panel"u8));
        Assert.Equal(before, scene.Commands.Count);
    }
}
