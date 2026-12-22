using System;
using Brutal.Localization;
using Brutal.Numerics;
using BrutalUi.Core;
using BrutalUi.Core.Tests;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The tests of <see cref="WindowManager"/>: the constructor, the register checks, the element of a window, the open,
/// the layer order, the raise on a press, the routing gate, and the guards.
/// </summary>
/// <remarks>Most tests use a <see cref="WindowScene"/>. It holds the places and the sizes of the windows.</remarks>
public sealed class WindowManagerTests
{
    /// <summary>The message of a call inside the mode diff.</summary>
    private const string ApplyingMessage = "A window manager must not change during the mode diff.";

    /// <summary>The message of a call from a binding handler.</summary>
    private const string BindingMessage =
        "A binding handler must not create a window manager and must not open, close, or toggle a window.";

    /// <summary>Creates a <see cref="UiManager"/> with no window manager and a viewport of 800 by 600.</summary>
    /// <returns>The manager.</returns>
    private static UiManager NewUi()
    {
        return NewUi(new float2(800f, 600f));
    }

    /// <summary>Creates a <see cref="UiManager"/> with no window manager and the given viewport.</summary>
    /// <param name="viewport">The size of the viewport. A <see cref="float.NaN"/> component means no limit.</param>
    /// <returns>The manager.</returns>
    private static UiManager NewUi(float2 viewport)
    {
        UiContext context = new(new UiContext.CreateInfo { Measurer = new RecordingRenderer() })
        {
            ViewportSize = viewport,
        };
        return new UiManager(new UiManager.CreateInfo
        {
            Context = context,
            Panels = new PanelContext
            {
                Commands = new CommandRegistry(),
                Events = new EventBus(),
                Services = new ServiceRegistry(),
            },
        });
    }

    /// <summary>Creates a definition with a name and a panel only.</summary>
    /// <param name="name">The name of the window.</param>
    /// <param name="panel">The name of the panel.</param>
    /// <returns>The definition.</returns>
    private static WindowDefinition NewWindow(ReadOnlySpan<byte> name, ReadOnlySpan<byte> panel)
    {
        return new WindowDefinition(new WindowDefinition.CreateInfo { Name = name, Panel = panel });
    }

    /// <summary>
    /// Registers a panel and a mode <c>bad</c> in the layout <c>wide</c>. The factory of the panel runs code inside the
    /// mode diff.
    /// </summary>
    /// <param name="ui">The manager. It must hold the layout <c>wide</c>.</param>
    /// <param name="inside">The code.</param>
    private static void AddModeWithFactory(UiManager ui, Action inside)
    {
        ContentFactory factory = new() { Inside = inside };
        ui.Register(new PanelDefinition("bad.panel"u8, "main"u8, factory.Create));
        ModePanel[] entries = [new ModePanel("main"u8, "bad.panel"u8)];
        ui.Register(new ModeDefinition("bad"u8, "wide"u8, entries));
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

    [Fact]
    public void ANullUiThrows()
    {
        ArgumentNullException e = Assert.Throws<ArgumentNullException>("info", () => new WindowManager(default));

        Assert.StartsWith("The Ui of the WindowManager.CreateInfo must not be null.", e.Message);
    }

    [Fact]
    public void ASecondManagerThrowsAndAddsNoRoot()
    {
        WindowScene scene = new();

        InvalidOperationException e = Assert.Throws<InvalidOperationException>(
            () => new WindowManager(new WindowManager.CreateInfo { Ui = scene.Ui }));

        Assert.Equal(
            "The UiManager already has a window manager. Create one WindowManager for each UiManager.", e.Message);
        Assert.Equal(1, scene.Context.Roots.Length);
    }

    [Fact]
    public void TheManagerAddsOneLayerThatIsNotPickable()
    {
        UiManager ui = NewUi();

        WindowManager windows = new(new WindowManager.CreateInfo { Ui = ui });

        Assert.Same(ui, windows.Ui);
        Assert.Equal(1, ui.Context.Roots.Length);
        Element layer = ui.Context.Roots[0];
        Assert.False(layer.IsPickable);
        Assert.True(layer.Classes.Contains(ClassName.Intern("window-layer")));
        ui.Context.Update(0f);
        Assert.Equal(800f, layer.Layout.Rect.Z);
        Assert.Equal(600f, layer.Layout.Rect.W);
    }

    /// <summary>
    /// Pins the viewport rule of the layer rule: an unlimited viewport is no supported config for windows. The layer
    /// takes no size, and each window shows at (0, 0). The call throws nothing.
    /// </summary>
    [Fact]
    public void AnUnlimitedViewportGivesNoLayerSizeAndPutsEachWindowAtTheOrigin()
    {
        UiManager ui = NewUi(new float2(float.NaN, float.NaN));
        WindowManager windows = new(new WindowManager.CreateInfo { Ui = ui });
        ui.Register(new PanelDefinition("a.panel"u8, "none"u8, new ContentFactory().Create));
        ui.Register(new PanelDefinition("b.panel"u8, "none"u8, new ContentFactory().Create));
        windows.Register(new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = "a"u8,
            Panel = "a.panel"u8,
            DefaultPosition = new float2(20f, 50f),
            DefaultSize = new float2(200f, 150f),
        }));
        windows.Register(new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = "b"u8,
            Panel = "b.panel"u8,
            DefaultPosition = new float2(60f, 80f),
            DefaultSize = new float2(200f, 150f),
        }));

        windows.Open("a"u8);
        windows.Open("b"u8);
        ui.Context.Update(0f);

        WindowChrome a = windows.GetChrome("a"u8);
        WindowChrome b = windows.GetChrome("b"u8);
        Element layer = a.Parent!;
        Assert.Same(layer, b.Parent);
        Assert.Equal(0f, layer.Layout.Rect.Z);
        Assert.Equal(0f, layer.Layout.Rect.W);
        Assert.Equal(0f, a.Layout.Rect.X);
        Assert.Equal(0f, a.Layout.Rect.Y);
        Assert.Equal(0f, b.Layout.Rect.X);
        Assert.Equal(0f, b.Layout.Rect.Y);
        Assert.True(windows.IsShown("a"u8));
        Assert.True(windows.IsShown("b"u8));
    }

    [Fact]
    public void ANullWindowThrows()
    {
        WindowScene scene = new();

        ArgumentNullException e = Assert.Throws<ArgumentNullException>(
            "window", () => scene.Windows.Register(null!));

        Assert.StartsWith("The window definition of Register must not be null.", e.Message);
    }

    [Fact]
    public void ARegisterInTheModeDiffThrows()
    {
        WindowScene scene = new();
        AddModeWithFactory(scene.Ui, () => scene.Windows.Register(NewWindow("d"u8, "a.panel"u8)));
        scene.Ui.SetMode("bad"u8);

        InvalidOperationException e = Assert.Throws<InvalidOperationException>(scene.Settle);

        Assert.Equal(ApplyingMessage, e.Message);
        Assert.Throws<ArgumentException>("name", () => scene.Windows.IsOpen("d"u8));
    }

    [Fact]
    public void ADuplicateNameThrows()
    {
        WindowScene scene = new();
        WindowChrome first = scene.Windows.GetChrome("a"u8);

        ArgumentException e = Assert.Throws<ArgumentException>(
            "window", () => scene.Windows.Register(NewWindow("a"u8, "b.panel"u8)));

        Assert.StartsWith("The manager already holds a window with this name.", e.Message);
        Assert.Same(first, scene.Windows.GetChrome("a"u8));
    }

    [Fact]
    public void AnUnknownPanelThrowsAndLeavesTheNameFree()
    {
        WindowScene scene = new();

        ArgumentException e = Assert.Throws<ArgumentException>(
            "window", () => scene.Windows.Register(NewWindow("d"u8, "d.panel"u8)));

        Assert.StartsWith("A window names a panel that the UiManager has not registered.", e.Message);
        Assert.Throws<ArgumentException>("name", () => scene.Windows.IsOpen("d"u8));
        scene.Ui.Register(new PanelDefinition("d.panel"u8, "none"u8, new ContentFactory().Create));
        scene.Windows.Register(NewWindow("d"u8, "d.panel"u8));
        Assert.False(scene.Windows.IsOpen("d"u8));
    }

    [Fact]
    public void TheChromeHoldsEachMemberOfTheDefinition()
    {
        WindowScene scene = new();
        scene.Ui.Register(new PanelDefinition("d.panel"u8, "none"u8, new ContentFactory().Create));

        scene.Windows.Register(new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = "d"u8,
            Panel = "d.panel"u8,
            Title = "Bag"u8,
            DefaultPosition = new float2(40f, 60f),
            DefaultSize = new float2(320f, 200f),
            MinimumSize = new float2(160f, 120f),
            Resizable = false,
            Closable = false,
        }));

        WindowChrome chrome = scene.Windows.GetChrome("d"u8);
        Assert.Equal("d", chrome.Name);
        Assert.True(chrome.Title.SequenceEqual("Bag"u8));
        Assert.Null(chrome.LocalizedTitle);
        Assert.Equal(40f, chrome.Position.X);
        Assert.Equal(60f, chrome.Position.Y);
        Assert.Equal(320f, chrome.Size.X);
        Assert.Equal(200f, chrome.Size.Y);
        Assert.Equal(160f, chrome.MinimumSize.X);
        Assert.Equal(120f, chrome.MinimumSize.Y);
        Assert.False(chrome.Resizable);
        Assert.False(chrome.Closable);
    }

    [Fact]
    public void TheChromeHoldsALocalizedTitleAndTheDefaults()
    {
        WindowScene scene = new();
        LString title = new("windows.window-manager.bag", "Bag");
        scene.Ui.Register(new PanelDefinition("d.panel"u8, "none"u8, new ContentFactory().Create));

        scene.Windows.Register(new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = "d"u8,
            Panel = "d.panel"u8,
            LocalizedTitle = title,
        }));

        WindowChrome chrome = scene.Windows.GetChrome("d"u8);
        Assert.Same(title, chrome.LocalizedTitle);
        Assert.Equal(0f, chrome.Size.X);
        Assert.Equal(0f, chrome.Size.Y);
        Assert.True(chrome.Resizable);
        Assert.True(chrome.Closable);
    }

    [Fact]
    public void ARegisteredWindowIsClosed()
    {
        WindowScene scene = new();
        WindowChrome chrome = scene.Windows.GetChrome("a"u8);

        Assert.False(scene.Windows.IsOpen("a"u8));
        Assert.False(scene.Windows.IsShown("a"u8));
        Assert.Null(chrome.Parent);
        Assert.Null(chrome.Content);
        Assert.Equal(0, scene.A.Calls);
    }

    [Fact]
    public void AnOpenShowsTheWindowWithItsContent()
    {
        WindowScene scene = new();

        scene.Windows.Open("a"u8);
        scene.Settle();

        WindowChrome chrome = scene.Windows.GetChrome("a"u8);
        Assert.True(scene.Windows.IsOpen("a"u8));
        Assert.True(scene.Windows.IsShown("a"u8));
        Assert.NotNull(scene.A.Last);
        Assert.Same(scene.A.Last, chrome.Content);
        Assert.Equal(50f, chrome.Layout.Rect.X);
        Assert.Equal(50f, chrome.Layout.Rect.Y);
        Assert.Equal(200f, chrome.Layout.Rect.Z);
        Assert.Equal(150f, chrome.Layout.Rect.W);
    }

    [Fact]
    public void TwoOpensRunTheFactoryOneTime()
    {
        WindowScene scene = new();

        scene.Windows.Open("a"u8);
        scene.Windows.Open("a"u8);

        Assert.Equal(1, scene.A.Calls);
        Assert.Equal("a", scene.LayerNames());
    }

    [Fact]
    public void AnUnknownNameThrowsOnEachMember()
    {
        WindowManager windows = new WindowScene().Windows;

        ArgumentException e = Assert.Throws<ArgumentException>("name", () => windows.Open("x"u8));
        Assert.StartsWith("No registered window holds the name.", e.Message);
        Assert.Throws<ArgumentException>("name", () => windows.IsOpen("x"u8));
        Assert.Throws<ArgumentException>("name", () => windows.IsShown("x"u8));
        Assert.Throws<ArgumentException>("name", () => windows.GetChrome("x"u8));
        Assert.Throws<ArgumentException>("name", () => windows.Open(default));
    }

    [Fact]
    public void AnOpenPastTheFirstArraySizeKeepsTheOrder()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        scene.Windows.Open("b"u8);
        for (int i = 0; i < 6; i++)
        {
            byte[] panel = [(byte)('p'), (byte)('0' + i)];
            byte[] name = [(byte)('0' + i)];
            scene.Ui.Register(new PanelDefinition(panel, "none"u8, new ContentFactory().Create));
            scene.Windows.Register(NewWindow(name, panel));
            scene.Windows.Open(name);
        }

        scene.Windows.Open("a"u8);

        Assert.Equal("b012345a", scene.LayerNames());
    }

    [Fact]
    public void TheLayerStaysAboveTheLayoutOfEachMode()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        Element layer = scene.Windows.GetChrome("a"u8).Parent!;

        scene.Ui.SetMode("play"u8);
        scene.Settle();
        AssertRoots(scene.Context, scene.WideRoot, layer);

        scene.Ui.SetMode("map"u8);
        scene.Settle();
        AssertRoots(scene.Context, scene.TallRoot, layer);

        scene.Ui.SetMode("play"u8);
        scene.Settle();
        AssertRoots(scene.Context, scene.WideRoot, layer);
    }

    [Fact]
    public void ARootOfTheGameAboveTheLayerStaysAbove()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        Element layer = scene.Windows.GetChrome("a"u8).Parent!;
        Element top = new() { IsPickable = false };
        scene.Context.AddRoot(top);

        scene.Ui.SetMode("play"u8);
        scene.Settle();
        AssertRoots(scene.Context, scene.WideRoot, layer, top);

        scene.Ui.SetMode("map"u8);
        scene.Settle();
        AssertRoots(scene.Context, scene.TallRoot, layer, top);
    }

    [Fact]
    public void ALayoutStaysAtTheEndWhenTheGameRemovedTheLayer()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        scene.Context.RemoveRoot(scene.Windows.GetChrome("a"u8).Parent!);
        Element top = new() { IsPickable = false };
        scene.Context.AddRoot(top);

        scene.Ui.SetMode("play"u8);
        scene.Settle();

        AssertRoots(scene.Context, top, scene.WideRoot);
    }

    [Fact]
    public void ALayoutSwapMarksNoWindow()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        WindowChrome chrome = scene.Windows.GetChrome("a"u8);
        Element layer = chrome.Parent!;

        scene.Ui.SetMode("map"u8);
        scene.Context.OnBeforeUpdate!(0f);

        AssertRoots(scene.Context, scene.TallRoot, layer);
        Assert.Equal(DirtyFlags.None, chrome.Dirty);
        Assert.Equal(DirtyFlags.None, layer.Dirty);
        Assert.True((scene.TallRoot.Dirty & DirtyFlags.Style) != 0);
    }

    [Theory]
    [InlineData("bar", PointerButton.Left)]
    [InlineData("bar", PointerButton.Right)]
    [InlineData("content", PointerButton.Left)]
    [InlineData("content", PointerButton.Right)]
    [InlineData("grip", PointerButton.Left)]
    public void APressOnAWindowBringsItToTheFront(string part, PointerButton button)
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        Assert.Equal("ab", scene.LayerNames());

        scene.Click(PointOf(part), button);

        Assert.Equal("ba", scene.LayerNames());
        Assert.True(scene.Windows.IsShown("b"u8));
    }

    [Fact]
    public void APressOnTheFrontWindowKeepsTheOrder()
    {
        WindowScene scene = new();
        scene.OpenAAndB();

        scene.Click(new float2(300f, 200f));

        Assert.Equal("ab", scene.LayerNames());
    }

    [Fact]
    public void APressOnTheMiddleWindowKeepsTheOrderOfTheOthers()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        scene.Windows.Open("c"u8);
        scene.Settle();

        // The point is on the bar of b, above c and right of a.
        scene.Click(new float2(320f, 112f));

        Assert.Equal("acb", scene.LayerNames());
    }

    [Fact]
    public void APressStillReachesTheContent()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        int presses = 0;
        scene.A.Last!.OnPointerDown = (ref PointerEvent _) => presses++;

        scene.Click(WindowScene.OverContentOfA);

        Assert.Equal(1, presses);
        Assert.Equal("ba", scene.LayerNames());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AHandlerThatStopsThePressDoesNotStopTheRaise(bool inCapture)
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        int stops = 0;
        UiEventHandler<PointerEvent> stop = (ref PointerEvent e) =>
        {
            stops++;
            e.Header.StopPropagation();
        };
        if (inCapture)
        {
            scene.Windows.GetChrome("a"u8).OnPointerDownCapture = stop;
        }
        else
        {
            scene.A.Last!.OnPointerDown = stop;
        }

        scene.Click(WindowScene.OverContentOfA);

        Assert.Equal(1, stops);
        Assert.Equal("ba", scene.LayerNames());
    }

    [Fact]
    public void ADragStartsWithTheRaisingPress()
    {
        WindowScene scene = new();
        scene.OpenAAndB();

        scene.Push(UiEventType.PointerDown, WindowScene.OverBarOfA);
        scene.Settle();
        Assert.Equal("ba", scene.LayerNames());
        scene.Push(UiEventType.PointerMove, WindowScene.OverBarOfA + new float2(30f, 40f));
        scene.Settle();
        scene.Push(UiEventType.PointerUp, WindowScene.OverBarOfA + new float2(30f, 40f));
        scene.Settle();

        WindowChrome chrome = scene.Windows.GetChrome("a"u8);
        Assert.Equal(80f, chrome.Position.X);
        Assert.Equal(90f, chrome.Position.Y);
        Assert.Equal("ba", scene.LayerNames());
    }

    [Fact]
    public void AnOpenOfAnOpenWindowBringsItToTheFront()
    {
        WindowScene scene = new();
        scene.OpenAAndB();

        scene.Windows.Open("a"u8);

        Assert.Equal("ba", scene.LayerNames());
        Assert.Equal(DirtyFlags.None, scene.Windows.GetChrome("a"u8).Dirty & DirtyFlags.Style);
        Assert.Equal(1, scene.A.Calls);
    }

    [Fact]
    public void ThePointerOverAWindowIsOverTheUi()
    {
        WindowScene scene = new();
        scene.OpenAAndB();

        scene.Push(UiEventType.PointerMove, WindowScene.OverContentOfA);
        scene.Settle();
        Assert.True(scene.Context.RoutingGate.PointerOverUi);

        scene.Push(UiEventType.PointerMove, WindowScene.OverNothing);
        scene.Settle();
        Assert.False(scene.Context.RoutingGate.PointerOverUi);
    }

    [Fact]
    public void TheEmptyLayerPassesAPressToAPanelButton()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        int clicks = 0;
        scene.PlayButton.Clicked = _ => clicks++;

        scene.Click(WindowScene.OverPanelButton);

        Assert.Equal(1, clicks);
        Assert.Equal("ab", scene.LayerNames());
    }

    [Fact]
    public void TheEmptyLayerPassesAPressToTheGame()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        int presses = 0;
        scene.Context.OnUnhandledInput = (type, _, _, _) => presses += type == UiEventType.PointerDown ? 1 : 0;

        scene.Click(WindowScene.OverNothing);
        Assert.Equal(1, presses);

        scene.Click(WindowScene.OverContentOfA);
        Assert.Equal(1, presses);
    }

    [Fact]
    public void AnOpenFromABindingHandlerThrows()
    {
        WindowScene scene = new();
        AddBinding(scene.Context, () => scene.Windows.Open("a"u8));

        InvalidOperationException e = Assert.Throws<InvalidOperationException>(scene.Settle);

        Assert.Equal(BindingMessage, e.Message);
        Assert.False(scene.Windows.IsOpen("a"u8));
        Assert.Equal(0, scene.A.Calls);
    }

    [Fact]
    public void AnOpenOfAnOpenWindowFromABindingHandlerThrows()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        AddBinding(scene.Context, () => scene.Windows.Open("a"u8));

        Assert.Throws<InvalidOperationException>(scene.Settle);

        Assert.Equal("ab", scene.LayerNames());
    }

    [Fact]
    public void AManagerFromABindingHandlerThrows()
    {
        UiManager ui = NewUi();
        AddBinding(ui.Context, () => _ = new WindowManager(new WindowManager.CreateInfo { Ui = ui }));

        InvalidOperationException e = Assert.Throws<InvalidOperationException>(() => ui.Context.Update(0f));

        Assert.Equal(BindingMessage, e.Message);
        Assert.Equal(1, ui.Context.Roots.Length);
        _ = new WindowManager(new WindowManager.CreateInfo { Ui = ui });
        Assert.Equal(2, ui.Context.Roots.Length);
    }

    [Fact]
    public void ARegisterFromABindingHandlerIsValid()
    {
        WindowScene scene = new();
        scene.Ui.Register(new PanelDefinition("d.panel"u8, "none"u8, new ContentFactory().Create));
        AddBinding(scene.Context, () => scene.Windows.Register(NewWindow("d"u8, "d.panel"u8)));

        scene.Settle();

        Assert.False(scene.Windows.IsOpen("d"u8));
    }

    [Fact]
    public void AnOpenInTheModeDiffThrowsAndTheTargetStays()
    {
        WindowScene scene = new();
        bool open = true;
        AddModeWithFactory(scene.Ui, () =>
        {
            if (open)
            {
                scene.Windows.Open("a"u8);
            }
        });
        scene.Ui.SetMode("bad"u8);

        InvalidOperationException e = Assert.Throws<InvalidOperationException>(scene.Settle);

        Assert.Equal(ApplyingMessage, e.Message);
        Assert.False(scene.Windows.IsOpen("a"u8));
        Assert.NotNull(scene.Ui.TargetMode);

        open = false;
        scene.Settle();
        Assert.True(scene.Ui.CurrentMode!.Name.SequenceEqual("bad"u8));
        Assert.Null(scene.Ui.TargetMode);
    }

    [Fact]
    public void AFactoryThatThrowsLeavesTheWindowClosed()
    {
        WindowScene scene = new();
        scene.A.Inside = () => throw new FactoryFailure();

        Assert.Throws<FactoryFailure>(() => scene.Windows.Open("a"u8));

        Assert.False(scene.Windows.IsOpen("a"u8));
        Assert.False(scene.Windows.IsShown("a"u8));
        Assert.Null(scene.Windows.GetChrome("a"u8).Content);

        scene.A.Inside = null;
        scene.Windows.Open("a"u8);
        Assert.Equal(2, scene.A.Calls);
        Assert.Equal("a", scene.LayerNames());
    }

    [Fact]
    public void AContentRootThatIsARootLeavesTheWindowClosed()
    {
        WindowScene scene = new();
        Element content = new();
        scene.Context.AddRoot(content);
        scene.Ui.Register(new PanelDefinition("d.panel"u8, "none"u8, _ => content));
        scene.Windows.Register(NewWindow("d"u8, "d.panel"u8));

        Assert.Throws<InvalidOperationException>(() => scene.Windows.Open("d"u8));

        Assert.False(scene.Windows.IsOpen("d"u8));
        Assert.Null(scene.Windows.GetChrome("d"u8).Content);
    }

    [Fact]
    public void AFactoryThatOpensAnotherWindowGoesInFront()
    {
        WindowScene scene = new();
        scene.A.Inside = () => scene.Windows.Open("b"u8);

        scene.Windows.Open("a"u8);

        Assert.True(scene.Windows.IsOpen("b"u8));
        Assert.Equal("ba", scene.LayerNames());

        scene.Windows.Open("b"u8);
        Assert.Equal("ab", scene.LayerNames());
    }

    [Fact]
    public void AnOpenKeepsTheFocus()
    {
        WindowScene scene = new();
        scene.Ui.SetMode("play"u8);
        scene.Settle();
        Assert.True(scene.Context.SetFocus(scene.PlayButton));

        scene.Windows.Open("a"u8);
        Assert.Same(scene.PlayButton, scene.Context.FocusedElement);
        scene.Settle();

        Assert.Same(scene.PlayButton, scene.Context.FocusedElement);
    }

    [Fact]
    public void ARaiseAllocatesNothingAfterWarmUp()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        for (int i = 0; i < 4; i++)
        {
            scene.Click(WindowScene.OverContentOfA);
            scene.Windows.Open("b"u8);
        }

        AllocationGate.ReleaseAllocationContext();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 50; i++)
        {
            scene.Click(WindowScene.OverContentOfA);
            scene.Windows.Open("b"u8);
        }

        long after = GC.GetAllocatedBytesForCurrentThread();
        Assert.Equal(0L, after - before);
        Assert.Equal("ab", scene.LayerNames());
    }

    /// <summary>Gives a point on a part of the window <c>a</c>.</summary>
    /// <param name="part">The part: <c>bar</c>, <c>content</c>, or <c>grip</c>.</param>
    /// <returns>The point.</returns>
    private static float2 PointOf(string part)
    {
        return part switch
        {
            "bar" => WindowScene.OverBarOfA,
            "content" => WindowScene.OverContentOfA,
            "grip" => WindowScene.OverGripOfA,
            _ => throw new ArgumentOutOfRangeException(nameof(part), part, "The part has no point."),
        };
    }

    /// <summary>Asserts the roots of a context, in the draw order.</summary>
    /// <param name="context">The context.</param>
    /// <param name="expected">The expected roots.</param>
    private static void AssertRoots(UiContext context, params Element[] expected)
    {
        Assert.Equal(expected.Length, context.Roots.Length);
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Same(expected[i], context.Roots[i]);
        }
    }

    /// <summary>A source with a new version 1, as the version of a store.</summary>
    private sealed class FakeSource : IBindingSource
    {
        /// <inheritdoc />
        public ulong Version { get; } = 1;
    }

    /// <summary>The exception of a content factory.</summary>
    private sealed class FactoryFailure : Exception
    {
    }
}
