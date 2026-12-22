using Brutal.Numerics;

namespace BrutalUi.Core.Tests;

/// <summary>
/// The shared test tree of the window tests: a root that fills the viewport and holds one
/// <see cref="WindowChrome"/>, or a window that is a root. The tree is the example of "The Clamp" in the plan.
/// </summary>
/// <remarks>
/// <para>
/// The sizes come from <see cref="Element.Inline"/>, because Phase 1 gives the parts no sheet. The window is
/// 300 x 200. The title bar is a row of 24. The title label has <c>FlexGrow = 1</c>, so it fills the bar and pushes
/// the close button to the end. The close button is 24 x 24. The content area has <c>FlexGrow = 1</c>, so it fills
/// the rest of the window. The layout gives these viewport rects after <see cref="Settle"/>, with the window at
/// (100, 100): the window (100, 100, 300, 200), the bar (100, 100, 300, 24), the title (100, 100, 276, 24), the
/// close button (376, 100, 24, 24), and the content area (100, 124, 300, 176).
/// </para>
/// <para>
/// The root fills the viewport and is not pickable, so a press outside the window hits nothing. A press on the
/// title hits the bar, because the title label is not pickable. The static points name these areas for a window at
/// (100, 100).
/// </para>
/// <para>
/// A window that is a root stands alone: <see cref="Root"/> is <see langword="null"/> and the context adds the
/// window. The root pass of the engine adds the root's offsets, so that window shows at the same rects. The drag
/// moves the stored position by the pointer distance in both cases.
/// </para>
/// <para>
/// The tree interns no class. The parts carry the classes that the <see cref="WindowChrome"/> constructor interns.
/// Use the factories of <see cref="PointerTree"/> for the events.
/// </para>
/// </remarks>
internal sealed class WindowTree
{
    /// <summary>The start position of the example window: (100, 100).</summary>
    public static readonly float2 StartPosition = new(100f, 100f);

    /// <summary>A point inside the title bar and inside the title label at the start position.</summary>
    public static readonly float2 OverBar = new(150f, 110f);

    /// <summary>The move target of a bar drag: <see cref="OverBar"/> plus (30, 30).</summary>
    public static readonly float2 MoveTo = new(180f, 140f);

    /// <summary>A point inside the close button at the start position.</summary>
    public static readonly float2 OverClose = new(388f, 112f);

    /// <summary>A point inside the content area at the start position.</summary>
    public static readonly float2 OverContent = new(250f, 200f);

    /// <summary>A point inside the viewport and outside the window.</summary>
    public static readonly float2 OverNothing = new(600f, 500f);

    /// <summary>Creates the example tree: the window at (100, 100) in a root that fills the 800 x 600 viewport.</summary>
    public WindowTree()
        : this(false)
    {
    }

    /// <summary>Creates the example tree with the default create-info and a window at (100, 100).</summary>
    /// <param name="windowIsRoot"><see langword="true"/> to add the window to the context as a root.</param>
    public WindowTree(bool windowIsRoot)
        : this(new WindowChrome.CreateInfo { Position = StartPosition }, windowIsRoot)
    {
    }

    /// <summary>Creates the tree with the given create-info in a root that fills the 800 x 600 viewport.</summary>
    /// <param name="info">The create-info of the window.</param>
    public WindowTree(in WindowChrome.CreateInfo info)
        : this(info, new float2(800f, 600f), false)
    {
    }

    /// <summary>Creates the tree with the given create-info and viewport of 800 x 600.</summary>
    /// <param name="info">The create-info of the window.</param>
    /// <param name="windowIsRoot"><see langword="true"/> to add the window to the context as a root.</param>
    public WindowTree(in WindowChrome.CreateInfo info, bool windowIsRoot)
        : this(info, new float2(800f, 600f), windowIsRoot)
    {
    }

    /// <summary>Creates the tree and adds its root to a new context.</summary>
    /// <param name="info">The create-info of the window.</param>
    /// <param name="viewportSize">The viewport size in pixels.</param>
    /// <param name="windowIsRoot"><see langword="true"/> to add the window to the context as a root.</param>
    public WindowTree(in WindowChrome.CreateInfo info, float2 viewportSize, bool windowIsRoot)
    {
        Context = new UiContext(new UiContext.CreateInfo { Measurer = new RecordingRenderer() })
        {
            ViewportSize = viewportSize,
        };

        Window = new WindowChrome(info) { Name = "window" };
        Window.Inline.Width = 300;
        Window.Inline.Height = 200;

        Window.TitleBar.Inline.Height = 24;

        Window.TitleLabel.Inline.FlexGrow = 1;

        Window.CloseButton.Inline.Width = 24;
        Window.CloseButton.Inline.Height = 24;

        Window.ContentArea.Inline.FlexGrow = 1;

        if (windowIsRoot)
        {
            Context.AddRoot(Window);
            return;
        }

        Root = new Element { Name = "root" };
        Root.Inline.Width = viewportSize.X;
        Root.Inline.Height = viewportSize.Y;
        Root.IsPickable = false;
        Root.Children.Add(Window);
        Context.AddRoot(Root);
    }

    /// <summary>Gets the context. Its measurer is a <see cref="RecordingRenderer"/>.</summary>
    public UiContext Context { get; }

    /// <summary>Gets the window: 300 x 200, at the position of its create-info.</summary>
    public WindowChrome Window { get; }

    /// <summary>Gets the context root that fills the viewport, or <see langword="null"/> when the window is a root.</summary>
    public Element? Root { get; }

    /// <summary>Runs one update with a time step of 0, so the layout and the style are current.</summary>
    public void Settle()
    {
        Context.Update(0f);
    }
}
