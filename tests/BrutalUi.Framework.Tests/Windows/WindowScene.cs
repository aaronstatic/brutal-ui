using System;
using Brutal.Numerics;
using BrutalUi.Core;
using BrutalUi.Core.Tests;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The shared scene of the window manager tests: a context of 800 by 600, two layouts, three modes, and three windows
/// that overlap.
/// </summary>
/// <remarks>
/// <para>
/// The layouts <c>wide</c> and <c>tall</c> have one slot <c>main</c> each and a root of 800 by 600 that is not pickable.
/// The modes <c>play</c> and <c>menu</c> use <c>wide</c>, and <c>map</c> uses <c>tall</c>. Each mode holds its own panel
/// of 800 by 40 with one button of 100 by 30 at (0, 0). The area below the panel holds no element of a panel.
/// </para>
/// <para>
/// The windows <c>a</c>, <c>b</c>, and <c>c</c> are 200 by 150 at (50, 50), (150, 100), and (250, 150). Each title bar
/// is 24 pixels high, and each window has its own content panel. Each window starts closed, and no mode is set.
/// </para>
/// <para>
/// The constructor registers no modal window, so each order test of the plain stack keeps its child count.
/// <see cref="AddModal"/> registers a modal window on request.
/// </para>
/// </remarks>
internal sealed class WindowScene
{
    /// <summary>A point on the title bar of <c>a</c>, right of the close button and outside <c>b</c>.</summary>
    public static readonly float2 OverBarOfA = new(220f, 62f);

    /// <summary>A point on the content of <c>a</c>, outside <c>b</c>.</summary>
    public static readonly float2 OverContentOfA = new(80f, 120f);

    /// <summary>A point on the left grip of <c>a</c>.</summary>
    public static readonly float2 OverGripOfA = new(50f, 120f);

    /// <summary>A point on the button of the mode panel.</summary>
    public static readonly float2 OverPanelButton = new(10f, 10f);

    /// <summary>A point with no window and no panel.</summary>
    public static readonly float2 OverNothing = new(600f, 500f);

    /// <summary>Creates the scene and registers each layout, panel, mode, and window. No window holds a mode list.</summary>
    public WindowScene()
        : this(false)
    {
    }

    /// <summary>
    /// Creates the scene, with one mode list on window <c>b</c> when asked. The twenty-sixth allocation gate needs a
    /// fixture window that the mode step hides in <c>map</c>. The default scene keeps all three windows unlisted.
    /// </summary>
    /// <param name="bInPlay"><see langword="true"/> registers window <c>b</c> with the mode list <c>play</c>.</param>
    internal WindowScene(bool bInPlay)
    {
        Context = new UiContext(new UiContext.CreateInfo { Measurer = new RecordingRenderer() })
        {
            ViewportSize = new float2(800f, 600f),
        };
        Commands = new CommandRegistry();
        Ui = new UiManager(new UiManager.CreateInfo
        {
            Context = Context,
            Panels = new PanelContext
            {
                Commands = Commands,
                Events = new EventBus(),
                Services = new ServiceRegistry(),
            },
        });

        WideRoot = NewLayoutRoot();
        TallRoot = NewLayoutRoot();
        Ui.Register(new LayoutDefinition("wide"u8, _ => WideRoot));
        Ui.Register(new LayoutDefinition("tall"u8, _ => TallRoot));
        PlayButton = AddMode("play"u8, "wide"u8, "play.panel"u8);
        AddMode("menu"u8, "wide"u8, "menu.panel"u8);
        AddMode("map"u8, "tall"u8, "map.panel"u8);

        Windows = new WindowManager(new WindowManager.CreateInfo { Ui = Ui });
        A = AddWindow("a"u8, "a.panel"u8, new float2(50f, 50f));
        WindowMode[]? bModes = bInPlay ? [new WindowMode("play"u8)] : null;
        B = AddWindow("b"u8, "b.panel"u8, new float2(150f, 100f), bModes);
        C = AddWindow("c"u8, "c.panel"u8, new float2(250f, 150f));
    }

    /// <summary>Gets the context.</summary>
    public UiContext Context { get; }

    /// <summary>Gets the command registry of the panel context.</summary>
    public CommandRegistry Commands { get; }

    /// <summary>Gets the manager of the panels and the modes.</summary>
    public UiManager Ui { get; }

    /// <summary>Gets the window manager.</summary>
    public WindowManager Windows { get; }

    /// <summary>Gets the root of the layout <c>wide</c>.</summary>
    public Element WideRoot { get; }

    /// <summary>Gets the root of the layout <c>tall</c>.</summary>
    public Element TallRoot { get; }

    /// <summary>Gets the button of the panel of the mode <c>play</c>.</summary>
    public Button PlayButton { get; }

    /// <summary>Gets the content factory of the window <c>a</c>.</summary>
    public ContentFactory A { get; }

    /// <summary>Gets the content factory of the window <c>b</c>.</summary>
    public ContentFactory B { get; }

    /// <summary>Gets the content factory of the window <c>c</c>.</summary>
    public ContentFactory C { get; }

    /// <summary>Applies the mode <c>play</c>, opens <c>a</c> and then <c>b</c>, and runs one update.</summary>
    public void OpenAAndB()
    {
        Ui.SetMode("play"u8);
        Windows.Open("a"u8);
        Windows.Open("b"u8);
        Settle();
    }

    /// <summary>Runs one update with no time.</summary>
    public void Settle()
    {
        Context.Update(0f);
    }

    /// <summary>Presses and releases a button at a point, and runs one update.</summary>
    /// <param name="position">The point.</param>
    /// <param name="button">The button.</param>
    public void Click(float2 position, PointerButton button = PointerButton.Left)
    {
        Push(UiEventType.PointerDown, position, button);
        Push(UiEventType.PointerUp, position, button);
        Settle();
    }

    /// <summary>Pushes one pointer event with no target and runs no update.</summary>
    /// <param name="type">The type of the event.</param>
    /// <param name="position">The point.</param>
    /// <param name="button">The button.</param>
    public void Push(UiEventType type, float2 position, PointerButton button = PointerButton.Left)
    {
        PointerEvent e = new()
        {
            Header = new UiEventHeader(type, 0d, null),
            Position = position,
            Button = button,
            Modifiers = UiModifiers.None,
        };
        Context.PushEvent(in e);
    }

    /// <summary>Gives the names of the children of the window layer. The window <c>a</c> must be in the layer.</summary>
    /// <returns>The names with no separator, the front window last.</returns>
    public string LayerNames()
    {
        Element layer = Windows.GetChrome("a"u8).Parent
            ?? throw new InvalidOperationException("The window a is not in the layer.");
        string names = string.Empty;
        foreach (Element child in layer.Children)
        {
            names += child.Name;
        }

        return names;
    }

    /// <summary>
    /// Registers a content panel and a modal window of 200 by 150 with a title bar of 24 pixels. The window starts
    /// closed.
    /// </summary>
    /// <remarks>
    /// The content root holds two buttons of 60 by 20, which the factory gives as <see cref="ContentFactory.First"/>
    /// and <see cref="ContentFactory.Second"/>. The close button has an inline width of 24. The scene with no sheet
    /// measures a text at a width of 0, so the inline width is what lets a pointer hit the button.
    /// </remarks>
    /// <param name="name">The UTF-8 name of the window.</param>
    /// <param name="panel">The UTF-8 name of the content panel.</param>
    /// <param name="position">The position of the window.</param>
    /// <param name="modes">The modes that the window opens in, or <see langword="null"/> for no list.</param>
    /// <param name="closable"><see langword="false"/> hides the close button.</param>
    /// <returns>The content factory.</returns>
    public ContentFactory AddModal(
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> panel,
        float2 position,
        WindowMode[]? modes = null,
        bool closable = true)
    {
        ContentFactory factory = new() { ModalContent = true };
        Ui.Register(new PanelDefinition(panel, "none"u8, factory.Create));
        Windows.Register(new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = name,
            Panel = panel,
            DefaultPosition = position,
            DefaultSize = new float2(200f, 150f),
            Modes = modes,
            Modal = true,
            Closable = closable,
        }));
        WindowChrome chrome = Windows.GetChrome(name);
        chrome.TitleBar.Inline.Height = 24;
        chrome.CloseButton.Inline.Width = 24;
        return factory;
    }

    /// <summary>Creates a layout root of 800 by 600 with the slot <c>main</c>.</summary>
    /// <returns>The root.</returns>
    private static Element NewLayoutRoot()
    {
        Element root = new() { IsPickable = false };
        root.Inline.Width = 800;
        root.Inline.Height = 600;
        root.Inline.FlexDirection = FlexDirection.Column;
        root.Children.Add(new SlotContainer("main"u8));
        return root;
    }

    /// <summary>Registers a panel of 800 by 40 with one button, and a mode that holds it.</summary>
    /// <param name="mode">The name of the mode.</param>
    /// <param name="layout">The name of the layout.</param>
    /// <param name="panel">The name of the panel.</param>
    /// <returns>The button.</returns>
    private Button AddMode(ReadOnlySpan<byte> mode, ReadOnlySpan<byte> layout, ReadOnlySpan<byte> panel)
    {
        Button button = new(new Button.CreateInfo { Text = "Go" });
        button.Inline.Width = 100;
        button.Inline.Height = 30;
        Element root = new();
        root.Inline.Width = 800;
        root.Inline.Height = 40;
        root.Inline.FlexDirection = FlexDirection.Row;
        root.Children.Add(button);
        Ui.Register(new PanelDefinition(panel, "main"u8, _ => root));
        ModePanel[] entries = [new ModePanel("main"u8, panel)];
        Ui.Register(new ModeDefinition(mode, layout, entries));
        return button;
    }

    /// <summary>Registers a content panel and a window of 200 by 150 with a title bar of 24 pixels.</summary>
    /// <param name="name">The name of the window.</param>
    /// <param name="panel">The name of the content panel.</param>
    /// <param name="position">The position of the window.</param>
    /// <param name="modes">The modes that the window opens in, or <see langword="null"/> for no list.</param>
    /// <returns>The content factory.</returns>
    private ContentFactory AddWindow(ReadOnlySpan<byte> name, ReadOnlySpan<byte> panel, float2 position, WindowMode[]? modes = null)
    {
        ContentFactory factory = new();
        Ui.Register(new PanelDefinition(panel, "none"u8, factory.Create));
        Windows.Register(new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = name,
            Panel = panel,
            DefaultPosition = position,
            DefaultSize = new float2(200f, 150f),
            Modes = modes,
        }));
        Windows.GetChrome(name).TitleBar.Inline.Height = 24;
        return factory;
    }
}

/// <summary>
/// The counted factory of a content panel. Each call creates a root of 180 by 100. With
/// <see cref="ModalContent"/>, the root holds two buttons of 60 by 20.
/// </summary>
internal sealed class ContentFactory
{
    /// <summary>Gets the count of calls.</summary>
    public int Calls { get; private set; }

    /// <summary>Gets the root of the last call, or <see langword="null"/> before the first finished call.</summary>
    public Element? Last { get; private set; }

    /// <summary>Gets or sets the code that runs inside each call, before the root exists. It can throw.</summary>
    public Action? Inside { get; set; }

    /// <summary>Gets or sets whether each root holds the two buttons.</summary>
    public bool ModalContent { get; set; }

    /// <summary>Gets the first button of the last root, or <see langword="null"/> when that root holds none.</summary>
    public Button? First { get; private set; }

    /// <summary>Gets the second button of the last root, or <see langword="null"/> when that root holds none.</summary>
    public Button? Second { get; private set; }

    /// <summary>Creates the root.</summary>
    /// <param name="context">The context of the controller. The factory reads nothing from it.</param>
    /// <returns>A new element.</returns>
    public Element Create(PanelContext context)
    {
        Calls++;
        Inside?.Invoke();
        Element root = new() { Name = "content" };
        root.Inline.Width = 180;
        root.Inline.Height = 100;
        First = null;
        Second = null;
        if (ModalContent)
        {
            Button first = NewButton("First");
            Button second = NewButton("Second");
            root.Children.Add(first);
            root.Children.Add(second);
            First = first;
            Second = second;
        }

        Last = root;
        return root;
    }

    /// <summary>Creates one button of 60 by 20 with a text and no command.</summary>
    /// <param name="text">The text of the button.</param>
    /// <returns>The button.</returns>
    private static Button NewButton(string text)
    {
        Button button = new(new Button.CreateInfo { Text = text });
        button.Inline.Width = 60;
        button.Inline.Height = 20;
        return button;
    }
}
