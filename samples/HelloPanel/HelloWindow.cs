using System;
using System.Globalization;
using Brutal.GlfwApi;
using Brutal.Numerics;
using BrutalUi.Core;
using BrutalUi.Framework;

namespace HelloPanel;

/// <summary>
/// The demo windows of the <c>--window</c> flag: a window that shows its own size, a window with a note, and two modal
/// dialogs, one that F4 opens and one that the <c>Delete</c> button opens. A <see cref="WindowManager"/> holds all four.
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
/// The constructor also adds the action <c>hello.dialog</c> for the command <c>window.toggle.hello.dialog</c> and
/// binds it to <c>F4</c>. A run without <c>--window</c> builds no <see cref="HelloWindow"/>, so it adds no action and
/// no bind. Each bind lands in the default scheme, as the <c>F1</c> and <c>F2</c> binds of <see cref="HelloModes"/> do.
/// </para>
/// <para>
/// The modal dialog: <c>hello.dialog</c> at (480, 260) has the title <c>Confirm</c> and holds the panel
/// <c>hello.dialog.panel</c>: one label, and a row with the buttons <c>Keep</c> and <c>Delete</c>. Its definition sets <see cref="WindowDefinition.Modal"/>. The register call leaves the window
/// closed, so it shows only after F4. While it shows, <see cref="WindowManager"/> puts the blocker of the
/// class <c>window-blocker</c> directly below it in the layer, so a click on a panel, on another window, or on empty
/// space does nothing. The sheet rule <c>.window-blocker</c> gives the blocker its dim fill. The <c>X</c> button of
/// the title bar closes the dialog, and the clicks work again. The constructor calls
/// <see cref="PanelController.EnsureRoot"/> on the panel of each dialog, because both open inside a frame.
/// The panel of each dialog stands in no mode slot: only the window path registers it. The frame loop also calls
/// <see cref="ToggleDialog"/> and <see cref="ToggleSure"/> in the first two warm-up frames, open and then close, so
/// the first open rents the pooled child array of each content area before the allocation meter starts.
/// </para>
/// <para>
/// The second dialog: <c>hello.sure</c> at (520, 320) has the title <c>Are you sure?</c> and holds the panel
/// <c>hello.sure.panel</c>: one label and the button <c>Yes</c>. Its definition sets <see cref="WindowDefinition.Modal"/>.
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

    /// <summary>The text of the label in <c>hello.dialog</c>.</summary>
    private const string DialogText = "Delete the demo note?";

    /// <summary>The text of the label in <c>hello.sure</c>.</summary>
    private const string SureText = "This deletes the demo note for real.";

    /// <summary>The class of the dialog content. The sheet rule <c>.hello-status &gt; Label</c> styles its label.</summary>
    private static readonly ClassId StatusClass = ClassName.Intern("hello-status");

    /// <summary>The class of the button row of the dialog: the class of the <c>.hello-row</c> rule of the sheet.</summary>
    private static readonly ClassId RowClass = ClassName.Intern("hello-row");

    /// <summary>The start position of <c>hello.size</c> in viewport pixels, right of the panels.</summary>
    private static readonly float2 SizePosition = new(700f, 140f);

    /// <summary>The start position of <c>hello.notes</c> in viewport pixels. The window covers a part of <c>hello.size</c>.</summary>
    private static readonly float2 NotesPosition = new(860f, 240f);

    /// <summary>The start position of <c>hello.dialog</c> in viewport pixels. The dialog covers a part of
    /// <c>hello.size</c> and sits above the panels.</summary>
    private static readonly float2 DialogPosition = new(480f, 260f);

    /// <summary>The start position of <c>hello.sure</c> in viewport pixels. The dialog sits right and below
    /// <c>hello.dialog</c>, so both title bars stay visible.</summary>
    private static readonly float2 SurePosition = new(520f, 320f);

    /// <summary>The smallest size that a resize gives to <c>hello.size</c>, from code: 240 x 120 pixels.</summary>
    private static readonly float2 CodeMinimumSize = new(240f, 120f);

    /// <summary>The prefix of the size text.</summary>
    private static ReadOnlySpan<byte> SizePrefix => "Size: "u8;

    /// <summary>The text between the two components of the size text.</summary>
    private static ReadOnlySpan<byte> SizeSeparator => " x "u8;

    /// <summary>The name of the modal dialog window.</summary>
    private static ReadOnlySpan<byte> DialogName => "hello.dialog"u8;

    /// <summary>The name of the command that closes the modal dialog. The register call of the window adds it.</summary>
    private static ReadOnlySpan<byte> DialogCloseCommand => "window.close.hello.dialog"u8;

    /// <summary>The name of the second modal dialog window.</summary>
    private static ReadOnlySpan<byte> SureName => "hello.sure"u8;

    /// <summary>The name of the command that opens the second modal dialog. The <c>Delete</c> button runs it.</summary>
    private static ReadOnlySpan<byte> SureOpenCommand => "window.open.hello.sure"u8;

    /// <summary>The name of the command that closes the second modal dialog. The register call adds it, and the
    /// <c>Yes</c> button runs it.</summary>
    private static ReadOnlySpan<byte> SureCloseCommand => "window.close.hello.sure"u8;

    /// <summary>The manager that holds the four windows. <see cref="ToggleDialog"/> and <see cref="ToggleSure"/>
    /// toggle the two dialogs on it.</summary>
    private readonly WindowManager _windows;

    /// <summary>
    /// The fixed byte buffer of the size text. The longest text needs 21 bytes, so 32 bytes always hold one size.
    /// </summary>
    private static readonly byte[] SizeScratch = new byte[32];

    /// <summary>
    /// Registers the four content panels, creates the window manager, registers and opens the two demo windows, builds
    /// the root of the two modal dialogs, and binds F3 of the <c>hello.size</c> toggle and F4 of the
    /// <c>hello.dialog</c> toggle. Call this at build time, before the frame loop, because each open runs a panel
    /// factory.
    /// </summary>
    /// <param name="ui">The manager of the panels. It must have no window manager.</param>
    /// <param name="map">The action map of the sample. The method adds the <c>hello.window</c> action and the
    /// <c>hello.dialog</c> action to it.</param>
    internal HelloWindow(UiManager ui, UiActionMap map)
    {
        // No mode mounts these panels, so the default slot names no slot. Each dialog panel stands in no mode slot,
        // because its window holds it.
        ui.Register(new PanelDefinition("hello.size.panel"u8, "none"u8, static _ => NewLabel(SizeText)));
        ui.Register(new PanelDefinition("hello.notes.panel"u8, "none"u8, static _ => NewLabel(NotesText)));
        PanelController dialogPanel = ui.Register(
            new PanelDefinition("hello.dialog.panel"u8, "none"u8, NewDialogContent));
        PanelController surePanel = ui.Register(
            new PanelDefinition("hello.sure.panel"u8, "none"u8, NewSureContent));

        WindowManager windows = new(new WindowManager.CreateInfo { Ui = ui });
        _windows = windows;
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
        windows.Register(new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = "hello.dialog"u8,
            Panel = "hello.dialog.panel"u8,
            Title = "Confirm"u8,
            DefaultPosition = DialogPosition,

            // The modal flag. The manager keeps the window closed here, so the dialog shows only after F4.
            Modal = true,
        }));
        windows.Register(new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = SureName,
            Panel = "hello.sure.panel"u8,
            Title = "Are you sure?"u8,
            DefaultPosition = SurePosition,

            // The modal flag again. The Delete button of the first dialog opens this window, so the two dialogs
            // stack, and the blocker moves below the newer one.
            Modal = true,
        }));
        windows.GetChrome("hello.size"u8).Resized = ShowSize;

        // Each dialog builds its root here, because F4 and the Delete button open the window inside a frame. The
        // two demo windows build their root in the open calls below, which still run at build time.
        dialogPanel.EnsureRoot();
        surePanel.EnsureRoot();

        // The F3 toggle. Register gave the command registry of the panel context the three commands of
        // hello.size, and the panel context shares the registry of the map. F3 closes the window and opens it again
        // in front, at the place and with the size it had.
        map.AddAction("hello.window"u8, "window.toggle.hello.size"u8);
        map.BindKey("hello.window"u8, (int)GlfwKey.F3);

        // The F4 toggle of the modal dialog. Register gave the command registry the three commands of
        // hello.dialog and the three commands of hello.sure. F4 opens the dialog above every window and blocks each
        // press below it, and F4 again closes it, as the X button of its title bar does. The Delete button of the
        // dialog runs window.open.hello.sure, which opens the second dialog above the first one.
        map.AddAction("hello.dialog"u8, "window.toggle.hello.dialog"u8);
        map.BindKey("hello.dialog"u8, (int)GlfwKey.F4);

        windows.Open("hello.size"u8);
        windows.Open("hello.notes"u8);
    }

    /// <summary>
    /// Toggles the modal dialog <c>hello.dialog</c> on the window manager. The frame loop calls this in warm-up
    /// frame 0 and in warm-up frame 1: the first call opens the dialog, and the second call closes it again.
    /// </summary>
    /// <remarks>
    /// The first open rents the pooled child array of the dialog content area, one time. The two warm-up frames
    /// stay out of the allocation sums of the sample, so the first F4 in a measured frame allocates 0 bytes. The
    /// call runs in the game loop, outside a binding handler and outside the mode diff, so the manager accepts it.
    /// </remarks>
    internal void ToggleDialog()
    {
        _windows.Toggle(DialogName);
    }

    /// <summary>
    /// Toggles the modal dialog <c>hello.sure</c> on the window manager. The frame loop calls this in warm-up
    /// frame 0 and in warm-up frame 1, while <c>hello.dialog</c> is open, so the prime also runs the stack of two
    /// dialogs and the move of the blocker.
    /// </summary>
    /// <remarks>
    /// The first open of <c>hello.sure</c> rents the pooled child array of its content area, one time, the same way
    /// the first open of <c>hello.dialog</c> does. The two warm-up frames stay out of the allocation sums of the
    /// sample, so the first <c>Delete</c> click in a measured frame allocates 0 bytes.
    /// </remarks>
    internal void ToggleSure()
    {
        _windows.Toggle(SureName);
    }

    /// <summary>
    /// The factory of the dialog content: a column with the label, and a row with the buttons <c>Keep</c> and
    /// <c>Delete</c>. <c>Keep</c> is the safe button, so it comes first and gets the first focus.
    /// </summary>
    /// <param name="panels">The panel context. Its registry holds the commands of both dialogs.</param>
    /// <returns>The content root.</returns>
    private static Element NewDialogContent(PanelContext panels)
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
    /// The factory of the content of the second dialog: a column with the label and the button <c>Yes</c>. The
    /// button closes the dialog, so the first dialog comes back bright, with <c>Delete</c> in focus. The content
    /// keeps the same two classes, so no new sheet rule is needed.
    /// </summary>
    /// <param name="panels">The panel context. Its registry holds the close command of this dialog.</param>
    /// <returns>The content root.</returns>
    private static Element NewSureContent(PanelContext panels)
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
