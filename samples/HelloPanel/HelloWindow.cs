using Brutal.Numerics;
using BrutalUi.Core;

namespace HelloPanel;

/// <summary>
/// The demo window of the <c>--window</c> flag: one layer root that holds one <see cref="WindowChrome"/> with a
/// title and one label as content.
/// </summary>
/// <remarks>
/// <para>
/// The layer is a plain root with <see cref="Element.IsPickable"/> set to <see langword="false"/>, like the layout
/// root of <c>UiManager</c>. The window sits at (760, 120), right of the panels. The sheet gives the size, the
/// border, and the fill of the window and the look of each part. The content label is not pickable, so a press on
/// it reaches the content area and starts no drag.
/// </para>
/// <para>
/// <c>Program.RunFrames</c> adds <see cref="Layer"/> with <see cref="UiContext.AddRoot(Element)"/> right after
/// frame 0. <c>UiManager</c> adds its layout root in the first <see cref="UiContext.Update(float)"/>, so an earlier
/// add puts this layer below the panels. The draw runs the roots in the order of the add, and the hit walk reads
/// them in reverse. The window is therefore above each panel, and a press on the title bar reaches the bar.
/// </para>
/// <para>
/// A person drags the title bar to move the window. <see cref="WindowChrome"/> holds the drag rule. A person
/// clicks the close button to hide the window: the class sets <see cref="WindowChrome.CloseRequested"/>, and the
/// handler writes <see cref="Display.None"/> into the inline display of the window. The window never closes
/// itself, and the layer keeps its child, so a game can show the window again with <see cref="Display.Flex"/>.
/// </para>
/// </remarks>
internal sealed class HelloWindow
{
    /// <summary>The title text of the window.</summary>
    private const string WindowTitle = "Demo Window";

    /// <summary>The text of the content label.</summary>
    private const string ContentText = "Drag an edge, a corner, or the title bar.";

    /// <summary>The start position of the window in viewport pixels, right of the panels.</summary>
    private static readonly float2 WindowPosition = new(760f, 120f);

    /// <summary>
    /// Builds the window, its content label, its close handler, and its layer. Call this at build time, before
    /// the frame loop. The drag lives in the title bar element, and the class adds only the close handler.
    /// </summary>
    internal HelloWindow()
    {
        WindowChrome window = new(new WindowChrome.CreateInfo
        {
            Title = WindowTitle,
            Position = WindowPosition,
        });
        window.CloseRequested = HideWindow;

        Label content = new(new Label.CreateInfo { Text = ContentText }) { IsPickable = false };
        window.Content = content;

        Layer = new Element { IsPickable = false };
        Layer.Children.Add(window);
    }

    /// <summary>Gets the layer root. <c>Program.RunFrames</c> adds it to the context after frame 0.</summary>
    internal Element Layer { get; }

    /// <summary>
    /// The close handler. It writes <see cref="Display.None"/> into the inline display of the window, so the
    /// window takes no space, shows nothing, and catches no input. The delegate is static, so the build allocates
    /// nothing.
    /// </summary>
    /// <param name="window">The window that was closed.</param>
    private static void HideWindow(WindowChrome window)
    {
        window.Inline.Display = Display.None;
    }
}
