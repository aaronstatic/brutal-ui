using System;
using System.Collections.Generic;
using System.Text;
using Brutal.Numerics;
using BrutalUi.Core;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The tests of the mode list of <see cref="WindowManager"/>: the register check, the hide, the return at the place in
/// the stack, and the rule before the first mode.
/// </summary>
/// <remarks>
/// <para>
/// Each test uses a <see cref="WindowScene"/>. The fixture gives the windows <c>a</c>, <c>b</c>, and <c>c</c> no mode
/// list, so the phase 1 and 2 tests keep their order. A test that needs a list registers its own window with
/// <see cref="AddWindow"/>. The modes <c>play</c> and <c>menu</c> use the layout <c>wide</c>, and <c>map</c> uses
/// <c>tall</c>.
/// </para>
/// <para>
/// The layer reader is the last root of the context: <see cref="UiManager"/> moves each new layout root below the
/// layer, and these tests add no root of their own above it. <see cref="WindowScene.LayerNames"/> reads the parent of
/// the window <c>a</c> and throws once that window leaves the layer, so this class holds its own reader.
/// </para>
/// </remarks>
public sealed class WindowModeTests
{
    /// <summary>The message of a mode name of a window that the <see cref="UiManager"/> cannot resolve.</summary>
    private const string UnknownModeMessage = "A window names a mode that the UiManager has not registered.";

    /// <summary>The message of a window name that the manager cannot resolve.</summary>
    private const string UnknownWindowMessage = "No registered window holds the name.";

    /// <summary>The position of the window <c>d</c>, away from each panel element.</summary>
    private static readonly float2 SpotD = new(400f, 400f);

    /// <summary>The position of the window <c>e</c>.</summary>
    private static readonly float2 SpotE = new(450f, 300f);

    /// <summary>The position of the window <c>f</c>.</summary>
    private static readonly float2 SpotF = new(500f, 450f);

    /// <summary>Registers a content panel and a window of 200 by 150 with a mode list. The window starts closed.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="name">The UTF-8 name of the window. The panel takes the same name plus <c>.panel</c>.</param>
    /// <param name="position">The position of the window.</param>
    /// <param name="modes">The modes that the window opens in. An empty list means each mode.</param>
    /// <returns>The content factory of the panel.</returns>
    private static ContentFactory AddWindow(WindowScene scene, ReadOnlySpan<byte> name, float2 position, params WindowMode[] modes)
    {
        byte[] panel = [.. name, .. ".panel"u8];
        ContentFactory factory = new();
        scene.Ui.Register(new PanelDefinition(panel, "none"u8, factory.Create));
        scene.Windows.Register(new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = name,
            Panel = panel,
            DefaultPosition = position,
            DefaultSize = new float2(200f, 150f),
            Modes = modes,
        }));
        scene.Windows.GetChrome(name).TitleBar.Inline.Height = 24;
        return factory;
    }

    /// <summary>Adds one recording handler to <see cref="WindowManager.OpenChanged"/> of the scene.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The log. Each entry holds the sender, a copy of the name, and the state.</returns>
    private static List<(WindowManager Manager, string Name, bool IsOpen)> Watch(WindowScene scene)
    {
        List<(WindowManager Manager, string Name, bool IsOpen)> log = [];
        scene.Windows.OpenChanged += (manager, name, isOpen) =>
        {
            log.Add((manager, Encoding.UTF8.GetString(name), isOpen));
        };
        return log;
    }

    /// <summary>Gives the window layer, the last root of the context.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The layer.</returns>
    private static Element Layer(WindowScene scene)
    {
        ReadOnlySpan<Element> roots = scene.Context.Roots;
        return roots[roots.Length - 1];
    }

    /// <summary>Gives the names of the children of an element, in order.</summary>
    /// <param name="parent">The parent element.</param>
    /// <returns>The names with no separator.</returns>
    private static string Names(Element parent)
    {
        string names = string.Empty;
        foreach (Element child in parent.Children)
        {
            names += child.Name;
        }

        return names;
    }

    /// <summary>Gives a viewport point inside an element, away from its start edges.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The point. <see cref="LayoutNode.Rect"/> is local to the parent, so the walk adds each offset.</returns>
    private static float2 PointIn(Element element)
    {
        float4 rect = element.Layout.Rect;
        float2 at = new(rect.X + rect.Z * 0.6f, rect.Y + rect.W * 0.75f);
        for (Element? parent = element.Parent; parent is not null; parent = parent.Parent)
        {
            float4 local = parent.Layout.Rect;
            at += new float2(local.X, local.Y);
        }

        return at;
    }

    /// <summary>Registers a panel and a mode <c>bad</c> whose factory runs the code inside the mode diff.</summary>
    /// <param name="scene">The scene. It holds the layout <c>wide</c>.</param>
    /// <param name="inside">The code.</param>
    private static void AddModeWithFactory(WindowScene scene, Action inside)
    {
        ContentFactory factory = new() { Inside = inside };
        scene.Ui.Register(new PanelDefinition("bad.panel"u8, "main"u8, factory.Create));
        ModePanel[] entries = [new ModePanel("main"u8, "bad.panel"u8)];
        scene.Ui.Register(new ModeDefinition("bad"u8, "wide"u8, entries));
    }

    /// <summary>Creates a definition for the window <c>d</c> and the panel <c>d.panel</c>.</summary>
    /// <param name="modes">The modes that the window opens in.</param>
    /// <returns>The definition.</returns>
    private static WindowDefinition NewListed(params WindowMode[] modes)
    {
        return new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = "d"u8,
            Panel = "d.panel"u8,
            DefaultPosition = SpotD,
            DefaultSize = new float2(200f, 150f),
            Modes = modes,
        });
    }

    [Fact]
    public void ARegisterWithAnUnknownModeNameThrowsAndLeavesTheNameFree()
    {
        WindowScene scene = new();
        ContentFactory factory = new();
        scene.Ui.Register(new PanelDefinition("d.panel"u8, "none"u8, factory.Create));
        int before = scene.Commands.Count;

        ArgumentException e = Assert.Throws<ArgumentException>("window", () => scene.Windows.Register(
            NewListed(new WindowMode("play"u8), new WindowMode("nope"u8))));

        Assert.StartsWith(UnknownModeMessage, e.Message);
        Assert.Equal(before, scene.Commands.Count);
        ArgumentException fault = Assert.Throws<ArgumentException>("name", () => scene.Windows.IsOpen("d"u8));
        Assert.StartsWith(UnknownWindowMessage, fault.Message);
        Assert.Equal(0, factory.Calls);

        scene.Windows.Register(NewListed(new WindowMode("play"u8)));
        Assert.Equal(before + 3, scene.Commands.Count);
        Assert.False(scene.Windows.IsOpen("d"u8));
    }

    [Fact]
    public void AWindowWithNoListStaysShownInEachMode()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);

        scene.Ui.SetMode("play"u8);
        scene.Settle();
        Assert.True(scene.Windows.IsShown("a"u8));

        scene.Ui.SetMode("menu"u8);
        scene.Settle();
        Assert.True(scene.Windows.IsShown("a"u8));

        scene.Ui.SetMode("map"u8);
        scene.Settle();
        Assert.True(scene.Windows.IsShown("a"u8));
        Assert.Equal(1, scene.A.Calls);
        Assert.Equal("a", Names(Layer(scene)));
    }

    [Fact]
    public void AWindowWithAListHidesAndComesBackWithItsContentPositionAndSize()
    {
        WindowScene scene = new();
        ContentFactory d = AddWindow(scene, "d"u8, SpotD, new WindowMode("play"u8));
        scene.Ui.SetMode("play"u8);
        scene.Windows.Open("d"u8);
        scene.Settle();
        WindowChrome chrome = scene.Windows.GetChrome("d"u8);
        Element content = chrome.Content!;
        chrome.Position = new float2(300f, 220f);
        chrome.Size = new float2(260f, 190f);

        scene.Ui.SetMode("menu"u8);
        scene.Settle();

        Assert.True(scene.Windows.IsOpen("d"u8));
        Assert.False(scene.Windows.IsShown("d"u8));
        Assert.Null(chrome.Parent);
        Assert.Same(content, chrome.Content);
        Assert.Equal(1, d.Calls);

        scene.Ui.SetMode("play"u8);
        scene.Settle();

        Assert.True(scene.Windows.IsShown("d"u8));
        Assert.Equal("d", Names(Layer(scene)));
        Assert.Same(content, chrome.Content);
        Assert.Equal(300f, chrome.Position.X);
        Assert.Equal(220f, chrome.Position.Y);
        Assert.Equal(260f, chrome.Size.X);
        Assert.Equal(190f, chrome.Size.Y);
        Assert.Equal(1, d.Calls);
    }

    [Fact]
    public void TwoOfThreeWindowsHideAndComeBackAtTheirPlaces()
    {
        WindowScene scene = new();
        AddWindow(scene, "d"u8, SpotD, new WindowMode("play"u8));
        AddWindow(scene, "e"u8, SpotE);
        AddWindow(scene, "f"u8, SpotF, new WindowMode("play"u8));
        scene.Ui.SetMode("play"u8);
        scene.Windows.Open("d"u8);
        scene.Windows.Open("e"u8);
        scene.Windows.Open("f"u8);
        scene.Settle();
        Assert.Equal("def", Names(Layer(scene)));

        scene.Ui.SetMode("menu"u8);
        scene.Settle();
        Assert.Equal("e", Names(Layer(scene)));
        Assert.False(scene.Windows.IsShown("d"u8));
        Assert.False(scene.Windows.IsShown("f"u8));

        scene.Ui.SetMode("play"u8);
        scene.Settle();
        Assert.Equal("def", Names(Layer(scene)));
        Assert.True(scene.Windows.IsShown("d"u8));
        Assert.True(scene.Windows.IsShown("f"u8));
    }

    [Fact]
    public void ARaiseOfAHiddenWindowChangesTheStackOnly()
    {
        WindowScene scene = new();
        AddWindow(scene, "d"u8, SpotD, new WindowMode("play"u8));
        AddWindow(scene, "e"u8, SpotE);
        AddWindow(scene, "f"u8, SpotF, new WindowMode("play"u8));
        scene.Ui.SetMode("play"u8);
        scene.Windows.Open("d"u8);
        scene.Windows.Open("e"u8);
        scene.Windows.Open("f"u8);
        scene.Settle();

        scene.Ui.SetMode("menu"u8);
        scene.Settle();
        Assert.Equal("e", Names(Layer(scene)));
        List<(WindowManager Manager, string Name, bool IsOpen)> log = Watch(scene);

        scene.Windows.Open("d"u8);

        Assert.True(scene.Windows.IsOpen("d"u8));
        Assert.False(scene.Windows.IsShown("d"u8));
        Assert.Equal("e", Names(Layer(scene)));
        Assert.Empty(log);

        scene.Ui.SetMode("play"u8);
        scene.Settle();
        Assert.Equal("efd", Names(Layer(scene)));
    }

    [Fact]
    public void ACloseOfAHiddenWindowChangesTheStackOnly()
    {
        WindowScene scene = new();
        ContentFactory f = AddWindow(scene, "f"u8, SpotF, new WindowMode("play"u8));
        AddWindow(scene, "d"u8, SpotD, new WindowMode("play"u8));
        AddWindow(scene, "e"u8, SpotE);
        scene.Ui.SetMode("play"u8);
        scene.Windows.Open("d"u8);
        scene.Windows.Open("e"u8);
        scene.Windows.Open("f"u8);
        scene.Settle();
        Assert.Equal("def", Names(Layer(scene)));

        scene.Ui.SetMode("menu"u8);
        scene.Settle();
        List<(WindowManager Manager, string Name, bool IsOpen)> log = Watch(scene);

        scene.Windows.Close("f"u8);

        Assert.False(scene.Windows.IsOpen("f"u8));
        Assert.False(scene.Windows.IsShown("f"u8));
        Assert.Equal("e", Names(Layer(scene)));
        Assert.Single(log);
        Assert.False(log[0].IsOpen);

        scene.Ui.SetMode("play"u8);
        scene.Settle();
        Assert.Equal("de", Names(Layer(scene)));
        Assert.Equal(1, f.Calls);
    }

    [Fact]
    public void AnOpenInAnUnlistedModeRecordsHidesAndReportsOnce()
    {
        WindowScene scene = new();
        ContentFactory d = AddWindow(scene, "d"u8, SpotD, new WindowMode("map"u8));
        scene.Ui.SetMode("play"u8);
        scene.Settle();
        List<(WindowManager Manager, string Name, bool IsOpen)> log = Watch(scene);

        scene.Windows.Open("d"u8);

        Assert.True(scene.Windows.IsOpen("d"u8));
        Assert.False(scene.Windows.IsShown("d"u8));
        Assert.Null(scene.Windows.GetChrome("d"u8).Parent);
        Assert.Equal(1, d.Calls);
        Assert.Single(log);
        Assert.Same(scene.Windows, log[0].Manager);
        Assert.Equal("d", log[0].Name);
        Assert.True(log[0].IsOpen);

        scene.Ui.SetMode("map"u8);
        scene.Settle();

        Assert.True(scene.Windows.IsShown("d"u8));
        Assert.Equal("d", Names(Layer(scene)));
        Assert.Equal(1, d.Calls);
        Assert.Single(log);
    }

    [Fact]
    public void BeforeTheFirstModeAWindowWithNoListShows()
    {
        WindowScene scene = new();

        scene.Windows.Open("a"u8);

        Assert.True(scene.Windows.IsShown("a"u8));
        Assert.Equal("a", Names(Layer(scene)));
        Assert.Equal(1, scene.A.Calls);
    }

    [Fact]
    public void BeforeTheFirstModeAWindowWithAListStaysHiddenUntilAModeListsIt()
    {
        WindowScene scene = new();
        ContentFactory d = AddWindow(scene, "d"u8, SpotD, new WindowMode("play"u8));
        scene.Windows.Open("a"u8);
        scene.Windows.Open("d"u8);

        Assert.True(scene.Windows.IsShown("a"u8));
        Assert.True(scene.Windows.IsOpen("d"u8));
        Assert.False(scene.Windows.IsShown("d"u8));
        Assert.Equal("a", Names(Layer(scene)));

        scene.Ui.SetMode("menu"u8);
        scene.Settle();
        Assert.False(scene.Windows.IsShown("d"u8));
        Assert.Equal("a", Names(Layer(scene)));

        scene.Ui.SetMode("play"u8);
        scene.Settle();
        Assert.True(scene.Windows.IsShown("d"u8));
        Assert.Equal("ad", Names(Layer(scene)));
        Assert.Equal(1, d.Calls);
    }

    [Fact]
    public void AChangeWithALayoutSwapHidesAndShowsTheWindows()
    {
        WindowScene scene = new();
        AddWindow(scene, "d"u8, SpotD, new WindowMode("map"u8));
        AddWindow(scene, "e"u8, SpotE);
        scene.Ui.SetMode("play"u8);
        scene.Windows.Open("e"u8);
        scene.Windows.Open("d"u8);
        scene.Settle();
        Assert.Equal("e", Names(Layer(scene)));
        Element layer = Layer(scene);

        scene.Ui.SetMode("map"u8);
        scene.Settle();

        Assert.True(scene.Windows.IsShown("d"u8));
        Assert.True(scene.Windows.IsShown("e"u8));
        Assert.Equal("ed", Names(layer));
        Assert.Equal(2, scene.Context.Roots.Length);
        Assert.Same(scene.TallRoot, scene.Context.Roots[0]);
        Assert.Same(layer, scene.Context.Roots[1]);

        scene.Ui.SetMode("play"u8);
        scene.Settle();
        Assert.False(scene.Windows.IsShown("d"u8));
        Assert.Equal("e", Names(layer));
    }

    [Fact]
    public void ABackStepRunsTheWindowStep()
    {
        WindowScene scene = new();
        AddWindow(scene, "d"u8, SpotD, new WindowMode("play"u8));
        AddWindow(scene, "e"u8, SpotE);
        scene.Ui.SetMode("play"u8);
        scene.Windows.Open("d"u8);
        scene.Windows.Open("e"u8);
        scene.Settle();
        Assert.Equal("de", Names(Layer(scene)));

        scene.Ui.SetMode("menu"u8);
        scene.Settle();
        Assert.Equal("e", Names(Layer(scene)));

        Assert.True(scene.Ui.History.Back());
        scene.Settle();

        Assert.NotNull(scene.Ui.CurrentMode);
        Assert.True(scene.Ui.CurrentMode!.Name.SequenceEqual("play"u8));
        Assert.True(scene.Windows.IsShown("d"u8));
        Assert.Equal("de", Names(Layer(scene)));
    }

    [Fact]
    public void AHideAndAShowThroughTheModeRuleReportNothing()
    {
        WindowScene scene = new();
        AddWindow(scene, "d"u8, SpotD, new WindowMode("play"u8));
        scene.Ui.SetMode("play"u8);
        List<(WindowManager Manager, string Name, bool IsOpen)> log = Watch(scene);
        scene.Windows.Open("d"u8);
        Assert.Single(log);

        scene.Ui.SetMode("menu"u8);
        scene.Settle();
        scene.Ui.SetMode("play"u8);
        scene.Settle();
        Assert.Single(log);

        scene.Windows.Close("d"u8);
        Assert.Equal(2, log.Count);
        Assert.False(log[1].IsOpen);
    }

    [Fact]
    public void AWindowThatStaysThroughTheWindowStepMarksNoStyleBit()
    {
        WindowScene scene = new();
        AddWindow(scene, "d"u8, SpotD, new WindowMode("play"u8));
        AddWindow(scene, "e"u8, SpotE);
        scene.Ui.SetMode("play"u8);
        scene.Windows.Open("e"u8);
        scene.Windows.Open("d"u8);
        scene.Settle();
        WindowChrome stays = scene.Windows.GetChrome("e"u8);
        WindowChrome leaves = scene.Windows.GetChrome("d"u8);
        Assert.Equal(DirtyFlags.None, stays.Dirty & DirtyFlags.Style);

        scene.Ui.SetMode("menu"u8);
        scene.Context.OnBeforeUpdate!(0f);

        Assert.Equal(DirtyFlags.None, stays.Dirty & DirtyFlags.Style);
        Assert.Null(leaves.Parent);
        Assert.Equal("e", Names(Layer(scene)));
    }

    [Fact]
    public void AFactoryThatThrowsInADiffLeavesEachWindowAsItWas()
    {
        WindowScene scene = new();
        ContentFactory d = AddWindow(scene, "d"u8, SpotD, new WindowMode("play"u8));
        scene.Ui.SetMode("play"u8);
        scene.Windows.Open("a"u8);
        scene.Windows.Open("d"u8);
        scene.Settle();
        Assert.Equal("ad", Names(Layer(scene)));

        bool throws = true;
        AddModeWithFactory(scene, () =>
        {
            if (throws)
            {
                throw new FactoryFailure();
            }
        });
        scene.Ui.SetMode("bad"u8);

        Assert.Throws<FactoryFailure>(scene.Settle);

        Assert.Equal("ad", Names(Layer(scene)));
        Assert.True(scene.Windows.IsShown("a"u8));
        Assert.True(scene.Windows.IsShown("d"u8));
        Assert.NotNull(scene.Ui.TargetMode);

        throws = false;
        scene.Settle();

        Assert.NotNull(scene.Ui.CurrentMode);
        Assert.True(scene.Ui.CurrentMode!.Name.SequenceEqual("bad"u8));
        Assert.Null(scene.Ui.TargetMode);
        Assert.True(scene.Windows.IsOpen("d"u8));
        Assert.False(scene.Windows.IsShown("d"u8));
        Assert.True(scene.Windows.IsShown("a"u8));
        Assert.Equal("a", Names(Layer(scene)));
        Assert.Equal(1, d.Calls);
    }

    [Fact]
    public void AHiddenWindowLosesFocusHoverAndActiveInTheSameUpdate()
    {
        WindowScene scene = new();
        ContentFactory d = AddWindow(scene, "d"u8, SpotD, new WindowMode("play"u8));
        scene.Ui.SetMode("play"u8);
        scene.Windows.Open("d"u8);
        scene.Settle();
        TextField field = new(new TextField.CreateInfo { Capacity = 16 });
        field.Inline.Width = 60;
        field.Inline.Height = 20;
        d.Last!.Children.Add(field);
        scene.Settle();

        scene.Push(UiEventType.PointerDown, PointIn(field));
        scene.Settle();
        Assert.Same(field, scene.Context.FocusedElement);
        Assert.Equal(PseudoStates.Focus | PseudoStates.Hover | PseudoStates.Active,
            field.States & (PseudoStates.Focus | PseudoStates.Hover | PseudoStates.Active));

        scene.Ui.SetMode("menu"u8);
        scene.Settle();

        Assert.Null(scene.Context.FocusedElement);
        Assert.Equal(PseudoStates.None, field.States & (PseudoStates.Focus | PseudoStates.Hover | PseudoStates.Active));
        Assert.False(scene.Windows.IsShown("d"u8));
    }

    /// <summary>The exception of a content factory in the mode diff.</summary>
    private sealed class FactoryFailure : Exception
    {
    }
}
