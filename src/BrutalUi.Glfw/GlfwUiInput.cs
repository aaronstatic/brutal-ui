using System;
using System.Text;
using Brutal.GlfwApi;
using Brutal.Numerics;
using BrutalUi.Core;
using GlfwApi = Brutal.GlfwApi.Glfw;

namespace BrutalUi.Glfw;

/// <summary>
/// The GLFW input adapter. It converts the pointer, scroll, key, char, drop, and content-scale events of a
/// <see cref="GlfwWindow"/> into the events of <see cref="UiContext"/> and pushes them.
/// </summary>
/// <remarks>
/// <para>
/// The adapter adds one handler to each of nine window events: <see cref="GlfwWindow.OnCursorPos"/>,
/// <see cref="GlfwWindow.OnMouseButton"/>, <see cref="GlfwWindow.OnScroll"/>, <see cref="GlfwWindow.OnCursorEnter"/>,
/// <see cref="GlfwWindow.OnDrop"/>, <see cref="GlfwWindow.OnContentScale"/>, <see cref="GlfwWindow.OnKey"/>,
/// <see cref="GlfwWindow.OnChar"/>, and <see cref="GlfwWindow.OnFocus"/>. It does not use
/// <see cref="GlfwWindow.OnCharMods"/>. A key event and a char event have no target. The drain sends them to the
/// focus owner of the context. A focus loss calls <see cref="UiContext.ClearHeldKeys"/> through
/// <see cref="PushFocus(bool)"/>, so no key stays down when the window loses the focus.
/// </para>
/// <para>
/// The ImGui rule: the ImGui <c>GlfwBackend</c> and this adapter both get each key event and each char event. The
/// binding has no consume rule. To give the keyboard to ImGui, set <see cref="KeyboardEnabled"/> to
/// <see langword="false"/> while ImGui wants the keyboard. The pointer events keep no switch.
/// </para>
/// <para>
/// The char limit of the binding: the native char callback of <see cref="GlfwWindow"/> casts the code point to
/// <see cref="ushort"/>. A code point above U+FFFF therefore arrives cut to its low 16 bits, and the adapter cannot
/// restore it. The adapter pushes the code point that it gets and drops a value that is not a Unicode scalar value.
/// </para>
/// <para>
/// Create the adapter on the main thread. GLFW calls the window events on the main thread only, from
/// <c>Glfw.PollEvents</c> or <c>Glfw.WaitEvents</c>. The adapter has no lock.
/// </para>
/// <para>
/// The creation order: <see cref="GlfwWindow"/> sets all of its native GLFW callbacks one time, in its constructor.
/// Its events are managed multicast events. The ImGui <c>GlfwBackend</c> and this adapter only add handlers to these
/// events and set no native callback, so neither replaces the handlers of the other, in each order. The handlers of
/// one event run in the order of the subscriptions. The recommended order is: create the window, then
/// <c>GlfwBackend</c>, then the adapter. Then ImGui gets each event first. Dispose in the opposite order: the adapter,
/// then <c>GlfwBackend</c>, then the window.
/// </para>
/// <para>
/// Dispose the adapter before the window. <see cref="Dispose"/> removes the handlers and disposes the cursor objects
/// of <see cref="ApplyCursor()"/>. A move or a scroll reads the key state of the window, and a destroyed window has
/// no key state.
/// </para>
/// <para>
/// Use one context for each adapter. The adapter keeps the last cursor position of its window. Two adapters on one
/// context push two copies of each event.
/// </para>
/// <para>
/// The position space: the adapter casts the GLFW cursor position to <see cref="float2"/> with no scale. The value is
/// in the screen coordinates of the window, relative to the top-left corner of the content area. This is the display
/// space of ImGui, so the context and ImGui use the same coordinates.
/// </para>
/// <para>
/// The adapter only pushes the events into the ring of the context. <see cref="UiContext.Update(float)"/> drains the
/// ring at its start, before the style pass. Poll the events before the update. A full ring drops its oldest event.
/// </para>
/// <para>
/// The window catches an exception from a handler and gives it to the GLFW exception aggregator. The exception stops
/// the handlers of the same event that come after it. An exception from a handler of
/// <see cref="UiContext.OnFileDrop"/> or <see cref="UiContext.OnContentScale"/> goes this way.
/// </para>
/// <para>
/// The gamepad: <see cref="PollGamepads()"/> writes the full state of the 16 slots into
/// <see cref="UiContext.Input"/>, with the deadzones. <see cref="PollGamepad(int)"/> still returns the buttons of
/// one slot for <c>UiActionMap.PushGamepad</c> of <c>BrutalUi.Framework</c>. Call one poll one time in each frame,
/// after <c>Glfw.PollEvents</c>. The system can hold the Guide button, so the button can stay up. GLFW joystick
/// state is global, so the poll needs no window.
/// </para>
/// <para>
/// The cursor: <see cref="ApplyCursor()"/> sets the OS cursor of the window to <see cref="UiContext.CursorShape"/>.
/// The frame rule: call it one time in each frame, after <see cref="UiContext.Update(float)"/>. It sets the cursor
/// only on a change of the shape. The first request of a shape creates its cursor, also under a hidden window; a
/// missing shape throws nothing and falls back to the four-arrow shape, and that falls back to the default arrow
/// (A8).
/// </para>
/// <para>
/// The ImGui rule: the ImGui <c>GlfwBackend</c> sets the cursor in each <c>NewFrame</c>. A game that runs ImGui on
/// the same window must set <c>io.ConfigFlags |= ImGuiConfigFlags.NoMouseCursorChange;</c>. Otherwise ImGui writes
/// its own cursor back over the resize shape in each frame. The flag stops the ImGui cursor shapes on ImGui windows.
/// A game without the flag gets no exception and no warning (O5), because this package holds no ImGui reference.
/// </para>
/// <para>
/// The limit of other code: the adapter sets the cursor only when the shape changes. A cursor that other code sets
/// on the same window stays until the next change of the shape.
/// </para>
/// <para>
/// The cursor dispose rule: <see cref="Dispose"/> disposes each cursor that the adapter created. Dispose the adapter
/// on the main thread, not in a GLFW callback, before the window and before <c>Glfw.Terminate</c>.
/// </para>
/// </remarks>
public sealed class GlfwUiInput : IDisposable
{
    /// <summary>
    /// The data to create a <see cref="GlfwUiInput"/>.
    /// </summary>
    public struct CreateInfo
    {
        /// <summary>The window that sends the events. The adapter adds its handlers to the events of this window.</summary>
        public required GlfwWindow Window;

        /// <summary>The context that gets the events.</summary>
        public required UiContext Context;
    }

    /// <summary>The GLFW modifier bits that a button event and a key event keep: Shift, Control, Alt, Super, Caps Lock, and Num Lock.</summary>
    private const int ButtonModifierMask = 0x3F;

    /// <summary>The last GLFW joystick id (<c>GLFW_JOYSTICK_LAST</c>).</summary>
    private const int GamepadIdLast = 15;

    /// <summary>The number of GLFW gamepad buttons (<c>GLFW_GAMEPAD_BUTTON_LAST</c> plus 1).</summary>
    private const int GamepadButtonCount = 15;

    /// <summary>The number of GLFW gamepad axes (<c>GLFW_GAMEPAD_AXIS_LAST</c> plus 1).</summary>
    private const int GamepadAxisCount = 6;

    /// <summary>The default <see cref="StickDeadzone"/>.</summary>
    private const float DefaultStickDeadzone = 0.15f;

    /// <summary>The default <see cref="TriggerDeadzone"/>.</summary>
    private const float DefaultTriggerDeadzone = 0.1f;

    /// <summary>The position of a cursor leave. A move to this position hits no element and clears the hover.</summary>
    private static readonly float2 LeavePosition = new(float.NaN, float.NaN);

    /// <summary>The window of the adapter, or <see langword="null"/> for the test seam.</summary>
    private readonly GlfwWindow? _window;

    /// <summary>The handler of <see cref="GlfwWindow.OnCursorPos"/>. The adapter creates it one time.</summary>
    private readonly GlfwCursorPosCallback _onCursorPos;

    /// <summary>The handler of <see cref="GlfwWindow.OnMouseButton"/>. The adapter creates it one time.</summary>
    private readonly GlfwMouseButtonCallback _onMouseButton;

    /// <summary>The handler of <see cref="GlfwWindow.OnScroll"/>. The adapter creates it one time.</summary>
    private readonly GlfwScrollCallback _onScroll;

    /// <summary>The handler of <see cref="GlfwWindow.OnCursorEnter"/>. The adapter creates it one time.</summary>
    private readonly GlfwCursorEnterCallback _onCursorEnter;

    /// <summary>The handler of <see cref="GlfwWindow.OnDrop"/>. The adapter creates it one time.</summary>
    private readonly GlfwDropCallback _onDrop;

    /// <summary>The handler of <see cref="GlfwWindow.OnContentScale"/>. The adapter creates it one time.</summary>
    private readonly GlfwWindowContentScaleCallback _onContentScale;

    /// <summary>The handler of <see cref="GlfwWindow.OnKey"/>. The adapter creates it one time.</summary>
    private readonly GlfwKeyCallback _onKey;

    /// <summary>The handler of <see cref="GlfwWindow.OnChar"/>. The adapter creates it one time.</summary>
    private readonly GlfwCharCallback _onChar;

    /// <summary>The handler of <see cref="GlfwWindow.OnFocus"/>. The adapter creates it one time.</summary>
    private readonly GlfwWindowFocusCallback _onFocus;

    /// <summary>The last cursor position. A button event and a scroll event use it.</summary>
    private float2 _lastCursorPosition;

    /// <summary>Backing field of <see cref="KeyboardEnabled"/>.</summary>
    private bool _keyboardEnabled = true;

    /// <summary>Backing field of <see cref="StickDeadzone"/>.</summary>
    private float _stickDeadzone = DefaultStickDeadzone;

    /// <summary>Backing field of <see cref="TriggerDeadzone"/>.</summary>
    private float _triggerDeadzone = DefaultTriggerDeadzone;

    /// <summary><see langword="true"/> after <see cref="Dispose"/>.</summary>
    private bool _disposed;

    /// <summary>Backing field of <see cref="AppliedCursorShape"/>: the shape the adapter set last.</summary>
    private UiCursorShape _cursorShape;

    /// <summary>
    /// One cursor slot for each shape index 1 to 4. Index 0 stays unused, because the default shape needs no cursor.
    /// A slot holds the created cursor, or <see langword="default"/> when the creation failed.
    /// </summary>
    private readonly GlfwCursor[] _cursors = new GlfwCursor[5];

    /// <summary>
    /// One bit per shape index that a cursor was created for. The bit stands also for a failed creation, so no later
    /// frame calls <c>Glfw.CreateCursor</c> for that shape again.
    /// </summary>
    private int _cursorCreatedMask;

    /// <summary>
    /// Creates the adapter and adds its handlers to the events of the window.
    /// </summary>
    /// <param name="info">The window and the context.</param>
    /// <exception cref="ArgumentNullException">The window or the context of <paramref name="info"/> is null.</exception>
    /// <remarks>
    /// The constructor reads <see cref="GlfwWindow.CursorPos"/> as the first last cursor position. A scroll or a
    /// button event before the first cursor move uses this position.
    /// </remarks>
    public GlfwUiInput(in CreateInfo info)
        : this(RequireContext(in info))
    {
        GlfwWindow window = info.Window;
        _window = window;
        _lastCursorPosition = ToFloat2(window.CursorPos);

        window.OnCursorPos += _onCursorPos;
        window.OnMouseButton += _onMouseButton;
        window.OnScroll += _onScroll;
        window.OnCursorEnter += _onCursorEnter;
        window.OnDrop += _onDrop;
        window.OnContentScale += _onContentScale;
        window.OnKey += _onKey;
        window.OnChar += _onChar;
        window.OnFocus += _onFocus;
    }

    /// <summary>
    /// The test seam. Creates an adapter with no window. It adds no handler and starts at the position (0, 0).
    /// </summary>
    /// <param name="context">The context that gets the events.</param>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    internal GlfwUiInput(UiContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        Context = context;
        _onCursorPos = HandleCursorPos;
        _onMouseButton = HandleMouseButton;
        _onScroll = HandleScroll;
        _onCursorEnter = HandleCursorEnter;
        _onDrop = HandleDrop;
        _onContentScale = HandleContentScale;
        _onKey = HandleKey;
        _onChar = HandleChar;
        _onFocus = HandleFocus;
    }

    /// <summary>
    /// Gets the context that gets the events.
    /// </summary>
    public UiContext Context { get; }

    /// <summary>
    /// Gets or sets a value that tells the adapter to push the key events and the char events. The default is
    /// <see langword="true"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// With <see langword="false"/>, the adapter pushes no key event and no char event. The pointer, scroll, cursor
    /// leave, drop, and content-scale events still go.
    /// </para>
    /// <para>
    /// Use this switch to give the keyboard to ImGui. Set the value before <c>Glfw.PollEvents()</c>, for example
    /// <c>input.KeyboardEnabled = !io.WantCaptureKeyboard;</c>. The adapter reads the value when GLFW calls the
    /// handler.
    /// </para>
    /// <para>
    /// The switch does not keep the key state. A key down before the switch and a key up after it give an element a
    /// key down with no key up. A key down while the value is <see langword="false"/> and a key up after the value
    /// becomes <see langword="true"/> again give a key up with no key down.
    /// </para>
    /// <para>
    /// The switch to <see langword="false"/> calls <see cref="UiContext.ClearHeldKeys"/>. The end of the next drain
    /// releases each held key of <see cref="UiContext.Input"/>, so the state holds no key down. The call touches no
    /// element, so an element still gets a key down with no key up. A write of the same value does nothing, so a
    /// per-frame write clears only on the switch from <see langword="true"/> to <see langword="false"/>. The setter
    /// also calls after <see cref="Dispose"/>, because the call only sets a flag.
    /// </para>
    /// </remarks>
    public bool KeyboardEnabled
    {
        get => _keyboardEnabled;
        set
        {
            if (_keyboardEnabled == value)
            {
                return;
            }

            _keyboardEnabled = value;
            if (!value)
            {
                Context.ClearHeldKeys();
            }
        }
    }

    /// <summary>
    /// Gets or sets the radial deadzone that <see cref="PollGamepads()"/> applies to each stick. The default is
    /// 0.15.
    /// </summary>
    /// <value>The deadzone, from 0 to 1.</value>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The value is <see cref="float.NaN"/> or is outside 0 to 1. The parameter name is <c>value</c>.
    /// </exception>
    /// <remarks>
    /// <see cref="UiGamepadDeadzone.ApplyStick"/> applies the zone: a stick length up to the value reads (0, 0),
    /// and a length above it rescales to the 0 to 1 range. The next <see cref="PollGamepads()"/> call uses the new
    /// value. The setter also works after <see cref="Dispose"/>, because it only sets a field.
    /// </remarks>
    public float StickDeadzone
    {
        get => _stickDeadzone;
        set
        {
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "The deadzone must be from 0 to 1.");
            }

            _stickDeadzone = value;
        }
    }

    /// <summary>
    /// Gets or sets the linear deadzone that <see cref="PollGamepads()"/> applies to each trigger. The default is
    /// 0.1.
    /// </summary>
    /// <value>The deadzone on the 0 to 1 scale, from 0 to 1.</value>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The value is <see cref="float.NaN"/> or is outside 0 to 1. The parameter name is <c>value</c>.
    /// </exception>
    /// <remarks>
    /// <para>
    /// <see cref="UiGamepadDeadzone.ApplyTrigger"/> first maps the GLFW range of -1 to 1 onto 0 to 1, then applies
    /// the zone at the low end of that 0 to 1 scale. The next <see cref="PollGamepads()"/> call uses the new value.
    /// The setter also works after <see cref="Dispose"/>, because it only sets a field.
    /// </para>
    /// <para>
    /// A pad whose mapping holds no trigger gives the GLFW value 0. With the default zone, its trigger then reads
    /// 0.444. Common SDL mappings hold both triggers.
    /// </para>
    /// </remarks>
    public float TriggerDeadzone
    {
        get => _triggerDeadzone;
        set
        {
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "The deadzone must be from 0 to 1.");
            }

            _triggerDeadzone = value;
        }
    }

    /// <summary>
    /// Removes the handlers from the events of the window and disposes each cursor that the adapter created. After
    /// this call, the adapter pushes no event and applies no cursor. A second call does nothing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The cursor rule: GLFW gives a window that holds a destroyed cursor its default arrow. The method disposes each
    /// non-null slot and writes <see langword="default"/> into it, so the slots hold no destroyed handle after the
    /// call.
    /// </para>
    /// <para>
    /// The thread rule: call the method on the main thread, not in a GLFW callback, before the window and before
    /// <c>Glfw.Terminate</c>. <c>GlfwCursor.Dispose</c> is not reentrant from a callback.
    /// </para>
    /// </remarks>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        GlfwWindow? window = _window;
        for (int i = 1; i < _cursors.Length; i++)
        {
            if (!_cursors[i].IsNull())
            {
                _cursors[i].Dispose();
            }

            _cursors[i] = default;
        }

        if (window is null)
        {
            return;
        }

        window.OnCursorPos -= _onCursorPos;
        window.OnMouseButton -= _onMouseButton;
        window.OnScroll -= _onScroll;
        window.OnCursorEnter -= _onCursorEnter;
        window.OnDrop -= _onDrop;
        window.OnContentScale -= _onContentScale;
        window.OnKey -= _onKey;
        window.OnChar -= _onChar;
        window.OnFocus -= _onFocus;
    }

    /// <summary>
    /// Sets the OS cursor of the window to the shape of <see cref="UiContext.CursorShape"/>. Call the method one
    /// time in each frame, after <see cref="UiContext.Update(float)"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The method reads the shape, returns when it equals the last applied shape, and otherwise sets the cursor
    /// through <see cref="GlfwWindow.SetCursor"/>. It sets only on a change, so an unchanged frame calls no GLFW
    /// function beyond the read. The read of the shape and the compare allocate nothing.
    /// </para>
    /// <para>
    /// The first request of a shape creates its cursor and keeps it in a slot. A missing shape throws nothing: the
    /// method clears the GLFW error once and asks for the fallback (A8). The slot of a shape that stays unavailable
    /// holds a null cursor, and setting it gives the window its default arrow.
    /// </para>
    /// <para>
    /// An adapter with no window tracks the shape and makes no GLFW call. After <see cref="Dispose"/>, each call
    /// does nothing.
    /// </para>
    /// </remarks>
    public void ApplyCursor()
    {
        if (_disposed)
        {
            return;
        }

        UiCursorShape shape = Context.CursorShape;
        if (shape == _cursorShape)
        {
            return;
        }

        _cursorShape = shape;
        _window?.SetCursor(CursorFor(shape));
    }

    /// <summary>Gets the shape that the adapter applied last. The tests read it.</summary>
    internal UiCursorShape AppliedCursorShape => _cursorShape;

    /// <summary>
    /// Gives the cursor of a shape, creating it at the first request. The default shape needs no cursor: the result
    /// is <see langword="default"/>, which sets the window back to its default arrow.
    /// </summary>
    /// <param name="shape">The wanted shape.</param>
    /// <returns>The cursor to set, or a null cursor for the default arrow.</returns>
    /// <remarks>
    /// <para>
    /// The creation loop asks for the own standard shape first. For a null cursor it calls
    /// <c>Glfw.GetError</c> one time, which clears the error so the next read of the game does not see it, and asks
    /// for the fallback. After the last candidate the slot holds a null cursor. The mask bit marks the shape as
    /// asked, also for a failed creation, so no later frame calls <c>Glfw.CreateCursor</c> for that shape again.
    /// </para>
    /// </remarks>
    private GlfwCursor CursorFor(UiCursorShape shape)
    {
        if (shape == UiCursorShape.Default)
        {
            return default;
        }

        int index = (int)shape;
        int bit = 1 << index;
        if ((_cursorCreatedMask & bit) != 0)
        {
            return _cursors[index];
        }

        _cursorCreatedMask |= bit;
        GlfwStandardCursor candidate = StandardCursor(shape);
        while (true)
        {
            GlfwCursor cursor = GlfwApi.CreateCursor(candidate);
            if (!cursor.IsNull())
            {
                _cursors[index] = cursor;
                return cursor;
            }

            GlfwApi.GetError(out _);
            if (!TryGetFallback(candidate, out candidate))
            {
                break;
            }
        }

        _cursors[index] = default;
        return default;
    }

    /// <summary>
    /// Maps a cursor shape to its GLFW standard shape. The default shape maps to <see cref="GlfwStandardCursor.Arrow"/>,
    /// which the adapter never asks for.
    /// </summary>
    /// <param name="shape">The wanted shape.</param>
    /// <returns>The standard shape of the cursor.</returns>
    internal static GlfwStandardCursor StandardCursor(UiCursorShape shape)
    {
        return shape switch
        {
            UiCursorShape.ResizeEw => GlfwStandardCursor.ResizeEw,
            UiCursorShape.ResizeNs => GlfwStandardCursor.ResizeNs,
            UiCursorShape.ResizeNwse => GlfwStandardCursor.ResizeNwse,
            UiCursorShape.ResizeNesw => GlfwStandardCursor.ResizeNesw,
            _ => GlfwStandardCursor.Arrow,
        };
    }

    /// <summary>
    /// Gives the fallback for a missing standard shape: <see cref="GlfwStandardCursor.ResizeAll"/>, the four-arrow
    /// shape (A8). <see cref="GlfwStandardCursor.ResizeAll"/> has no fallback, so the chain ends there and the window
    /// keeps its default arrow.
    /// </summary>
    /// <param name="missing">The shape that GLFW could not create.</param>
    /// <param name="next">The fallback shape to ask for next.</param>
    /// <returns><see langword="true"/> when a fallback exists.</returns>
    internal static bool TryGetFallback(GlfwStandardCursor missing, out GlfwStandardCursor next)
    {
        if (missing == GlfwStandardCursor.ResizeAll)
        {
            next = default;
            return false;
        }

        next = GlfwStandardCursor.ResizeAll;
        return true;
    }

    /// <summary>
    /// Reads the buttons of one gamepad and returns them as <see cref="UiGamepadButtons"/>. The game gives the result
    /// to <c>UiActionMap.PushGamepad</c>.
    /// </summary>
    /// <param name="gamepadId">The GLFW joystick id, from 0 (<c>GLFW_JOYSTICK_1</c>) to 15 (<c>GLFW_JOYSTICK_LAST</c>).</param>
    /// <returns>
    /// The buttons that are down. The result is <see cref="UiGamepadButtons.None"/> after <see cref="Dispose"/>, and
    /// when the joystick is absent or has no gamepad mapping.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="gamepadId"/> is below 0 or above 15.</exception>
    /// <remarks>
    /// The method checks the id first, then <see cref="Dispose"/>. An id outside the range throws also after
    /// <see cref="Dispose"/>. The method reads no axis and applies no deadzone; see
    /// <see cref="PollGamepads()"/> for the full state with the deadzones. Call it on the main thread, after
    /// <c>Glfw.PollEvents</c>.
    /// </remarks>
    public UiGamepadButtons PollGamepad(int gamepadId = 0)
    {
        if (gamepadId < 0 || gamepadId > GamepadIdLast)
        {
            throw new ArgumentOutOfRangeException(
                nameof(gamepadId),
                gamepadId,
                "The gamepad id must be from 0 to 15.");
        }

        if (_disposed)
        {
            return UiGamepadButtons.None;
        }

        if (!GlfwApi.GetGamepadState(gamepadId, out GlfwGamepadState state))
        {
            return UiGamepadButtons.None;
        }

        // The binding declares Buttons as a fixed buffer of 15 bytes. The local state is a fixed variable, so no pin is needed.
        unsafe
        {
            return GamepadButtons(new ReadOnlySpan<byte>(state.Buttons, GamepadButtonCount));
        }
    }

    /// <summary>
    /// Reads the 16 gamepad slots, applies the two deadzone settings, and writes each slot through
    /// <see cref="UiContext.SetGamepad(int, in UiGamepadState)"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Call the method one time in each frame, on the main thread, after <c>Glfw.Init</c> and
    /// <c>Glfw.PollEvents</c>, and before <see cref="UiContext.Update(float)"/>. It reads each slot one time and
    /// calls <see cref="UiContext.SetGamepad(int, in UiGamepadState)"/> for each slot, so the pressed and released
    /// edges come from the last poll.
    /// </para>
    /// <para>
    /// An absent joystick and a joystick with no gamepad mapping give a <c>default</c> state: not connected, no
    /// button, and six axes of 0. After <see cref="Dispose"/>, each call writes <c>default</c> into each slot and
    /// makes no GLFW call, so a held button gets one released edge. The method raises no hot-plug event.
    /// </para>
    /// <para>The call allocates nothing. It does not change <see cref="PollGamepad(int)"/>.</para>
    /// </remarks>
    public void PollGamepads()
    {
        for (int id = 0; id <= GamepadIdLast; id++)
        {
            UiGamepadState state = default;
            if (!_disposed && GlfwApi.GetGamepadState(id, out GlfwGamepadState raw))
            {
                // The binding declares Buttons and Axes as fixed buffers. The local raw is a fixed variable, so no pin is needed.
                unsafe
                {
                    state = GamepadState(
                        new ReadOnlySpan<byte>(raw.Buttons, GamepadButtonCount),
                        new ReadOnlySpan<float>(raw.Axes, GamepadAxisCount),
                        _stickDeadzone,
                        _triggerDeadzone);
                }
            }

            Context.SetGamepad(id, in state);
        }
    }

    /// <summary>
    /// Converts the button values of a GLFW gamepad state. A button with the value
    /// <see cref="GlfwButtonAction.Press"/> sets the bit <c>1 &lt;&lt; i</c> for its index <c>i</c>.
    /// </summary>
    /// <param name="buttons">
    /// The button values, one for each GLFW gamepad button, in the order of the GLFW button indices. The method reads
    /// the first 15 values and ignores the others.
    /// </param>
    /// <returns>The buttons that are down.</returns>
    internal static UiGamepadButtons GamepadButtons(ReadOnlySpan<byte> buttons)
    {
        int count = Math.Min(buttons.Length, GamepadButtonCount);
        int bits = 0;
        for (int i = 0; i < count; i++)
        {
            if (buttons[i] == (byte)GlfwButtonAction.Press)
            {
                bits |= 1 << i;
            }
        }

        return (UiGamepadButtons)bits;
    }

    /// <summary>
    /// Converts the button and axis values of one GLFW gamepad state into a <see cref="UiGamepadState"/>, and
    /// applies the two deadzones.
    /// </summary>
    /// <param name="buttons">The button values, one for each GLFW gamepad button. See <see cref="GamepadButtons"/>.</param>
    /// <param name="axes">
    /// The axis values, in the axis order of <see cref="UiGamepadAxis"/>: values 0 and 1 are the left stick, values
    /// 2 and 3 are the right stick, and values 4 and 5 are the triggers.
    /// </param>
    /// <param name="stickDeadzone">The radial deadzone for the sticks, from 0 to 1.</param>
    /// <param name="triggerDeadzone">The linear deadzone for the triggers, from 0 to 1.</param>
    /// <returns>A connected state with the converted buttons and the six stored axis values.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="axes"/> holds fewer than six values. The parameter name is <c>axes</c>.
    /// </exception>
    /// <remarks>
    /// The method calls <see cref="UiGamepadDeadzone.ApplyStick"/> for each stick and
    /// <see cref="UiGamepadDeadzone.ApplyTrigger"/> for each trigger. It writes the six results into a stack buffer,
    /// so the call allocates nothing.
    /// </remarks>
    internal static UiGamepadState GamepadState(
        ReadOnlySpan<byte> buttons, ReadOnlySpan<float> axes, float stickDeadzone, float triggerDeadzone)
    {
        if (axes.Length < GamepadAxisCount)
        {
            throw new ArgumentException("The axes span must hold six values.", nameof(axes));
        }

        UiGamepadButtons bits = GamepadButtons(buttons);
        float2 left = UiGamepadDeadzone.ApplyStick(new float2(axes[0], axes[1]), stickDeadzone);
        float2 right = UiGamepadDeadzone.ApplyStick(new float2(axes[2], axes[3]), stickDeadzone);
        float leftTrigger = UiGamepadDeadzone.ApplyTrigger(axes[4], triggerDeadzone);
        float rightTrigger = UiGamepadDeadzone.ApplyTrigger(axes[5], triggerDeadzone);

        Span<float> values = stackalloc float[GamepadAxisCount];
        values[0] = left.X;
        values[1] = left.Y;
        values[2] = right.X;
        values[3] = right.Y;
        values[4] = leftTrigger;
        values[5] = rightTrigger;

        return new UiGamepadState(bits, values);
    }

    /// <summary>
    /// Pushes a <see cref="UiEventType.PointerMove"/> with no target and stores the position as the last cursor
    /// position.
    /// </summary>
    /// <param name="position">The cursor position in the coordinates of the context.</param>
    /// <param name="modifiers">The modifier keys that are down.</param>
    /// <param name="timestamp">The time of the event, in seconds.</param>
    internal void PushCursorMove(float2 position, UiModifiers modifiers, double timestamp)
    {
        if (_disposed)
        {
            return;
        }

        _lastCursorPosition = position;
        Context.PushEvent(new PointerEvent
        {
            Header = new UiEventHeader(UiEventType.PointerMove, timestamp, null),
            Position = position,
            Button = PointerButton.Left,
            Modifiers = modifiers,
        });
    }

    /// <summary>
    /// Pushes a <see cref="UiEventType.PointerDown"/> for a press or a <see cref="UiEventType.PointerUp"/> for a
    /// release, with no target, at the last cursor position.
    /// </summary>
    /// <param name="button">The GLFW button value. The method casts it to <see cref="PointerButton"/> with no table.</param>
    /// <param name="press"><see langword="true"/> for a press, <see langword="false"/> for a release.</param>
    /// <param name="modifiers">The modifier keys that are down.</param>
    /// <param name="timestamp">The time of the event, in seconds.</param>
    internal void PushButton(int button, bool press, UiModifiers modifiers, double timestamp)
    {
        if (_disposed)
        {
            return;
        }

        UiEventType type = press ? UiEventType.PointerDown : UiEventType.PointerUp;
        Context.PushEvent(new PointerEvent
        {
            Header = new UiEventHeader(type, timestamp, null),
            Position = _lastCursorPosition,
            Button = (PointerButton)button,
            Modifiers = modifiers,
        });
    }

    /// <summary>
    /// Pushes a <see cref="UiEventType.Scroll"/> with no target at the last cursor position.
    /// </summary>
    /// <param name="delta">The scroll amount on the x axis and the y axis, as GLFW gives it.</param>
    /// <param name="modifiers">The modifier keys that are down.</param>
    /// <param name="timestamp">The time of the event, in seconds.</param>
    internal void PushScroll(float2 delta, UiModifiers modifiers, double timestamp)
    {
        if (_disposed)
        {
            return;
        }

        Context.PushEvent(new ScrollEvent
        {
            Header = new UiEventHeader(UiEventType.Scroll, timestamp, null),
            Position = _lastCursorPosition,
            Delta = delta,
            Modifiers = modifiers,
        });
    }

    /// <summary>
    /// Pushes a <see cref="UiEventType.PointerMove"/> at (NaN, NaN) for a cursor leave. The move hits no element, so
    /// the drain clears the hover. The last cursor position becomes (NaN, NaN).
    /// </summary>
    /// <param name="timestamp">The time of the event, in seconds.</param>
    internal void PushCursorLeave(double timestamp)
    {
        PushCursorMove(LeavePosition, UiModifiers.None, timestamp);
    }

    /// <summary>
    /// Calls <see cref="UiContext.RaiseFileDrop(ReadOnlySpan{string})"/> at once with the paths of a drop.
    /// </summary>
    /// <param name="paths">The paths of the dropped files.</param>
    internal void PushFileDrop(ReadOnlySpan<string> paths)
    {
        if (_disposed)
        {
            return;
        }

        Context.RaiseFileDrop(paths);
    }

    /// <summary>
    /// Calls <see cref="UiContext.RaiseContentScale(float2)"/> at once with the new content scale.
    /// </summary>
    /// <param name="scale">The new content scale of the window.</param>
    internal void PushContentScale(float2 scale)
    {
        if (_disposed)
        {
            return;
        }

        Context.RaiseContentScale(scale);
    }

    /// <summary>
    /// Pushes a <see cref="UiEventType.KeyDown"/> for a press or a repeat, or a <see cref="UiEventType.KeyUp"/> for a
    /// release, with no target. The drain sends it to the focus owner.
    /// </summary>
    /// <remarks>
    /// The method returns at once after <see cref="Dispose"/> or when <see cref="KeyboardEnabled"/> is
    /// <see langword="false"/>. <see cref="KeyEvent.IsRepeat"/> is <see langword="true"/> only for a key down with
    /// <paramref name="repeat"/>.
    /// </remarks>
    /// <param name="key">The GLFW key value. The method keeps it with no table, also for the unknown key (-1).</param>
    /// <param name="scanCode">The system-specific scan code of the key.</param>
    /// <param name="down"><see langword="true"/> for a press or a repeat, <see langword="false"/> for a release.</param>
    /// <param name="repeat"><see langword="true"/> for a repeat.</param>
    /// <param name="modifiers">The modifier keys that are down.</param>
    /// <param name="timestamp">The time of the event, in seconds.</param>
    internal void PushKey(int key, int scanCode, bool down, bool repeat, UiModifiers modifiers, double timestamp)
    {
        if (_disposed || !KeyboardEnabled)
        {
            return;
        }

        UiEventType type = down ? UiEventType.KeyDown : UiEventType.KeyUp;
        Context.PushEvent(new KeyEvent
        {
            Header = new UiEventHeader(type, timestamp, null),
            Key = key,
            ScanCode = scanCode,
            Modifiers = modifiers,
            IsRepeat = down && repeat,
        });
    }

    /// <summary>
    /// Pushes a <see cref="UiEventType.Char"/> with no target. The drain sends it to the focus owner.
    /// </summary>
    /// <remarks>
    /// The method returns at once after <see cref="Dispose"/>, when <see cref="KeyboardEnabled"/> is
    /// <see langword="false"/>, or when <paramref name="codePoint"/> is not a Unicode scalar value: a surrogate
    /// (U+D800 to U+DFFF) or a value above U+10FFFF.
    /// </remarks>
    /// <param name="codePoint">The Unicode code point.</param>
    /// <param name="timestamp">The time of the event, in seconds.</param>
    internal void PushChar(uint codePoint, double timestamp)
    {
        if (_disposed || !KeyboardEnabled || !Rune.IsValid(codePoint))
        {
            return;
        }

        Context.PushEvent(new CharEvent
        {
            Header = new UiEventHeader(UiEventType.Char, timestamp, null),
            CodePoint = codePoint,
        });
    }

    /// <summary>
    /// Calls <see cref="UiContext.ClearHeldKeys"/> for a window focus loss. A focus gain does nothing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The method returns at once after <see cref="Dispose"/> and for a focus gain. The focus handler calls it with
    /// the value of the focus event, converted to <see langword="bool"/>.
    /// </para>
    /// <para>
    /// The call sets a clear request only. The end of the next drain releases each held key of
    /// <see cref="UiContext.Input"/> (see <see cref="UiContext.ClearHeldKeys"/>). GLFW sends synthetic key releases
    /// after the focus callback. Those events walk as before and clear their down bits, so a key gets no second
    /// release.
    /// </para>
    /// </remarks>
    /// <param name="focused">
    /// <see langword="true"/> when the window gains the input focus, <see langword="false"/> when it loses the focus.
    /// </param>
    internal void PushFocus(bool focused)
    {
        if (_disposed || focused)
        {
            return;
        }

        Context.ClearHeldKeys();
    }

    /// <summary>Checks the window and the context of the create info and returns the context.</summary>
    /// <param name="info">The create info.</param>
    /// <returns>The context of <paramref name="info"/>.</returns>
    /// <exception cref="ArgumentNullException">The window or the context is null.</exception>
    private static UiContext RequireContext(in CreateInfo info)
    {
        if (info.Window is null)
        {
            throw new ArgumentNullException(nameof(info), "The window of the create info is null.");
        }

        if (info.Context is null)
        {
            throw new ArgumentNullException(nameof(info), "The context of the create info is null.");
        }

        return info.Context;
    }

    /// <summary>Casts a GLFW position or offset to <see cref="float2"/> with no scale.</summary>
    /// <param name="value">The GLFW value.</param>
    /// <returns>The value as <see cref="float2"/>.</returns>
    private static float2 ToFloat2(double2 value)
    {
        return new float2((float)value.X, (float)value.Y);
    }

    /// <summary>
    /// Reads the modifier keys from the key state of the window: the left and right Shift, Control, Alt, and Super
    /// keys. The key state has no lock state, so the result never holds Caps Lock or Num Lock.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <returns>The modifier keys that are down.</returns>
    private static UiModifiers ReadModifiers(GlfwWindow window)
    {
        UiModifiers modifiers = UiModifiers.None;
        if (IsDown(window, GlfwKey.LeftShift) || IsDown(window, GlfwKey.RightShift))
        {
            modifiers |= UiModifiers.Shift;
        }

        if (IsDown(window, GlfwKey.LeftControl) || IsDown(window, GlfwKey.RightControl))
        {
            modifiers |= UiModifiers.Control;
        }

        if (IsDown(window, GlfwKey.LeftAlt) || IsDown(window, GlfwKey.RightAlt))
        {
            modifiers |= UiModifiers.Alt;
        }

        if (IsDown(window, GlfwKey.LeftSuper) || IsDown(window, GlfwKey.RightSuper))
        {
            modifiers |= UiModifiers.Super;
        }

        return modifiers;
    }

    /// <summary>Returns <see langword="true"/> when the key is down in the window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when GLFW reports a press for the key.</returns>
    private static bool IsDown(GlfwWindow window, GlfwKey key)
    {
        return window.GetKey(key) == GlfwKeyAction.Press;
    }

    /// <summary>Converts a cursor move and pushes it.</summary>
    /// <param name="window">The window that sends the event.</param>
    /// <param name="pos">The cursor position in screen coordinates.</param>
    private void HandleCursorPos(GlfwWindow window, double2 pos)
    {
        PushCursorMove(ToFloat2(pos), ReadModifiers(window), GlfwApi.Time);
    }

    /// <summary>Converts a button press or release and pushes it.</summary>
    /// <param name="window">The window that sends the event.</param>
    /// <param name="button">The GLFW button.</param>
    /// <param name="action">The press or the release.</param>
    /// <param name="mods">The GLFW modifier bits.</param>
    private void HandleMouseButton(GlfwWindow window, GlfwMouseButton button, GlfwButtonAction action, GlfwModifier mods)
    {
        PushButton((int)button, action == GlfwButtonAction.Press, ButtonModifiers(mods), GlfwApi.Time);
    }

    /// <summary>
    /// Converts the GLFW modifier bits of a button event or a key event: the cast keeps the bits <c>0x3F</c> and uses
    /// no table.
    /// </summary>
    /// <param name="mods">The GLFW modifier bits.</param>
    /// <returns>The modifier keys.</returns>
    internal static UiModifiers ButtonModifiers(GlfwModifier mods)
    {
        return (UiModifiers)((int)mods & ButtonModifierMask);
    }

    /// <summary>Converts a scroll and pushes it.</summary>
    /// <param name="window">The window that sends the event.</param>
    /// <param name="offset">The GLFW scroll offset.</param>
    private void HandleScroll(GlfwWindow window, double2 offset)
    {
        PushScroll(ToFloat2(offset), ReadModifiers(window), GlfwApi.Time);
    }

    /// <summary>Pushes a cursor leave when the cursor leaves the content area. An enter does nothing.</summary>
    /// <param name="window">The window that sends the event.</param>
    /// <param name="entered"><see langword="true"/> for an enter, <see langword="false"/> for a leave.</param>
    private void HandleCursorEnter(GlfwWindow window, bool entered)
    {
        if (!entered)
        {
            PushCursorLeave(GlfwApi.Time);
        }
    }

    /// <summary>Gives the paths of a drop to the context.</summary>
    /// <param name="window">The window that sends the event.</param>
    /// <param name="count">The number of paths.</param>
    /// <param name="paths">The paths. The window creates a new array for each drop.</param>
    private void HandleDrop(GlfwWindow window, int count, string[] paths)
    {
        int length = Math.Clamp(count, 0, paths.Length);
        PushFileDrop(new ReadOnlySpan<string>(paths, 0, length));
    }

    /// <summary>Gives a new content scale to the context.</summary>
    /// <param name="window">The window that sends the event.</param>
    /// <param name="scale">The new content scale.</param>
    private void HandleContentScale(GlfwWindow window, float2 scale)
    {
        PushContentScale(scale);
    }

    /// <summary>
    /// Converts a key press, repeat, or release and pushes it. The key casts to <see cref="int"/> with no table, also
    /// for <see cref="GlfwKey.Unknown"/>.
    /// </summary>
    /// <param name="window">The window that sends the event.</param>
    /// <param name="key">The GLFW key.</param>
    /// <param name="scancode">The system-specific scan code.</param>
    /// <param name="action">The press, the repeat, or the release.</param>
    /// <param name="mods">The GLFW modifier bits.</param>
    private void HandleKey(GlfwWindow window, GlfwKey key, int scancode, GlfwKeyAction action, GlfwModifier mods)
    {
        KeyArgs(action, out bool down, out bool repeat);
        PushKey((int)key, scancode, down, repeat, ButtonModifiers(mods), GlfwApi.Time);
    }

    /// <summary>
    /// Converts a GLFW key action: <see cref="GlfwKeyAction.Release"/> gives a key up,
    /// <see cref="GlfwKeyAction.Press"/> gives a key down, and <see cref="GlfwKeyAction.Repeat"/> gives a key down with
    /// the repeat flag. The method allocates nothing.
    /// </summary>
    /// <param name="action">The press, the repeat, or the release.</param>
    /// <param name="down"><see langword="true"/> for a key down, <see langword="false"/> for a key up.</param>
    /// <param name="repeat"><see langword="true"/> when the system repeats a held key.</param>
    internal static void KeyArgs(GlfwKeyAction action, out bool down, out bool repeat)
    {
        down = action != GlfwKeyAction.Release;
        repeat = action == GlfwKeyAction.Repeat;
    }

    /// <summary>Converts a char and pushes it.</summary>
    /// <param name="window">The window that sends the event.</param>
    /// <param name="codepoint">The code point. The binding cuts a value above U+FFFF to 16 bits.</param>
    private void HandleChar(GlfwWindow window, uint codepoint)
    {
        PushChar(codepoint, GlfwApi.Time);
    }

    /// <summary>
    /// Converts a focus change and pushes it. The method maps <see cref="GlfwFocusEvent.GainFocus"/> to
    /// <see langword="true"/> and every other value to <see langword="false"/>.
    /// </summary>
    /// <param name="window">The window that gains or loses the input focus.</param>
    /// <param name="focusEvent">The focus event.</param>
    private void HandleFocus(GlfwWindow window, GlfwFocusEvent focusEvent)
    {
        PushFocus(focusEvent == GlfwFocusEvent.GainFocus);
    }
}
