using System;
using Brutal.GlfwApi;
using Brutal.Numerics;
using BrutalUi.Core;
using BrutalUi.Framework;

namespace HelloPanel;

/// <summary>
/// The repeating window cycle of the smoke run. The smoke run builds one instance in <see cref="Program.RunFrames"/>
/// and calls <see cref="PushWindowEvents"/>, <see cref="PushModalEvents"/>, and <see cref="Read"/> in each frame.
/// <see cref="Read"/> keeps the six counts that line 9 shows.
/// </summary>
/// <remarks>
/// <para>
/// The cycle has <see cref="CycleFrames"/> steps and starts in the first measured frame. The step of a frame is
/// <c>(frameIndex - 3) % 8</c>, so the cycle length is even and an even step lands on an odd frame. The mode script
/// of <see cref="Program"/> switches the mode in each frame, so the update of an even step runs in
/// <c>hello.main</c> and the update of an odd step runs in <c>hello.detail</c>. The table in
/// <c>docs/features/windows/window-sample/implementation.md</c> ("The Smoke Cycle") holds the step list:
/// </para>
/// <para>
/// Step 0 clicks the <c>Window (F3)</c> button and counts one close. Step 1 presses and releases F3 and counts one
/// open. Step 2 drags the title bar of <c>Demo Window</c> by 16 pixels and counts one drag; it also stores whether
/// <c>Demo Window</c> now stands in front of <c>Notes</c>. Step 3 drags the right edge by 32 pixels and counts one
/// resize. Step 4 clicks in <c>Notes</c> and counts one raise when <c>Notes</c> is in front and step 2 stored the
/// opposite. Step 5 presses and releases F4, which opens the modal dialog. Step 6 clicks the <c>Click me</c> button
/// once as the last event and counts one block when the click stayed on the blocker. Step 7 presses and releases F4,
/// which closes the dialog. The sign of the two moves is plus in an even cycle and minus in an odd cycle, so the
/// window walks between two places and two sizes.
/// </para>
/// <para>
/// The pushes of the window events come before the text field events, so the field press stays the last focus change
/// of the frame. The modal events come after the field press, so the dialog click and the F4 pair are the last
/// events. Steps 5 and 6 push no pointer move. A frame with <c>frameIndex % 4 == 3</c> is step 0 or step 4, so no
/// Escape falls in a modal frame.
/// </para>
/// <para>
/// The counts read public state only: <see cref="WindowManager.IsOpen(ReadOnlySpan{byte})"/>,
/// <see cref="WindowManager.IsShown(ReadOnlySpan{byte})"/>, <see cref="WindowChrome.Position"/>,
/// <see cref="WindowChrome.Size"/>, the child order of the window layer, <see cref="WindowManager.HasModal"/>, and
/// <see cref="Element.States"/> (Decision 6). Each method uses fields and the events are structs, so the script
/// allocates nothing in the UI region.
/// </para>
/// </remarks>
internal sealed class HelloWindowScript
{
    /// <summary>
    /// The number of steps in one cycle. The window check of <see cref="Program.Run"/> compares its measured frame
    /// count with this value, so one full cycle is checked before the counts must rise.
    /// </summary>
    internal const int CycleFrames = 8;

    /// <summary>
    /// The index of the first frame of the first cycle. The cycle starts in the first measured frame, so the value
    /// is <see cref="Program.WarmUpFrames"/>.
    /// </summary>
    private const int FirstCycleFrame = Program.WarmUpFrames;

    /// <summary>The move distance of the title bar drag, in pixels.</summary>
    private const float DragDistance = 16f;

    /// <summary>The move distance of the right-edge drag, in pixels.</summary>
    private const float ResizeDistance = 32f;

    /// <summary>The inset of the right-edge press point from the right border, in pixels.</summary>
    private const float EdgeInset = 2f;

    /// <summary>The fraction of the height of the right-edge press point.</summary>
    private const float EdgeHeightFraction = 0.25f;

    /// <summary>The fraction of the width of the <c>Notes</c> click point.</summary>
    private const float NotesWidthFraction = 0.75f;

    /// <summary>The fraction of the height of the <c>Notes</c> click point.</summary>
    private const float NotesHeightFraction = 0.75f;

    /// <summary>The window that the cycle opens, drags, resizes, and closes.</summary>
    private static ReadOnlySpan<byte> SizeWindow => "hello.size"u8;

    /// <summary>The window that the cycle raises on top of the other window.</summary>
    private static ReadOnlySpan<byte> NotesWindow => "hello.notes"u8;

    /// <summary>The modal window that steps 5 and 7 toggle.</summary>
    private static ReadOnlySpan<byte> DialogWindow => "hello.dialog"u8;

    /// <summary>The modes of the sample. The script reads <see cref="HelloModes.Windows"/> and
    /// <see cref="HelloModes.WindowButton"/> through it.</summary>
    private readonly HelloModes _modes;

    /// <summary>The widget section of the screen. Step 6 aims at its <c>Click me</c> button and reads
    /// <see cref="HelloWidgets.Clicks"/>.</summary>
    private readonly HelloWidgets _widgets;

    /// <summary>The window manager of <see cref="HelloModes"/>. Each read goes through it.</summary>
    private readonly WindowManager _windows;

    /// <summary>Whether <c>Demo Window</c> was open before the push of step 0 or step 1.</summary>
    private bool _wasOpen;

    /// <summary>The place of <c>Demo Window</c> before the push of step 2.</summary>
    private float2 _placeBefore;

    /// <summary>The size of <c>Demo Window</c> before the push of step 3.</summary>
    private float2 _sizeBefore;

    /// <summary>Whether <c>Demo Window</c> stood in front of <c>Notes</c> after the update of step 2.</summary>
    private bool _sizeInFront;

    /// <summary>The click count of the widget script before the push of step 6.</summary>
    private int _clicksBefore;

    /// <summary>Whether the blocker held <see cref="PseudoStates.Hover"/> before the push of step 6.</summary>
    private bool _blockerWasHover;

    /// <summary>The number of counted opens of <c>Demo Window</c>.</summary>
    private int _opens;

    /// <summary>The number of counted title bar drags.</summary>
    private int _drags;

    /// <summary>The number of counted edge resizes.</summary>
    private int _resizes;

    /// <summary>The number of counted raises of <c>Notes</c>.</summary>
    private int _raises;

    /// <summary>The number of counted blocked clicks.</summary>
    private int _blocks;

    /// <summary>The number of counted closes of <c>Demo Window</c>.</summary>
    private int _closes;

    /// <summary>Builds the script for one smoke run.</summary>
    /// <param name="modes">The modes of the sample. The script reads the window manager and the
    /// <c>Window (F3)</c> button from it.</param>
    /// <param name="widgets">The widget section of the screen. The script reads the <c>Click me</c> button and its
    /// click count from it.</param>
    internal HelloWindowScript(HelloModes modes, HelloWidgets widgets)
    {
        _modes = modes;
        _widgets = widgets;
        _windows = modes.Windows;
    }

    /// <summary>Gives the number of opens that <see cref="Read"/> counted.</summary>
    internal int Opens => _opens;

    /// <summary>Gives the number of title bar drags that <see cref="Read"/> counted.</summary>
    internal int Drags => _drags;

    /// <summary>Gives the number of edge resizes that <see cref="Read"/> counted.</summary>
    internal int Resizes => _resizes;

    /// <summary>Gives the number of raises that <see cref="Read"/> counted.</summary>
    internal int Raises => _raises;

    /// <summary>Gives the number of blocked clicks that <see cref="Read"/> counted.</summary>
    internal int Blocks => _blocks;

    /// <summary>Gives the number of closes that <see cref="Read"/> counted.</summary>
    internal int Closes => _closes;

    /// <summary>
    /// Gives the step of the cycle for one frame. The three warm-up frames have no step.
    /// </summary>
    /// <param name="frameIndex">The index of the frame.</param>
    /// <returns>The step 0 to 7, or -1 in a warm-up frame.</returns>
    internal static int StepOf(int frameIndex)
    {
        return frameIndex < FirstCycleFrame ? -1 : (frameIndex - FirstCycleFrame) % CycleFrames;
    }

    /// <summary>
    /// Pushes the window events of steps 0 to 4 and stores the state that <see cref="Read"/> compares. The method
    /// pushes nothing in each other step.
    /// </summary>
    /// <remarks>
    /// The point of each step comes from <see cref="WindowChrome.Layout"/> of the last update. The window layer
    /// covers the viewport from (0, 0), so the rectangle of a chrome holds viewport pixels. With the default places,
    /// no other window covers a point of the cycle. The events are structs, so the method allocates nothing.
    /// </remarks>
    /// <param name="ui">The UI context that gets the events.</param>
    /// <param name="step">The step of the frame, from <see cref="StepOf"/>.</param>
    /// <param name="frameIndex">The index of the frame. The method reads the cycle parity from it.</param>
    /// <param name="time">The time stamp of the events, in seconds.</param>
    internal void PushWindowEvents(UiContext ui, int step, int frameIndex, double time)
    {
        switch (step)
        {
            case 0:
            {
                // The close: one click on the Window (F3) button runs window.toggle.hello.size.
                _wasOpen = _windows.IsOpen(SizeWindow);
                Program.PushClick(ui, Program.ViewportCenter(_modes.WindowButton), time);
                break;
            }

            case 1:
            {
                // The open: F3 brings Demo Window back in front at its place.
                _wasOpen = _windows.IsOpen(SizeWindow);
                PushKeyPress(ui, (int)GlfwKey.F3, time);
                break;
            }

            case 2:
            {
                // The drag: a press, a move, and a release on the title bar move the window by 16 pixels.
                WindowChrome chrome = _windows.GetChrome(SizeWindow);
                _placeBefore = chrome.Position;
                float2 center = Program.ViewportCenter(chrome.TitleBar);
                float sign = CycleSign(frameIndex);
                PushDrag(ui, center, center + new float2(DragDistance * sign, DragDistance * sign), time);
                break;
            }

            case 3:
            {
                // The resize: a press, a move, and a release 2 pixels inside the right edge move that edge by
                // 32 pixels. The grip covers 4 pixels inside and 4 pixels outside the border, and the point at a
                // quarter of the height hits the right edge only.
                WindowChrome chrome = _windows.GetChrome(SizeWindow);
                _sizeBefore = chrome.Size;
                float4 rect = chrome.Layout.Rect;
                float2 press = new(rect.X + rect.Z - EdgeInset, rect.Y + rect.W * EdgeHeightFraction);
                float sign = CycleSign(frameIndex);
                PushDrag(ui, press, press + new float2(ResizeDistance * sign, 0f), time);
                break;
            }

            case 4:
            {
                // The raise: one click in Notes at 75 % of its width and height brings it in front. The title label
                // is not pickable, so the point hits the chrome.
                float4 rect = _windows.GetChrome(NotesWindow).Layout.Rect;
                Program.PushClick(
                    ui,
                    new float2(rect.X + rect.Z * NotesWidthFraction, rect.Y + rect.W * NotesHeightFraction),
                    time);
                break;
            }
        }
    }

    /// <summary>
    /// Pushes the modal events of steps 5 to 7 and stores the state that <see cref="Read"/> compares. The method
    /// pushes nothing in each other step.
    /// </summary>
    /// <remarks>
    /// The caller pushes this method after every widget event of the frame, so the F4 pair and the blocked click are
    /// the last events. A press outside the dialog hits the blocker, so the widget click of step 6 does nothing and
    /// the field keeps the focus. The events are structs, so the method allocates nothing.
    /// </remarks>
    /// <param name="ui">The UI context that gets the events.</param>
    /// <param name="step">The step of the frame, from <see cref="StepOf"/>.</param>
    /// <param name="time">The time stamp of the events, in seconds.</param>
    internal void PushModalEvents(UiContext ui, int step, double time)
    {
        switch (step)
        {
            case 5:
            case 7:
            {
                // The dialog toggles: step 5 opens it, step 7 closes it.
                PushKeyPress(ui, (int)GlfwKey.F4, time);
                break;
            }

            case 6:
            {
                // The block: one click on Click me, the last event of the frame. Store the click count and the
                // hover of the blocker before the push.
                _clicksBefore = _widgets.Clicks;
                _blockerWasHover = IsHovered(Blocker());
                Program.PushClick(ui, Program.ViewportCenter(_widgets.ClickButton), time);
                break;
            }
        }
    }

    /// <summary>
    /// Compares the stored state with the state after the update of the same frame and raises one count. The method
    /// uses fields and public reads only, so it allocates nothing.
    /// </summary>
    /// <param name="step">The step of the frame, from <see cref="StepOf"/>.</param>
    internal void Read(int step)
    {
        switch (step)
        {
            case 0:
            {
                if (_wasOpen && !_windows.IsOpen(SizeWindow))
                {
                    _closes++;
                }

                break;
            }

            case 1:
            {
                if (!_wasOpen && _windows.IsShown(SizeWindow))
                {
                    _opens++;
                }

                break;
            }

            case 2:
            {
                WindowChrome chrome = _windows.GetChrome(SizeWindow);
                float2 place = chrome.Position;
                if (place.X != _placeBefore.X || place.Y != _placeBefore.Y)
                {
                    _drags++;
                }

                // A press on Demo Window raises it, so step 4 has a real order change to check.
                _sizeInFront = StackGap() > 0;
                break;
            }

            case 3:
            {
                if (_windows.GetChrome(SizeWindow).Size.X != _sizeBefore.X)
                {
                    _resizes++;
                }

                break;
            }

            case 4:
            {
                if (_sizeInFront && StackGap() < 0)
                {
                    _raises++;
                }

                break;
            }

            case 6:
            {
                // The block needs all three conditions. The second proves that the click did nothing. The third
                // proves that the click arrived and hit the blocker. A lost click gives no count.
                if (_windows.HasModal
                    && _widgets.Clicks == _clicksBefore
                    && !_blockerWasHover
                    && IsHovered(Blocker()))
                {
                    _blocks++;
                }

                break;
            }
        }
    }

    /// <summary>
    /// Gives the element right below the dialog in the window layer, or <see langword="null"/> when the dialog holds
    /// no element above the first child. While the dialog shows, that element is the blocker.
    /// </summary>
    /// <returns>The blocker element, or <see langword="null"/>.</returns>
    private Element? Blocker()
    {
        WindowChrome dialog = _windows.GetChrome(DialogWindow);
        Element? layer = dialog.Parent;
        int index = layer is null ? 0 : layer.Children.IndexOf(dialog);
        return index > 0 ? layer!.Children[index - 1] : null;
    }

    /// <summary>
    /// Gives the index difference of the two demo windows in the window layer. The greater index stands in front.
    /// </summary>
    /// <returns>
    /// The index of <c>Demo Window</c> minus the index of <c>Notes</c>. The result is 0 when the two elements share
    /// no parent.
    /// </returns>
    private int StackGap()
    {
        WindowChrome size = _windows.GetChrome(SizeWindow);
        WindowChrome notes = _windows.GetChrome(NotesWindow);
        Element? layer = size.Parent;
        if (layer is null || !ReferenceEquals(layer, notes.Parent))
        {
            return 0;
        }

        return layer.Children.IndexOf(size) - layer.Children.IndexOf(notes);
    }

    /// <summary>Tells whether an element holds <see cref="PseudoStates.Hover"/>.</summary>
    /// <param name="element">The element, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the element holds the state.</returns>
    private static bool IsHovered(Element? element)
    {
        return element is not null && (element.States & PseudoStates.Hover) != 0;
    }

    /// <summary>Gives the sign of the two moves: plus in an even cycle, minus in an odd cycle.</summary>
    /// <param name="frameIndex">The index of the frame.</param>
    /// <returns>1 or -1.</returns>
    private static float CycleSign(int frameIndex)
    {
        int cycle = (frameIndex - FirstCycleFrame) / CycleFrames;
        return cycle % 2 == 0 ? 1f : -1f;
    }

    /// <summary>Pushes one key down and one key up with no target.</summary>
    /// <param name="ui">The UI context that gets the events.</param>
    /// <param name="key">The GLFW key code.</param>
    /// <param name="time">The time stamp of the events, in seconds.</param>
    private static void PushKeyPress(UiContext ui, int key, double time)
    {
        ui.PushEvent(new KeyEvent
        {
            Header = new UiEventHeader(UiEventType.KeyDown, time, null),
            Key = key,
            ScanCode = 0,
            Modifiers = UiModifiers.None,
            IsRepeat = false,
        });
        ui.PushEvent(new KeyEvent
        {
            Header = new UiEventHeader(UiEventType.KeyUp, time, null),
            Key = key,
            ScanCode = 0,
            Modifiers = UiModifiers.None,
            IsRepeat = false,
        });
    }

    /// <summary>Pushes a left press at one point, a left move to a second point, and a left release there.</summary>
    /// <remarks>
    /// A press, a move, and a release in one frame give a full drag for a title bar and for a resize grip. The
    /// events have no caller target, so the drain sets the press target from the hit test. The events are structs,
    /// so the method allocates nothing.
    /// </remarks>
    /// <param name="ui">The UI context that gets the events.</param>
    /// <param name="start">The press point, in viewport pixels.</param>
    /// <param name="end">The move point and the release point, in viewport pixels.</param>
    /// <param name="time">The time stamp of the events, in seconds.</param>
    private static void PushDrag(UiContext ui, float2 start, float2 end, double time)
    {
        ui.PushEvent(new PointerEvent
        {
            Header = new UiEventHeader(UiEventType.PointerDown, time, null),
            Position = start,
            Button = PointerButton.Left,
            Modifiers = UiModifiers.None,
        });
        ui.PushEvent(new PointerEvent
        {
            Header = new UiEventHeader(UiEventType.PointerMove, time, null),
            Position = end,
            Button = PointerButton.Left,
            Modifiers = UiModifiers.None,
        });
        ui.PushEvent(new PointerEvent
        {
            Header = new UiEventHeader(UiEventType.PointerUp, time, null),
            Position = end,
            Button = PointerButton.Left,
            Modifiers = UiModifiers.None,
        });
    }
}

/// <summary>
/// The window counts of line 9: what the smoke cycle read in the window layer of the measured frames.
/// </summary>
/// <param name="Opens">The number of opens of <c>Demo Window</c>.</param>
/// <param name="Drags">The number of title bar drags.</param>
/// <param name="Resizes">The number of edge resizes.</param>
/// <param name="Raises">The number of raises of <c>Notes</c> over <c>Demo Window</c>.</param>
/// <param name="Blocks">The number of clicks that the modal blocker took.</param>
/// <param name="Closes">The number of closes of <c>Demo Window</c>.</param>
internal readonly record struct WindowCounts(
    int Opens,
    int Drags,
    int Resizes,
    int Raises,
    int Blocks,
    int Closes);
