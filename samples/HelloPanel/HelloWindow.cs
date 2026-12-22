using System;
using System.Globalization;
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
/// it reaches the content area and starts no drag. The create-info sets the code minimum to 240 x 120, so a drag
/// of an edge stops there.
/// </para>
/// <para>
/// <c>Program.RunFrames</c> adds <see cref="Layer"/> with <see cref="UiContext.AddRoot(Element)"/> right after
/// frame 0. <c>UiManager</c> adds its layout root in the first <see cref="UiContext.Update(float)"/>, so an earlier
/// add puts this layer below the panels. The draw runs the roots in the order of the add, and the hit walk reads
/// them in reverse. The window is therefore above each panel, and a press on the title bar reaches the bar.
/// </para>
/// <para>
/// A person drags the title bar to move the window, and drags an edge or a corner to resize it.
/// <see cref="WindowChrome"/> holds the drag and resize rules. The class sets <see cref="WindowChrome.Resized"/>
/// to <see cref="ShowSize"/>, which writes the new size into the content label. A person clicks the close button
/// to hide the window: the class sets <see cref="WindowChrome.CloseRequested"/>, and that handler writes
/// <see cref="Display.None"/> into the inline display of the window. The window never closes itself, and the layer
/// keeps its child, so a game can show the window again with <see cref="Display.Flex"/>.
/// </para>
/// </remarks>
internal sealed class HelloWindow
{
    /// <summary>The title text of the window.</summary>
    private const string WindowTitle = "Demo Window";

    /// <summary>The text of the content label.</summary>
    private const string ContentText = "Drag an edge, a corner, or the title bar.";

    /// <summary>The smallest size that a resize gives, from code: 240 x 120 pixels.</summary>
    private static readonly float2 CodeMinimumSize = new(240f, 120f);

    /// <summary>The prefix of the size text.</summary>
    private static ReadOnlySpan<byte> SizePrefix => "Size: "u8;

    /// <summary>The text between the two components of the size text.</summary>
    private static ReadOnlySpan<byte> SizeSeparator => " x "u8;

    /// <summary>
    /// The fixed byte buffer of the size text. The longest text needs 21 bytes, so 32 bytes always hold one size.
    /// </summary>
    private static readonly byte[] SizeScratch = new byte[32];

    /// <summary>The start position of the window in viewport pixels, right of the panels.</summary>
    private static readonly float2 WindowPosition = new(760f, 120f);

    /// <summary>
    /// Builds the window, its content label, its close and resize handlers, and its layer. Call this at build
    /// time, before the frame loop. The drag and the resize live in the window parts, and the class adds only the
    /// two report handlers.
    /// </summary>
    internal HelloWindow()
    {
        WindowChrome window = new(new WindowChrome.CreateInfo
        {
            Title = WindowTitle,
            Position = WindowPosition,
            MinimumSize = CodeMinimumSize,
        });
        window.CloseRequested = HideWindow;
        window.Resized = ShowSize;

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

    /// <summary>
    /// The resize handler. It writes <c>Size: &lt;w&gt; x &lt;h&gt;</c> with the rounded pixel size into the
    /// content label, so the person reads the new size at each drag step.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The method formats into <see cref="SizeScratch"/>, in the pattern of
    /// <see cref="HelloScreen.StickText"/>: one copy or format for each part, the <c>F0</c> format, and the
    /// invariant culture. It makes no string, boxes no value, and allocates nothing. The label starts with the
    /// longer content text, so its buffer never grows.
    /// </para>
    /// </remarks>
    /// <param name="window">The window that was resized.</param>
    private static void ShowSize(WindowChrome window)
    {
        if (window.Content is not Label label)
        {
            return;
        }

        Span<byte> scratch = SizeScratch;
        if (!SizePrefix.TryCopyTo(scratch))
        {
            throw new InvalidOperationException("The size text does not fit in the scratch buffer.");
        }

        int length = SizePrefix.Length;
        float2 size = window.Size;
        if (!MathF.Round(size.X).TryFormat(scratch[length..], out int written, "F0", CultureInfo.InvariantCulture))
        {
            throw new InvalidOperationException("The size text does not fit in the scratch buffer.");
        }

        length += written;
        if (!SizeSeparator.TryCopyTo(scratch[length..]))
        {
            throw new InvalidOperationException("The size text does not fit in the scratch buffer.");
        }

        length += SizeSeparator.Length;
        if (!MathF.Round(size.Y).TryFormat(scratch[length..], out written, "F0", CultureInfo.InvariantCulture))
        {
            throw new InvalidOperationException("The size text does not fit in the scratch buffer.");
        }

        length += written;
        label.SetText(scratch[..length]);
    }
}
