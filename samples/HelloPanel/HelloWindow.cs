using System;
using System.Globalization;
using Brutal.GlfwApi;
using Brutal.Numerics;
using BrutalUi.Core;
using BrutalUi.Framework;

namespace HelloPanel;

/// <summary>
/// The demo windows of the <c>--window</c> flag: a window that shows its own size, and a window with a note. A
/// <see cref="WindowManager"/> holds both.
/// </summary>
/// <remarks>
/// <para>
/// The windows <c>hello.size</c> at (700, 140) and <c>hello.notes</c> at (860, 240) sit right of the panels and
/// overlap. <c>hello.notes</c> opens last, so it starts in front. The sheet gives the size, the border, and the fill of
/// each window and the look of each part. A content label is not pickable, so a press on it reaches the content area
/// and starts no drag. The definition of <c>hello.size</c> sets the minimum to 240 x 120, so a drag of an edge stops
/// there.
/// </para>
/// <para>
/// The <see cref="WindowManager"/> keeps its layer above the layout root of the <see cref="UiManager"/>, so the windows
/// are above each panel in each mode. A person presses the rear window to bring it to the front, drags a title bar to
/// move a window, and drags an edge or a corner to resize it. <see cref="WindowChrome"/> holds the drag and resize
/// rules. The class sets <see cref="WindowChrome.Resized"/> of <c>hello.size</c> to <see cref="ShowSize"/>, which writes
/// the new size into the content label.
/// </para>
/// <para>
/// Each title bar holds an <c>X</c> close button. <see cref="WindowManager"/> holds one close handler, so a click
/// closes the window and the chrome keeps its content, its place, and its size. The constructor also adds the action
/// <c>hello.window</c> to the map for the command <c>window.toggle.hello.size</c> and binds it to <c>F3</c>. F3
/// closes <c>hello.size</c> when it is open, and brings it back in front at the same place and size when it is closed.
/// A run without <c>--window</c> builds no <see cref="HelloWindow"/>, so it adds no action and no bind. The bind
/// lands in the default scheme, as the <c>F1</c> and <c>F2</c> binds of <see cref="HelloModes"/> do.
/// </para>
/// <para>
/// The mode rule: the definition of <c>hello.notes</c> lists the mode <c>hello.main</c>, and <c>hello.size</c> lists no
/// mode. The window step of the mode diff hides <c>hello.notes</c> in <c>hello.detail</c> and shows it again in
/// <c>hello.main</c>, at its place in the stack. The window keeps its content, its place, and its size, and the hide and
/// the show report nothing. The <c>F1</c> action of <see cref="HelloModes"/> runs the switch. The constructor opens the
/// windows before the first mode applies, so <c>hello.notes</c> joins the layer at the first update.
/// </para>
/// </remarks>
internal sealed class HelloWindow
{
    /// <summary>The text of the label in <c>hello.size</c>.</summary>
    private const string SizeText = "Drag an edge, a corner, or the title bar.";

    /// <summary>The text of the label in <c>hello.notes</c>.</summary>
    private const string NotesText = "Press a window to bring it to the front.";

    /// <summary>The start position of <c>hello.size</c> in viewport pixels, right of the panels.</summary>
    private static readonly float2 SizePosition = new(700f, 140f);

    /// <summary>The start position of <c>hello.notes</c> in viewport pixels. The window covers a part of <c>hello.size</c>.</summary>
    private static readonly float2 NotesPosition = new(860f, 240f);

    /// <summary>The smallest size that a resize gives to <c>hello.size</c>, from code: 240 x 120 pixels.</summary>
    private static readonly float2 CodeMinimumSize = new(240f, 120f);

    /// <summary>The prefix of the size text.</summary>
    private static ReadOnlySpan<byte> SizePrefix => "Size: "u8;

    /// <summary>The text between the two components of the size text.</summary>
    private static ReadOnlySpan<byte> SizeSeparator => " x "u8;

    /// <summary>
    /// The fixed byte buffer of the size text. The longest text needs 21 bytes, so 32 bytes always hold one size.
    /// </summary>
    private static readonly byte[] SizeScratch = new byte[32];

    /// <summary>
    /// Registers the two content panels, creates the window manager, registers and opens the two windows, and binds F3
    /// of the <c>hello.size</c> toggle. Call this at build time, before the frame loop, because each open runs a panel
    /// factory.
    /// </summary>
    /// <param name="ui">The manager of the panels. It must have no window manager.</param>
    /// <param name="map">The action map of the sample. The method adds the <c>hello.window</c> action to it.</param>
    internal HelloWindow(UiManager ui, UiActionMap map)
    {
        // No mode mounts these panels, so the default slot names no slot.
        ui.Register(new PanelDefinition("hello.size.panel"u8, "none"u8, static _ => NewLabel(SizeText)));
        ui.Register(new PanelDefinition("hello.notes.panel"u8, "none"u8, static _ => NewLabel(NotesText)));

        WindowManager windows = new(new WindowManager.CreateInfo { Ui = ui });
        windows.Register(new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = "hello.size"u8,
            Panel = "hello.size.panel"u8,
            Title = "Demo Window"u8,
            DefaultPosition = SizePosition,
            MinimumSize = CodeMinimumSize,
        }));
        windows.Register(new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = "hello.notes"u8,
            Panel = "hello.notes.panel"u8,
            Title = "Notes"u8,
            DefaultPosition = NotesPosition,

            // The mode list. hello.notes shows in hello.main only, so F1 hides it and F1 again brings it back at
            // its place in the stack. hello.size keeps no list, so it shows in each mode.
            Modes = [new WindowMode(HelloModes.MainName)],
        }));
        windows.GetChrome("hello.size"u8).Resized = ShowSize;

        // The F3 toggle. Register gave the command registry of the panel context the three commands of
        // hello.size, and the panel context shares the registry of the map. F3 closes the window and opens it again
        // in front, at the place and with the size it had.
        map.AddAction("hello.window"u8, "window.toggle.hello.size"u8);
        map.BindKey("hello.window"u8, (int)GlfwKey.F3);

        windows.Open("hello.size"u8);
        windows.Open("hello.notes"u8);
    }

    /// <summary>Creates a content label that is not pickable.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The label.</returns>
    private static Label NewLabel(string text)
    {
        return new Label(new Label.CreateInfo { Text = text }) { IsPickable = false };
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
