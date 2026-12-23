using System;
using System.Collections.Generic;
using System.Text;
using Brutal.Numerics;
using BrutalUi.Core;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The tests of close, toggle, the commands, the close button, and the report of <see cref="WindowManager"/>.
/// </summary>
/// <remarks>
/// Each test uses a <see cref="WindowScene"/>. The tests of the report read the sender, the copied name, and the
/// state of each call. The name is valid during the call only, so the recording handler copies it.
/// </remarks>
public sealed class WindowOpenCloseTests
{
    /// <summary>The message of a call from a binding handler.</summary>
    private const string BindingMessage =
        "A binding handler must not create a window manager and must not open, close, or toggle a window.";

    /// <summary>The message of a window name that the manager cannot resolve.</summary>
    private const string UnknownWindowMessage = "No registered window holds the name.";

    /// <summary>The message of a command name of a window that the registry holds.</summary>
    private const string CommandClashMessage =
        "The command registry already holds an open, close, or toggle command for this window name.";

    /// <summary>The message of an open of a window whose element a <see cref="UiContext"/> holds as a root.</summary>
    private const string ChromeIsRootMessage =
        "The element of the window is a root of the UiContext. The manager owns it, so do not add it as a root.";

    /// <summary>The handler of a planted command. It does nothing.</summary>
    private static readonly CommandHandler s_noop = static target => _ = target;

    /// <summary>Registers a panel and window <c>d</c> with closable <see langword="false"/>.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The element of the window.</returns>
    private static WindowChrome AddClosableFalse(WindowScene scene)
    {
        scene.Ui.Register(new PanelDefinition("d.panel"u8, "none"u8, new ContentFactory().Create));
        scene.Windows.Register(new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = "d"u8,
            Panel = "d.panel"u8,
            DefaultPosition = new float2(400f, 300f),
            DefaultSize = new float2(200f, 150f),
            Closable = false,
        }));
        scene.Windows.GetChrome("d"u8).TitleBar.Inline.Height = 24;
        return scene.Windows.GetChrome("d"u8);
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

    /// <summary>Writes an inline width of 24 into the close button, so a press can hit it. The scene has no sheet.</summary>
    /// <param name="scene">The scene.</param>
    private static void MakeCloseVisible(WindowScene scene)
    {
        scene.Windows.GetChrome("a"u8).CloseButton.Inline.Width = 24;
    }

    /// <summary>Gives a point inside the close button of the window <c>a</c>, away from each grip band.</summary>
    /// <param name="scene">The scene. The window <c>a</c> must be open, laid out, and the button made visible.</param>
    /// <returns>The point.</returns>
    private static float2 ClosePoint(WindowScene scene)
    {
        return PointIn(scene.Windows.GetChrome("a"u8).CloseButton);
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

    /// <summary>Gives the window layer through the window <c>b</c>. The window <c>b</c> must be in the layer.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The layer.</returns>
    private static Element LayerOf(WindowScene scene)
    {
        return scene.Windows.GetChrome("b"u8).Parent
            ?? throw new InvalidOperationException("The window b is not in the layer.");
    }

    [Fact]
    public void ACloseKeepsContentPositionAndSizeAndTheReopenGoesInFront()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        WindowChrome chrome = scene.Windows.GetChrome("a"u8);
        Element content = chrome.Content!;

        scene.Push(UiEventType.PointerDown, WindowScene.OverBarOfA);
        scene.Settle();
        scene.Push(UiEventType.PointerMove, WindowScene.OverBarOfA + new float2(30f, 40f));
        scene.Settle();
        scene.Push(UiEventType.PointerUp, WindowScene.OverBarOfA + new float2(30f, 40f));
        scene.Settle();
        chrome.Size = new float2(250f, 180f);

        scene.Windows.Close("a"u8);

        Assert.False(scene.Windows.IsOpen("a"u8));
        Assert.False(scene.Windows.IsShown("a"u8));
        Assert.Null(chrome.Parent);
        Assert.Same(content, chrome.Content);
        Assert.Equal(80f, chrome.Position.X);
        Assert.Equal(90f, chrome.Position.Y);
        Assert.Equal(250f, chrome.Size.X);
        Assert.Equal(180f, chrome.Size.Y);

        scene.Windows.Open("a"u8);

        Assert.True(scene.Windows.IsShown("a"u8));
        Assert.Equal("ba", scene.LayerNames());
        Assert.Equal(1, scene.A.Calls);
        Assert.Same(content, chrome.Content);
        Assert.Equal(80f, chrome.Position.X);
        Assert.Equal(90f, chrome.Position.Y);
    }

    [Fact]
    public void AToggleOfAClosedWindowOpensIt()
    {
        WindowScene scene = new();

        scene.Windows.Toggle("a"u8);

        Assert.True(scene.Windows.IsOpen("a"u8));
        Assert.True(scene.Windows.IsShown("a"u8));
        Assert.Equal(1, scene.A.Calls);
    }

    [Fact]
    public void AToggleOfTheFrontWindowClosesIt()
    {
        WindowScene scene = new();
        scene.OpenAAndB();

        scene.Windows.Toggle("b"u8);

        Assert.False(scene.Windows.IsOpen("b"u8));
        Assert.True(scene.Windows.IsOpen("a"u8));
        Assert.Equal("a", scene.LayerNames());
    }

    [Fact]
    public void AToggleOfARearWindowClosesIt()
    {
        WindowScene scene = new();
        scene.OpenAAndB();

        scene.Windows.Toggle("a"u8);

        Assert.False(scene.Windows.IsOpen("a"u8));
        Assert.False(scene.Windows.IsShown("a"u8));
        Assert.True(scene.Windows.IsOpen("b"u8));
        Assert.Equal("b", Names(LayerOf(scene)));
    }

    [Fact]
    public void ACloseOfAClosedWindowChangesNothing()
    {
        WindowScene scene = new();
        scene.OpenAAndB();

        scene.Windows.Close("c"u8);

        Assert.Equal("ab", scene.LayerNames());
        Assert.Equal(0, scene.C.Calls);
        Assert.False(scene.Windows.IsOpen("c"u8));
    }

    [Fact]
    public void TheThreeCommandsOpenCloseAndToggle()
    {
        WindowScene scene = new();

        Assert.True(scene.Commands.Contains("window.open.a"u8));
        Assert.True(scene.Commands.Contains("window.close.a"u8));
        Assert.True(scene.Commands.Contains("window.toggle.a"u8));
        Assert.Equal(9, scene.Commands.Count);

        Assert.True(scene.Commands.Invoke("window.open.a"u8));
        Assert.True(scene.Windows.IsOpen("a"u8));
        scene.Commands.Invoke("window.close.a"u8);
        Assert.False(scene.Windows.IsOpen("a"u8));
        scene.Commands.Invoke("window.toggle.a"u8);
        Assert.True(scene.Windows.IsOpen("a"u8));
        scene.Commands.Invoke("window.toggle.a"u8);
        Assert.False(scene.Windows.IsOpen("a"u8));
    }

    [Fact]
    public void ABoundButtonRunsTheWindowCommand()
    {
        WindowScene scene = new();
        scene.Ui.SetMode("play"u8);
        scene.Settle();
        scene.PlayButton.BindCommand(scene.Commands, "window.toggle.a"u8);

        scene.Click(WindowScene.OverPanelButton);

        Assert.True(scene.Windows.IsOpen("a"u8));
        Assert.True(scene.Windows.IsShown("a"u8));

        scene.Click(WindowScene.OverPanelButton);

        Assert.False(scene.Windows.IsOpen("a"u8));
    }

    [Theory]
    [InlineData("open")]
    [InlineData("close")]
    [InlineData("toggle")]
    public void ACommandNameClashThrowsAndChangesNothing(string which)
    {
        WindowScene scene = new();
        ReadOnlySpan<byte> clash = which switch
        {
            "open" => "window.open.d"u8,
            "close" => "window.close.d"u8,
            _ => "window.toggle.d"u8,
        };
        scene.Ui.Register(new PanelDefinition("d.panel"u8, "none"u8, new ContentFactory().Create));
        int before = scene.Commands.Count;
        scene.Commands.Register(clash, s_noop, null);

        ArgumentException e = Assert.Throws<ArgumentException>(
            "window", () => scene.Windows.Register(new WindowDefinition(new WindowDefinition.CreateInfo
            {
                Name = "d"u8,
                Panel = "d.panel"u8,
            })));

        Assert.StartsWith(CommandClashMessage, e.Message);
        Assert.Equal(before + 1, scene.Commands.Count);
        ArgumentException fault = Assert.Throws<ArgumentException>("name", () => scene.Windows.IsOpen("d"u8));
        Assert.StartsWith(UnknownWindowMessage, fault.Message);

        scene.Commands.Unregister(clash);
        scene.Windows.Register(new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = "d"u8,
            Panel = "d.panel"u8,
        }));
        Assert.False(scene.Windows.IsOpen("d"u8));
        Assert.Equal(before + 3, scene.Commands.Count);
    }

    [Fact]
    public void AClickOnTheCloseButtonClosesTheWindow()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        MakeCloseVisible(scene);
        scene.Settle();
        WindowChrome chrome = scene.Windows.GetChrome("a"u8);
        Assert.True(chrome.Closable);
        Element content = chrome.Content!;

        scene.Click(ClosePoint(scene));

        Assert.False(scene.Windows.IsOpen("a"u8));
        Assert.False(scene.Windows.IsShown("a"u8));
        Assert.Null(chrome.Parent);
        Assert.Same(content, chrome.Content);
    }

    [Fact]
    public void AReplacedCloseRequestedKeepsTheWindowOpen()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        MakeCloseVisible(scene);
        scene.Settle();
        WindowChrome chrome = scene.Windows.GetChrome("a"u8);
        int asked = 0;
        chrome.CloseRequested = _ => asked++;

        scene.Click(ClosePoint(scene));

        Assert.Equal(1, asked);
        Assert.True(scene.Windows.IsOpen("a"u8));
        Assert.True(scene.Windows.IsShown("a"u8));
    }

    [Fact]
    public void AWindowWithClosableFalseStillClosesByCommand()
    {
        WindowScene scene = new();
        WindowChrome chrome = AddClosableFalse(scene);
        chrome.CloseButton.Inline.Width = 24;

        Assert.True(scene.Commands.Invoke("window.open.d"u8));
        scene.Settle();

        Assert.False(chrome.Closable);
        Assert.Equal(0f, chrome.CloseButton.Layout.Rect.Z);
        scene.Click(new float2(588f, 312f));
        Assert.True(scene.Windows.IsOpen("d"u8));

        Assert.True(scene.Commands.Invoke("window.close.d"u8));
        Assert.False(scene.Windows.IsOpen("d"u8));
        Assert.False(scene.Windows.IsShown("d"u8));
    }

    [Theory]
    [InlineData("open")]
    [InlineData("close")]
    [InlineData("toggle")]
    [InlineData("button")]
    [InlineData("command")]
    public void EachPathReportsOneCall(string path)
    {
        WindowScene scene = new();
        List<(WindowManager Manager, string Name, bool IsOpen)> log = Watch(scene);
        switch (path)
        {
            case "open":
                scene.Windows.Open("a"u8);
                break;
            case "close":
                scene.Windows.Open("a"u8);
                log.Clear();
                scene.Windows.Close("a"u8);
                break;
            case "toggle":
                scene.Windows.Toggle("a"u8);
                break;
            case "button":
                scene.Windows.Open("a"u8);
                MakeCloseVisible(scene);
                scene.Settle();
                log.Clear();
                scene.Click(ClosePoint(scene));
                break;
            default:
                scene.Commands.Invoke("window.open.a"u8);
                break;
        }

        Assert.Single(log);
        Assert.Same(scene.Windows, log[0].Manager);
        Assert.Equal("a", log[0].Name);
        Assert.Equal(path is "open" or "toggle" or "command", log[0].IsOpen);
    }

    [Fact]
    public void ANoChangeCallReportsNothing()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        List<(WindowManager Manager, string Name, bool IsOpen)> log = Watch(scene);

        scene.Windows.Open("a"u8);
        scene.Windows.Close("c"u8);
        scene.Click(WindowScene.OverContentOfA);

        Assert.Empty(log);
        Assert.Equal("ba", scene.LayerNames());
    }

    [Fact]
    public void AHandlerThatClosesTheReportedWindowRunsTheInnerCallFirst()
    {
        WindowScene scene = new();
        List<(WindowManager Manager, string Name, bool IsOpen)> log = [];
        scene.Windows.OpenChanged = (manager, name, isOpen) =>
        {
            log.Add((manager, Encoding.UTF8.GetString(name), isOpen));
            if (isOpen)
            {
                scene.Windows.Close(name);
            }
        };

        scene.Windows.Open("a"u8);

        Assert.Equal(2, log.Count);
        Assert.Equal(("a", true), (log[0].Name, log[0].IsOpen));
        Assert.Equal(("a", false), (log[1].Name, log[1].IsOpen));
        Assert.False(scene.Windows.IsOpen("a"u8));
        Assert.Null(scene.Windows.GetChrome("a"u8).Parent);
        Assert.Equal(1, scene.A.Calls);
    }

    [Fact]
    public void AHandlerThatOpensAnotherWindowPutsItInFront()
    {
        WindowScene scene = new();
        List<(WindowManager Manager, string Name, bool IsOpen)> log = [];
        scene.Windows.OpenChanged = (manager, name, isOpen) =>
        {
            log.Add((manager, Encoding.UTF8.GetString(name), isOpen));
            if (isOpen && name.SequenceEqual("a"u8))
            {
                scene.Windows.Open("b"u8);
            }
        };

        scene.Windows.Open("a"u8);

        Assert.Equal(2, log.Count);
        Assert.Equal(("a", true), (log[0].Name, log[0].IsOpen));
        Assert.Equal(("b", true), (log[1].Name, log[1].IsOpen));
        Assert.Equal("ab", scene.LayerNames());
        Assert.Equal(1, scene.B.Calls);
    }

    [Fact]
    public void AHandlerThatThrowsLeavesTheNewStateInPlace()
    {
        WindowScene scene = new();
        scene.Windows.OpenChanged = (_, name, _) =>
        {
            if (name.SequenceEqual("a"u8))
            {
                throw new ReportFailure();
            }
        };

        Assert.Throws<ReportFailure>(() => scene.Windows.Open("a"u8));
        Assert.True(scene.Windows.IsOpen("a"u8));
        Assert.True(scene.Windows.IsShown("a"u8));
        Assert.Equal("a", scene.LayerNames());

        Assert.Throws<ReportFailure>(() => scene.Windows.Close("a"u8));
        Assert.False(scene.Windows.IsOpen("a"u8));
        Assert.Null(scene.Windows.GetChrome("a"u8).Parent);
    }

    /// <summary>
    /// Pins the check rule of <see cref="WindowManager.Open(ReadOnlySpan{byte})"/>: an open of a window whose element
    /// the context holds as a root throws before a change, and the later open works.
    /// </summary>
    [Fact]
    public void AnOpenOfAWindowWhoseElementIsARootThrowsAndChangesNothing()
    {
        WindowScene scene = new();
        scene.Windows.Open("b"u8);
        Element layer = LayerOf(scene);
        List<(WindowManager Manager, string Name, bool IsOpen)> log = Watch(scene);
        WindowChrome chrome = scene.Windows.GetChrome("a"u8);
        scene.Context.AddRoot(chrome);

        InvalidOperationException e = Assert.Throws<InvalidOperationException>(() => scene.Windows.Open("a"u8));

        Assert.False(scene.Windows.IsOpen("a"u8));
        Assert.False(scene.Windows.IsShown("a"u8));
        Assert.Equal(ChromeIsRootMessage, e.Message);
        Assert.Empty(log);
        Assert.Equal("b", Names(layer));

        scene.Ui.SetMode("play"u8);
        scene.Settle();
        Assert.Equal("b", Names(layer));

        Assert.True(scene.Context.RemoveRoot(chrome));
        scene.Windows.Open("a"u8);

        Assert.True(scene.Windows.IsOpen("a"u8));
        Assert.True(scene.Windows.IsShown("a"u8));
        Assert.Equal("ba", Names(layer));
        Assert.Equal(1, scene.A.Calls);
        Assert.Same(scene.A.Last, chrome.Content);
    }

    [Fact]
    public void ACloseWithAFocusedFieldClearsFocusAndHoverOnTheNextUpdate()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        scene.Settle();
        TextField field = new(new TextField.CreateInfo { Capacity = 16 });
        field.Inline.Width = 60;
        field.Inline.Height = 20;
        scene.A.Last!.Children.Add(field);
        scene.Settle();
        Assert.True(scene.Context.SetFocus(field));
        float2 at = PointIn(field);
        scene.Push(UiEventType.PointerMove, at);
        scene.Settle();
        Assert.Same(field, scene.Context.FocusedElement);
        Assert.True((field.States & PseudoStates.Hover) != 0);

        scene.Windows.Close("a"u8);
        scene.Settle();

        Assert.Null(scene.Context.FocusedElement);
        Assert.Equal(PseudoStates.None, field.States & (PseudoStates.Focus | PseudoStates.Hover | PseudoStates.Active));
    }

    [Fact]
    public void ACloseDuringADragClearsActiveAndHoverOnTheNextUpdate()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        WindowChrome chrome = scene.Windows.GetChrome("a"u8);

        scene.Push(UiEventType.PointerDown, WindowScene.OverBarOfA);
        scene.Settle();
        Assert.Equal("ba", scene.LayerNames());
        Assert.True((chrome.TitleBar.States & PseudoStates.Active) != 0);

        scene.Windows.Close("a"u8);
        scene.Settle();

        Assert.Equal(
            PseudoStates.None,
            chrome.TitleBar.States & (PseudoStates.Active | PseudoStates.Hover | PseudoStates.Focus));
        Assert.Null(scene.Context.FocusedElement);
        Assert.Null(chrome.Parent);
        Assert.Equal("b", Names(LayerOf(scene)));
    }

    [Fact]
    public void ACloseFromABindingHandlerThrowsAndKeepsTheWindow()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        List<(WindowManager Manager, string Name, bool IsOpen)> log = Watch(scene);
        AddBinding(scene.Context, () => scene.Windows.Close("a"u8));

        InvalidOperationException e = Assert.Throws<InvalidOperationException>(scene.Settle);

        Assert.Equal(BindingMessage, e.Message);
        Assert.True(scene.Windows.IsOpen("a"u8));
        Assert.Equal("ab", scene.LayerNames());
        Assert.Empty(log);
    }

    [Fact]
    public void AToggleFromABindingHandlerThrowsAndKeepsTheState()
    {
        WindowScene scene = new();
        AddBinding(scene.Context, () => scene.Windows.Toggle("a"u8));

        InvalidOperationException e = Assert.Throws<InvalidOperationException>(scene.Settle);

        Assert.Equal(BindingMessage, e.Message);
        Assert.False(scene.Windows.IsOpen("a"u8));
        Assert.Equal(0, scene.A.Calls);
    }

    /// <summary>Adds a root whose binding handler runs code in the next update.</summary>
    /// <param name="context">The context.</param>
    /// <param name="inside">The code.</param>
    private static void AddBinding(UiContext context, Action inside)
    {
        Element root = new() { IsPickable = false };
        root.AddBinding(new FakeSource(), (_, _) => inside(), null);
        context.AddRoot(root);
    }

    /// <summary>A source with a new version 1, as the version of a store.</summary>
    private sealed class FakeSource : IBindingSource
    {
        /// <inheritdoc />
        public ulong Version { get; } = 1;
    }

    /// <summary>The exception of a report handler.</summary>
    private sealed class ReportFailure : Exception
    {
    }
}
