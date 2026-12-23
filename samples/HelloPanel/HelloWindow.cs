using System;
using System.Globalization;
using Brutal.GlfwApi;
using Brutal.Numerics;
using BrutalUi.Core;
using BrutalUi.Framework;

namespace HelloPanel;

/// <summary>
/// The demo windows of the sample: a window that shows its own size, a window with a note, and two modal
/// dialogs, one that F4 opens and one that the <c>Delete</c> button opens. <c>HelloDefinitions.xml</c> holds the four
/// window records and the four content panel records, and this class holds the four content factories. A
/// <see cref="WindowManager"/> holds all four windows.
/// </summary>
/// <remarks>
/// <para>
/// The windows <c>hello.size</c> at (700, 140) and <c>hello.notes</c> at (860, 240) sit right of the panels and
/// overlap. <c>hello.notes</c> opens last, so it starts in front. The record of <c>hello.size</c> sets the minimum to
/// 240 x 120 with the <c>min-size</c> attribute, so a drag of an edge stops there. The sheet gives the size, the
/// border, and the fill of each window and the look of each part. A content label is not pickable, so a press on it
/// reaches the content area and starts no drag.
/// </para>
/// <para>
/// The <see cref="WindowManager"/> keeps its layer above the layout root of the <see cref="UiManager"/>, so the windows
/// are above each panel in each mode. A person presses the rear window to bring it to the front, drags a title bar to
/// move a window, and drags an edge or a corner to resize it. <see cref="WindowChrome"/> holds the drag and resize
/// rules. The constructor sets <see cref="WindowChrome.Resized"/> of <c>hello.size</c> to <see cref="ShowSize"/>, which writes
/// the new size into the content label.
/// </para>
/// <para>
/// Each title bar holds an <c>X</c> close button. <see cref="WindowManager"/> holds one close handler, so a click
/// closes the window and the chrome keeps its content, its place, and its size. The constructor also adds the action
/// <c>hello.window</c> to the map for the command <c>window.toggle.hello.size</c> and binds it to <c>F3</c>. F3
/// closes <c>hello.size</c> when it is open, and brings it back in front at the same place and size when it is closed.
/// The constructor also adds the action <c>hello.dialog</c> for the command <c>window.toggle.hello.dialog</c> and
/// binds it to <c>F4</c>. <c>Program.Run</c> builds this class after the markup load and before the first update,
/// because the map takes its reset snapshot at the first <c>Activate</c>. Each bind lands in the default scheme, as
/// the <c>F1</c> and <c>F2</c> binds of <see cref="HelloModes"/> do. The <c>Window (F3)</c> button of the widget
/// panel runs the same command as F3.
/// </para>
/// <para>
/// The modal dialog: <c>hello.dialog</c> at (480, 260) has the title <c>Confirm</c> and holds the panel
/// <c>hello.dialog.panel</c>: one label, and a row with the buttons <c>Keep</c> and <c>Delete</c>. Its record sets
/// the <c>modal</c> attribute. The window starts closed, so it shows only after F4. While it shows, <see cref="WindowManager"/> puts the blocker of the
/// class <c>window-blocker</c> directly below it in the layer, so a click on a panel, on another window, or on empty
/// space does nothing. The sheet rule <c>.window-blocker</c> gives the blocker its dim fill. The <c>X</c> button of
/// the title bar closes the dialog, and the clicks work again. The panel of each dialog stands in no mode slot: the
/// window record holds it, and <see cref="HelloModes.Mount"/> builds its root with the other six panels. The
/// <see cref="Start"/> method opens and closes both dialogs before frame 0, so the first open rents the pooled child
/// array of each content area outside the measured frames, and no rendered frame shows a dialog.
/// </para>
/// <para>
/// The second dialog: <c>hello.sure</c> at (520, 320) has the title <c>Are you sure?</c> and holds the panel
/// <c>hello.sure.panel</c>: one label and the button <c>Yes</c>. Its record sets the <c>modal</c> attribute.
/// The <c>Delete</c> button of the first dialog runs the command <c>window.open.hello.sure</c>, so the first dialog
/// stays open under the second one. The manager keeps each modal window above each window that is not modal and the
/// blocker below the front-most shown one, so the layer reads <c>hello.size, hello.notes, hello.dialog, blocker,
/// hello.sure</c>: the blocker now dims the first dialog as well as the rest of the screen. The <c>Yes</c> button and
/// the <c>X</c> button close the second dialog, and the first one is bright again.
/// </para>
/// <para>
/// The focus of the dialog: <c>Keep</c> is the first focusable element of the content, so it gets the focus at the open,
/// and Enter does no harm. Tab goes to <c>Delete</c>, to the <c>X</c> button, and back to <c>Keep</c>, and it reaches no
/// panel. <c>Keep</c> runs the command <c>window.close.hello.dialog</c>, and <c>Delete</c> runs
/// <c>window.open.hello.sure</c>, because the demo deletes nothing. While the second dialog shows, the scope moves to
/// it, so Tab reaches only <c>Yes</c> and its own <c>X</c> button. The manager saves the focus of the first dialog when
/// it loses the top, so the close of the second dialog gives the focus back to <c>Delete</c>. The close of the last
/// dialog gives the focus back to the element that held it before the first open.
/// </para>
/// <para>
/// The mode rule: the record of <c>hello.notes</c> lists the mode <c>hello.main</c> with a <c>ModeRef</c> child, and
/// <c>hello.size</c> lists no mode. The window step of the mode diff hides <c>hello.notes</c> in <c>hello.detail</c>
/// and shows it again in
/// <c>hello.main</c>, at its place in the stack. The window keeps its content, its place, and its size, and the hide
/// and the show report nothing. The <c>F1</c> action of <see cref="HelloModes"/> runs the switch. The
/// <see cref="Start"/> method opens the windows before the first mode applies, so <c>hello.notes</c> joins the layer
/// at the first update.
/// </para>
/// </remarks>
internal sealed class HelloWindow
{
    /// <summary>The text of the label in <c>hello.size</c>.</summary>
    private const string SizeText = "Drag an edge, a corner, or the title bar.";

    /// <summary>The text of the label in <c>hello.notes</c>.</summary>
    private const string NotesText = "Press a window to bring it to the front.";

    /// <summary>The text of the label in <c>hello.dialog</c>.</summary>
    private const string DialogText = "Delete the demo note?";

    /// <summary>The text of the label in <c>hello.sure</c>.</summary>
    private const string SureText = "This deletes the demo note for real.";

    /// <summary>The class of the dialog content. The sheet rule <c>.hello-status &gt; Label</c> styles its label.</summary>
    private static readonly ClassId StatusClass = ClassName.Intern("hello-status");

    /// <summary>The class of the button row of the dialog: the class of the <c>.hello-row</c> rule of the sheet.</summary>
    private static readonly ClassId RowClass = ClassName.Intern("hello-row");

    /// <summary>The prefix of the size text.</summary>
    private static ReadOnlySpan<byte> SizePrefix => "Size: "u8;

    /// <summary>The text between the two components of the size text.</summary>
    private static ReadOnlySpan<byte> SizeSeparator => " x "u8;

    /// <summary>The name of the command that closes the modal dialog. The window register call adds it.</summary>
    private static ReadOnlySpan<byte> DialogCloseCommand => "window.close.hello.dialog"u8;

    /// <summary>The name of the command that opens the second modal dialog. The <c>Delete</c> button runs it.</summary>
    private static ReadOnlySpan<byte> SureOpenCommand => "window.open.hello.sure"u8;

    /// <summary>The name of the command that closes the second modal dialog. The register call adds it, and the
    /// <c>Yes</c> button runs it.</summary>
    private static ReadOnlySpan<byte> SureCloseCommand => "window.close.hello.sure"u8;

    /// <summary>The manager that holds the four windows. <see cref="Start"/> primes the two dialogs and opens
    /// the two demo windows on it.</summary>
    private readonly WindowManager _windows;

    /// <summary>
    /// The fixed byte buffer of the size text. The longest text needs 21 bytes, so 32 bytes always hold one size.
    /// </summary>
    private static readonly byte[] SizeScratch = new byte[32];

    /// <summary>
    /// Sets <see cref="WindowChrome.Resized"/> of <c>hello.size</c>, adds the <c>hello.window</c> action with the
    /// <c>F3</c> bind, and adds the <c>hello.dialog</c> action with the <c>F4</c> bind. The method registers no
    /// record and opens no window: the records are already registered, and <see cref="Start"/> opens the windows.
    /// Call this at build time, after the markup load and before the first update, because the map takes its reset
    /// snapshot at the first <c>Activate</c>.
    /// </summary>
    /// <param name="windows">The window manager of <see cref="HelloModes"/>. It holds the four registered
    /// windows.</param>
    /// <param name="map">The action map of the sample. The method adds the <c>hello.window</c> action and the
    /// <c>hello.dialog</c> action to it.</param>
    internal HelloWindow(WindowManager windows, UiActionMap map)
    {
        _windows = windows;

        // The size label follows each resize of hello.size. The chrome exists, because the register step of
        // HelloMarkup.Load registered the four window records.
        windows.GetChrome("hello.size"u8).Resized = ShowSize;

        // The F3 toggle. The window register call gave the command registry the three commands of
        // hello.size, and the panel context shares the registry of the map. F3 closes the window and opens it again
        // in front, at the place and with the size it had.
        map.AddAction("hello.window"u8, "window.toggle.hello.size"u8);
        map.BindKey("hello.window"u8, (int)GlfwKey.F3);

        // The F4 toggle of the modal dialog. The window register call gave the command registry the three
        // commands of hello.dialog and the three commands of hello.sure. F4 opens the dialog above every window and
        // blocks each press below it, and F4 again closes it, as the X button of its title bar does. The Delete
        // button of the dialog runs window.open.hello.sure, which opens the second dialog above the first one.
        map.AddAction("hello.dialog"u8, "window.toggle.hello.dialog"u8);
        map.BindKey("hello.dialog"u8, (int)GlfwKey.F4);
    }

    /// <summary>
    /// Primes the two dialogs and opens the two demo windows. <c>RunImGui</c> calls this one time after
    /// <see cref="HelloModes.Mount"/> and before the first mode applies, so no rendered frame shows a dialog.
    /// </summary>
    /// <remarks>
    /// The first open of a window rents the pooled child array of its content area, one time. The prime pays the
    /// rental before frame 0, so the first F4 press and the first <c>Delete</c> click in a measured frame allocate
    /// 0 bytes (Decision 2). The open calls run before the first mode, which the manager allows.
    /// </remarks>
    internal void Start()
    {
        // The first open of a window rents the child array of its content area, one time. This call pays the rental
        // for the two dialogs at build time, before frame 0, so no rendered frame shows a dialog.
        _windows.Open("hello.dialog"u8);
        _windows.Open("hello.sure"u8);
        _windows.Close("hello.sure"u8);
        _windows.Close("hello.dialog"u8);

        _windows.Open("hello.size"u8);
        _windows.Open("hello.notes"u8);
    }

    /// <summary>
    /// The factory of the content panel of <c>hello.size</c>: one label. The <c>Resized</c> handler of the window
    /// writes the size into this label.
    /// </summary>
    /// <param name="panels">The panel context. The factory reads nothing from it.</param>
    /// <returns>The content root.</returns>
    internal static Element CreateSizePanel(PanelContext panels) => NewLabel(SizeText);

    /// <summary>
    /// The factory of the content panel of <c>hello.notes</c>: one label.
    /// </summary>
    /// <param name="panels">The panel context. The factory reads nothing from it.</param>
    /// <returns>The content root.</returns>
    internal static Element CreateNotesPanel(PanelContext panels) => NewLabel(NotesText);

    /// <summary>
    /// The factory of the content panel of <c>hello.dialog</c>: a column with the label, and a row with the buttons
    /// <c>Keep</c> and <c>Delete</c>. <c>Keep</c> is the safe button, so it comes first and gets the first focus.
    /// </summary>
    /// <param name="panels">The panel context. Its registry holds the commands of both dialogs.</param>
    /// <returns>The content root.</returns>
    internal static Element CreateDialogPanel(PanelContext panels)
    {
        Element row = new();
        row.Classes.Add(RowClass);
        row.Children.Add(new Button(new Button.CreateInfo { Text = "Keep" }).BindCommand(
            panels.Commands, DialogCloseCommand));
        row.Children.Add(new Button(new Button.CreateInfo { Text = "Delete" }).BindCommand(
            panels.Commands, SureOpenCommand));

        Element root = new();
        root.Classes.Add(StatusClass);
        root.Children.Add(NewLabel(DialogText));
        root.Children.Add(row);
        return root;
    }

    /// <summary>
    /// The factory of the content panel of <c>hello.sure</c>: a column with the label and the button <c>Yes</c>. The
    /// button closes the dialog, so the first dialog comes back bright, with <c>Delete</c> in focus. The content
    /// keeps the same two classes, so no new sheet rule is needed.
    /// </summary>
    /// <param name="panels">The panel context. Its registry holds the close command of this dialog.</param>
    /// <returns>The content root.</returns>
    internal static Element CreateSurePanel(PanelContext panels)
    {
        Element row = new();
        row.Classes.Add(RowClass);
        row.Children.Add(new Button(new Button.CreateInfo { Text = "Yes" }).BindCommand(
            panels.Commands, SureCloseCommand));

        Element root = new();
        root.Classes.Add(StatusClass);
        root.Children.Add(NewLabel(SureText));
        root.Children.Add(row);
        return root;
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
