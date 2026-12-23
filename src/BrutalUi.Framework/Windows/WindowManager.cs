using System;
using System.Text;
using Brutal.Numerics;
using BrutalUi.Core;

namespace BrutalUi.Framework;

/// <summary>
/// The owner of the windows: it registers a <see cref="WindowDefinition"/>, opens and closes the window above the
/// panels, and brings a window to the front on a press.
/// </summary>
/// <remarks>
/// <para>
/// The layer rule: the constructor adds one root to the context, the window layer. The layer covers the viewport, it
/// carries the class <c>window-layer</c>, and it is not pickable, so a press next to each window reaches the panels
/// and the game. <see cref="UiManager"/> keeps its layout root below the layer. A root that the game adds after the
/// layer stays above it. The layer lives as long as the manager, and there is no detach. One <see cref="UiManager"/>
/// has one window manager. The viewport of the context must be finite: an unlimited
/// <see cref="UiContext.ViewportSize"/> (<c>NaN</c>) gives a root with an auto size the size of its content, and the
/// absolute windows give the layer no size. The layer is then 0 x 0, and <see cref="WindowChrome"/> clamps each
/// window to (0, 0), so a drag cannot move it. Set a finite viewport.
/// </para>
/// <para>
/// The stack rule: the open windows form a stack, and the front window is the last one. The manager keeps each
/// window that is not modal first and each modal window after them. The children of the layer are the shown windows
/// in the order of the stack, plus the blocker directly below the front-most shown modal window.
/// <see cref="Open(ReadOnlySpan{byte})"/> puts a window at the front of its group: a modal window goes last, and
/// another window goes below every modal window, also when the window is open already. A press of each pointer
/// button on a window, or on an element in it, brings the window to the front of its group. The layer reads the
/// press in the capture phase and does not stop it. Thus the press still reaches its target, a drag can start with
/// the same press, and a handler in the window cannot stop the raise. A raise is no join: each window keeps its
/// style and its tweens. A raise and a close of a hidden open window change the stack only, and a window that comes
/// back keeps its place in the stack.
/// </para>
/// <para>
/// The mode rule: the mode list of a definition names the modes that show the window. An empty list means each
/// mode. The mode diff of <see cref="UiManager"/> runs a window step: it hides each open window that does not list
/// the new mode, and it shows each open window that lists it, at its place in the stack. One private method orders
/// the children of the layer, and the mode step, an open, a raise, and a close all call it. The step runs no factory
/// and reports nothing, and it opens and closes no window. So <see cref="IsOpen(ReadOnlySpan{byte})"/> tells the
/// recorded state: a window that the mode hides is open while <see cref="IsShown(ReadOnlySpan{byte})"/> is
/// <see langword="false"/>. A modal window that the mode hides blocks nothing, so <see cref="HasModal"/> follows the
/// shown windows. Before the first mode the mode index is -1 (A7): a window with no list can show, and a window with
/// a list stays hidden until a mode change lists it.
/// </para>
/// <para>
/// The modal rule: a window whose <see cref="WindowDefinition.Modal"/> is <see langword="true"/> shows above every
/// other window, and no press passes it. The manager builds one blocker element in the constructor and gives it the
/// class <c>window-blocker</c>. While a modal window shows, the layer holds the blocker directly below the front-most
/// shown modal window, and the blocker covers the layer. The blocker is pickable, so a press hits it: it reaches no
/// window below it, no panel, and no game element below the layer, and it calls no
/// <see cref="UiContext.OnUnhandledInput"/> handler. The blocker joins the layer only while a modal window shows, so
/// a game with no modal window sees the same children as before. A press on the blocker starts no raise, because the
/// blocker is a child of the layer and is no <see cref="WindowChrome"/>. <see cref="HasModal"/> tells whether a
/// modal window shows. A sheet rule may give the blocker a fill, such as a dimmed background, and no rule is needed:
/// with no rule the blocker paints nothing and still blocks. The blocker sits in the layer, so a root that the game
/// adds above the layer keeps its pointer input.
/// </para>
/// <para>
/// Three limits of the blocker stand. The first drain: the hit test reads the last layout, so before its first layout
/// the blocker has no rect, and a pointer event of the same drain, or of the first drain after an open that runs
/// between two updates, can still reach an element below. A later open has the rect of the last layout. The style:
/// a rule with <c>opacity: 0</c> on <c>window-blocker</c> makes the blocker pass presses, as for each element; use
/// the alpha of its background color instead. The box: the manager sets the position, the size, both maximum sizes,
/// the margin, and the display of the blocker inline, so no rule shrinks it or removes it, and the blocker covers the
/// layer only, so the viewport must be finite, as the layer rule states.
/// </para>
/// <para>
/// The focus rule: while a modal window shows, the manager sets <see cref="UiContext.InputScope"/> to the front-most
/// one, so Tab, <see cref="UiContext.SetFocus(Element)"/>, and a press cannot move the keyboard focus out of it. A
/// press on the blocker keeps the focus. When the first modal window shows, the manager keeps the element that holds
/// the focus. When no modal window shows any more, that element gets the focus back. When it cannot take the focus,
/// for example because it is disabled or removed, no element holds the focus. A mode that hides the last shown
/// dialog ends the return of the base focus. The mode swap takes the panel out of the tree, so the later close finds
/// no base element and gives no focus back. When a dialog loses the top to a higher dialog, the manager saves its
/// focus element. When the top dialog closes, or its mode hides it, the lower dialog gets the scope and its saved
/// element back. A lower dialog with no saved element, or with a saved element that cannot take the focus, gets none
/// back, and no element holds the focus. A close discards the saved element, so the next open starts at the first
/// element of the content. A mode hide keeps it, so the dialog returns with its focus. A raise of a lower dialog
/// moves the focus to that dialog and saves the focus of the old top, so the two dialogs keep their own elements
/// while they swap. A window that is not modal changes no focus. The manager owns
/// <see cref="UiContext.InputScope"/>, so a game with modal windows does not write it.
/// </para>
/// <para>
/// The first focus, for the author of a dialog: the first show after a close gives the focus to the first focusable
/// element of the content, and Enter right after the open clicks it when it is a button. So put the safe button
/// first, or call
/// <see cref="UiContext.SetFocus(Element)"/> after the open or in <see cref="OpenChanged"/> for another start. A
/// widget such as <see cref="Button"/> is focusable. A plain <see cref="Element"/> is not focusable until the game
/// sets <see cref="Element.IsFocusable"/>. When the content has no focusable element, the close button gets the
/// focus. With no close button, no element holds it from the second update on.
/// </para>
/// <para>
/// The gate rule: while <see cref="HasModal"/> is <see langword="true"/>, both values of
/// <see cref="UiContext.RoutingGate"/> are <see langword="true"/>, and the pointer and the keys of
/// <see cref="UiContext.GameInput"/> are empty after the next <see cref="UiContext.Update(float)"/>. A command that a
/// <see cref="UiActionMap"/> maps to a key or a gamepad button still runs, and a key that no element of the window
/// handles still reaches <see cref="UiContext.OnUnhandledInput"/>. A game that wants to stop its own commands reads
/// <see cref="HasModal"/>. The manager owns no key. For a close by Escape, bind the key to the command
/// <c>window.close.</c> plus the window name.
/// </para>
/// <para>
/// Four limits of the focus stand. The hidden first element: the first open runs before the style pass, so an
/// element that a sheet hides can take the first focus. The second <see cref="UiContext.Update(float)"/> after the
/// open moves the focus to the first shown element of the window that accepts it, which can be the close button.
/// The hidden window: a window that its style hides at the start of a drain, for example with opacity 0 before a
/// fade, loses its focus. Call <see cref="UiContext.SetFocus(Element)"/> when the window shows, or start the fade
/// above opacity 0. The char of the key: a letter key or Space that opens or closes a window can send its char of the
/// same drain to a
/// <see cref="TextField"/> that gets the focus. The key of the close: when a key press closes the window and no
/// element gets the focus back, <see cref="UiContext.GameInput"/> holds that key in the same
/// <see cref="UiContext.Update(float)"/>, because the drain reads the gate at its end.
/// </para>
/// <para>
/// The keep rule: one window has one <see cref="WindowChrome"/> for its life. <see cref="Register(WindowDefinition)"/>
/// builds it, and the first <see cref="Open(ReadOnlySpan{byte})"/> puts the content root of the panel in it. The
/// element holds the content, the position, and the size. The manager reads the position and the size of the definition
/// at register, and a state read and a reset read them again. A closed or hidden window is in no root tree, so
/// <see cref="UiContext.RefreshLocalizedText"/> does not reach it. After a locale change, call the method again when
/// the window shows.
/// </para>
/// <para>
/// The state rule: the manager writes and reads the window state as UTF-8 text through <see cref="WriteState"/>,
/// <see cref="ReadState"/>, <see cref="HasStateChanged"/>, <see cref="ResetPlacement(ReadOnlySpan{byte})"/>, and
/// <see cref="ResetAllPlacements"/>. The text holds the position, the set size, and the open state of each window,
/// and its first line names the version. The game owns the file: the manager opens no file of its own and
/// allocates nothing in the write. The game reads at load, after the last <see cref="Register(WindowDefinition)"/>,
/// and writes at a save time that the game picks.
/// </para>
/// <para>
/// The report rule: the manager reports each change of the open state through <see cref="OpenChanged"/>. A call that
/// changes nothing reports nothing. The manager changes the state and the tree before the call, so a handler can
/// open, close, or toggle every window, also the reported one. Add a handler with <c>+=</c> at build time.
/// </para>
/// <para>
/// The guard rule: a binding handler must not create a window manager, must not open, close, or toggle a
/// window, and must not call <see cref="ReadState"/>, because the binding pass holds a span over the child lists.
/// A panel factory or an action map that runs inside the mode diff must not do this and must not register a
/// window. Each such call throws <see cref="InvalidOperationException"/> before a change, also when the call would
/// change nothing. An open also throws before a change when the context holds the element of the window as a
/// root. Open the window from a command, an input handler, or the game loop.
/// </para>
/// <para>
/// The build-time rule: the first <see cref="Open(ReadOnlySpan{byte})"/> of a window runs the factory of its panel, and
/// the factory allocates. A game that wants no factory in a frame calls <see cref="PanelController.EnsureRoot"/> at
/// build time. <see cref="Register(WindowDefinition)"/> also allocates, so use it at build time. An open of a window
/// with a built root and a raise allocate nothing after warm-up.
/// </para>
/// <para>
/// The manager runs on the UI thread and has no thread guard, as <see cref="UiManager"/> has none.
/// </para>
/// </remarks>
public sealed partial class WindowManager
{
    /// <summary>The message of a null <see cref="CreateInfo.Ui"/>.</summary>
    private const string NullUiMessage = "The Ui of the WindowManager.CreateInfo must not be null.";

    /// <summary>The message of a call from a binding handler.</summary>
    private const string BindingMessage =
        "A binding handler must not create a window manager and must not open, close, or toggle a window.";

    /// <summary>The message of a call inside the mode diff.</summary>
    private const string ApplyingMessage = "A window manager must not change during the mode diff.";

    /// <summary>The message of a <see langword="null"/> window definition.</summary>
    private const string NullWindowMessage = "The window definition of Register must not be null.";

    /// <summary>The message of a window name that the manager holds.</summary>
    private const string DuplicateWindowMessage = "The manager already holds a window with this name.";

    /// <summary>The message of a panel name of a window that the <see cref="UiManager"/> cannot resolve.</summary>
    private const string UnknownPanelMessage = "A window names a panel that the UiManager has not registered.";

    /// <summary>The message of a panel of a window that a registered mode holds.</summary>
    private const string ModeHoldsPanelMessage =
        "A registered mode holds the panel of this window. Put the panel in one window or in one mode slot.";

    /// <summary>The message of a panel of a window that another window holds.</summary>
    private const string WindowHoldsPanelMessage =
        "Another window holds the panel of this window. Give each window its own panel.";

    /// <summary>The message of a mode name of a window that the <see cref="UiManager"/> cannot resolve.</summary>
    private const string UnknownModeMessage = "A window names a mode that the UiManager has not registered.";

    /// <summary>The message of a command name of a window that the <see cref="CommandRegistry"/> holds.</summary>
    private const string CommandClashMessage =
        "The command registry already holds an open, close, or toggle command for this window name.";

    /// <summary>The message of a window name that the manager cannot resolve.</summary>
    private const string UnknownWindowMessage = "No registered window holds the name.";

    /// <summary>The message of an open of a window whose element a <see cref="UiContext"/> holds as a root.</summary>
    private const string ChromeIsRootMessage =
        "The element of the window is a root of the UiContext. The manager owns it, so do not add it as a root.";

    /// <summary>The class of the window layer.</summary>
    private static readonly ClassId s_layerClass = ClassName.Intern("window-layer");

    /// <summary>The class of the blocker that covers the layer under a modal window.</summary>
    private static readonly ClassId s_blockerClass = ClassName.Intern("window-blocker");

    /// <summary>The handler of the open command of a window. The target is the entry of the window.</summary>
    private static readonly CommandHandler s_open = static target =>
    {
        WindowEntry entry = (WindowEntry)target!;
        entry.Owner.Open(entry);
    };

    /// <summary>The handler of the close command of a window. The target is the entry of the window.</summary>
    private static readonly CommandHandler s_close = static target =>
    {
        WindowEntry entry = (WindowEntry)target!;
        entry.Owner.Close(entry);
    };

    /// <summary>The handler of the toggle command of a window. The target is the entry of the window.</summary>
    private static readonly CommandHandler s_toggle = static target =>
    {
        WindowEntry entry = (WindowEntry)target!;
        entry.Owner.Toggle(entry);
    };

    /// <summary>One registered window. It is a class, so an entry stays valid when an array grows.</summary>
    private sealed class WindowEntry
    {
        /// <summary>The manager that holds the entry.</summary>
        public required WindowManager Owner;

        /// <summary>The definition of the window.</summary>
        public required WindowDefinition Definition;

        /// <summary>The controller of the content panel.</summary>
        public required PanelController Panel;

        /// <summary>The one element of the window.</summary>
        public required WindowChrome Chrome;

        /// <summary>
        /// The indexes of the modes that the window opens in, from <see cref="UiManager.FindMode"/>. An empty array
        /// means each mode.
        /// </summary>
        public required int[] Modes;

        /// <summary><see langword="true"/> while <see cref="_open"/> holds the entry.</summary>
        public bool IsOpen;

        /// <summary>
        /// The element that held the focus while the entry was the top window. <see cref="SetTop"/> saves it when the
        /// entry loses the top and stays open, and a return to the top takes it back. <see cref="Close(WindowEntry)"/>
        /// discards it, and a return consumes it.
        /// </summary>
        public Element? LastFocus;

        /// <summary>
        /// <see langword="true"/> after the entry first shows as the top window, until <see cref="Close(WindowEntry)"/>.
        /// A first top takes the first focusable element of its content, and a returning top takes
        /// <see cref="LastFocus"/>.
        /// </summary>
        public bool WasTop;

        /// <summary>The position of the last register, write, or read.</summary>
        public float2 SavedPosition;

        /// <summary>
        /// The set size of the same time. A component of 0 means that the axis has no set value.
        /// </summary>
        public float2 SavedSize;

        /// <summary>The open state of the same time.</summary>
        public bool SavedOpen;
    }

    /// <summary>
    /// The one root of the manager. Its children are the shown windows of <see cref="_open"/>, in the same order, plus
    /// <see cref="_blocker"/> directly below the front-most shown modal window.
    /// </summary>
    private readonly Element _layer;

    /// <summary>
    /// The one blocker element of the manager. It covers the layer while a modal window shows. The constructor builds
    /// it, and <see cref="Arrange"/> moves it in and out of the layer.
    /// </summary>
    private readonly Element _blocker;

    /// <summary>
    /// The front-most shown modal window, or <see langword="null"/> when no modal window shows. Only
    /// <see cref="SetTop"/> writes it.
    /// </summary>
    private WindowEntry? _top;

    /// <summary>
    /// The element that held the focus when the first modal window showed. It gets the focus back when no modal window
    /// shows. The value is <see langword="null"/> while no modal window shows, or when no element held the focus.
    /// </summary>
    private Element? _baseFocus;

    /// <summary>
    /// The close handler of each chrome of this manager. The constructor creates the delegate one time.
    /// </summary>
    private readonly Action<WindowChrome> _closeRequested;

    /// <summary>The windows in the order of register.</summary>
    private WindowEntry[] _entries = [];

    /// <summary>The count of used entries.</summary>
    private int _count;

    /// <summary>
    /// The open windows in stack order, the front window last. The array has the length of <see cref="_entries"/>, so
    /// an open never grows it.
    /// </summary>
    private WindowEntry[] _open = [];

    /// <summary>The count of open windows.</summary>
    private int _openCount;

    /// <summary>
    /// Creates a window manager, builds the blocker, and adds the window layer to the context of the
    /// <see cref="UiManager"/>.
    /// </summary>
    /// <remarks>Each check comes before a change, so a rejected call adds no root.</remarks>
    /// <param name="info">The create-info with the <see cref="UiManager"/>.</param>
    /// <exception cref="ArgumentNullException">
    /// <see cref="CreateInfo.Ui"/> of <paramref name="info"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The <see cref="UiManager"/> already has a window manager, a binding handler runs, or the mode diff runs. See the
    /// guard rule in the remarks of the class.
    /// </exception>
    public WindowManager(in CreateInfo info)
    {
        if (info.Ui is null)
        {
            throw new ArgumentNullException(nameof(info), NullUiMessage);
        }

        Ui = info.Ui;
        ThrowIfBlocked();

        _closeRequested = OnCloseRequested;
        _layer = new Element { IsPickable = false };
        _layer.Classes.Add(s_layerClass);
        _layer.OnPointerDownCapture = OnLayerPointerDown;

        // The blocker is pickable, so a press hits it. The inline locks below keep it whole against a sheet rule. The
        // element is no window, so it gets no name, and it is no root of the context.
        _blocker = new Element();
        _blocker.Classes.Add(s_blockerClass);
        _blocker.Inline.Position = PositionType.Absolute;
        _blocker.Inline.Left = _blocker.Inline.Top = _blocker.Inline.Right = _blocker.Inline.Bottom = Length.Px(0f);
        _blocker.Inline.Width = _blocker.Inline.Height = Length.Auto;   // a sheet rule cannot shrink it
        _blocker.Inline.MaxWidth = _blocker.Inline.MaxHeight = Length.Undefined;  // a sheet rule cannot cap it
        _blocker.Inline.Margin = LengthEdges.All(0f);
        _blocker.Inline.Display = Display.Flex;                         // a sheet rule cannot remove it

        Ui.Attach(this);
        Ui.Context.AddRoot(_layer);
    }

    /// <summary>Gets the manager of the panels, the layouts, and the modes.</summary>
    public UiManager Ui { get; }

    /// <summary>Gets or sets the report slot for a window that opened or closed.</summary>
    /// <remarks>
    /// <para>
    /// The manager calls the handler after it changes the state and the tree of the window. A call that changes
    /// nothing reports nothing. The handler can call <see cref="Open(ReadOnlySpan{byte})"/>,
    /// <see cref="Close(ReadOnlySpan{byte})"/>, and <see cref="Toggle(ReadOnlySpan{byte})"/> for every window, also
    /// for the reported one. The inner call finishes, with its own report, before the outer call returns. With two
    /// handlers in the slot, the second one can get the older report last, so a handler reads
    /// <see cref="IsOpen(ReadOnlySpan{byte})"/> for the newest state. An exception of a handler leaves the manager
    /// call with no wrap, and the new state stays. The name is valid during the call only.
    /// </para>
    /// <para>
    /// Add a handler of your own with <c>+=</c> at build time, because <c>=</c> removes the handlers of the others.
    /// </para>
    /// </remarks>
    public WindowOpenChangedHandler? OpenChanged { get; set; }

    /// <summary>Tells whether a modal window shows now.</summary>
    /// <remarks>
    /// The value is <see langword="true"/> while the layer holds a window whose
    /// <see cref="WindowDefinition.Modal"/> is <see langword="true"/>. A modal window that its mode hides is open and
    /// gives <see langword="false"/>. A handler of <see cref="OpenChanged"/> reads the new value, because the manager
    /// arranges the layer before the call. While the value is <see langword="true"/>,
    /// <see cref="UiContext.RoutingGate"/> holds the pointer and the keyboard for the UI. The mapped commands still run,
    /// so read this value to stop a command of the game. See the gate rule in the remarks of the class.
    /// </remarks>
    /// <value><see langword="true"/> when a modal window shows.</value>
    public bool HasModal => _top is not null;

    /// <summary>Gets the window layer. <see cref="UiManager"/> keeps its layout root below it.</summary>
    internal Element Layer => _layer;

    /// <summary>
    /// Registers a window. The manager builds the element of the window, and the window starts closed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Register the content panel with <see cref="UiManager.Register(PanelDefinition)"/> before the window. The call
    /// runs no factory and changes no tree, so it is valid inside a binding handler.
    /// </para>
    /// <para>
    /// The check rule: each check comes before a change. A rejected call leaves the name free, so the game can fix the
    /// definition and call <c>Register</c> again. The panel rule: one panel sits in one window or in one mode slot.
    /// The call throws when a registered mode holds the panel of <paramref name="window"/>, or when another window
    /// holds it. The manager claims the panel at the end of a successful register, and no call frees it.
    /// </para>
    /// <para>
    /// The command rule: the call registers three commands in <see cref="PanelContext.Commands"/>: <c>window.open.</c>,
    /// <c>window.close.</c>, and <c>window.toggle.</c> plus the window name. Invoke them with
    /// <see cref="CommandRegistry.Invoke(ReadOnlySpan{byte})"/>, or bind them with
    /// <see cref="CommandBindings.BindCommand"/>. A command ignores <see cref="WindowDefinition.Closable"/>, which
    /// only hides the close button. When the registry already holds one of the three names, the call throws before a
    /// change, and the registry, the tables, and the tree stay as they were.
    /// </para>
    /// <para>
    /// The mode rule: the call resolves each mode name of the list against the modes registered so far, before a
    /// change. An empty list means each mode. Register the modes before the window that lists them.
    /// </para>
    /// <para>The call allocates. Use it at build time.</para>
    /// </remarks>
    /// <param name="window">The definition of the window. It must not be <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="window"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The mode diff runs.</exception>
    /// <exception cref="ArgumentException">
    /// The manager holds a window with the name of <paramref name="window"/>, the <see cref="UiManager"/> holds no
    /// panel with the panel name of <paramref name="window"/>, a registered mode or another window holds that panel,
    /// the <see cref="UiManager"/> holds no mode with a mode name of <paramref name="window"/>, or the
    /// <see cref="CommandRegistry"/> holds one of the three command names of the window. The
    /// <see cref="ArgumentException.ParamName"/> is <c>window</c>.
    /// </exception>
    public void Register(WindowDefinition window)
    {
        if (window is null)
        {
            throw new ArgumentNullException(nameof(window), NullWindowMessage);
        }

        if (Ui.IsApplying)
        {
            throw new InvalidOperationException(ApplyingMessage);
        }

        if (Find(window.Name) is not null)
        {
            throw new ArgumentException(DuplicateWindowMessage, nameof(window));
        }

        int panel = Ui.FindPanel(window.Panel);
        if (panel < 0)
        {
            throw new ArgumentException(UnknownPanelMessage, nameof(window));
        }

        // The panel rule: one panel sits in one window or in one mode slot. The manager claims the panel at the end
        // of a successful register, and no call frees it.
        if (Ui.IsPanelInMode(panel))
        {
            throw new ArgumentException(ModeHoldsPanelMessage, nameof(window));
        }

        if (Ui.IsPanelInWindow(panel))
        {
            throw new ArgumentException(WindowHoldsPanelMessage, nameof(window));
        }

        // Check 7 resolves every listed mode name before the first change, so a rejected register changes nothing.
        int modeCount = window.ModeCount;
        int[] modes = new int[modeCount];
        for (int i = 0; i < modeCount; i++)
        {
            modes[i] = Ui.FindMode(window.GetModeName(i));
            if (modes[i] < 0)
            {
                throw new ArgumentException(UnknownModeMessage, nameof(window));
            }
        }

        CommandRegistry commands = Ui.Panels.Commands;
        byte[] open = [.. "window.open."u8, .. window.Name];
        byte[] close = [.. "window.close."u8, .. window.Name];
        byte[] toggle = [.. "window.toggle."u8, .. window.Name];
        if (commands.Contains(open) || commands.Contains(close) || commands.Contains(toggle))
        {
            throw new ArgumentException(CommandClashMessage, nameof(window));
        }

        // Nothing holds the element yet, so an exception of the build still changes nothing.
        WindowChrome chrome = CreateChrome(window);

        if (_count == _entries.Length)
        {
            int length = _count == 0 ? 4 : _count * 2;
            Array.Resize(ref _entries, length);
            Array.Resize(ref _open, length);
        }

        WindowEntry entry = new()
        {
            Owner = this,
            Definition = window,
            Panel = Ui.GetPanel(panel),
            Chrome = chrome,
            Modes = modes,
        };

        // Check 8 ran for all three names, so no add throws in the middle.
        commands.Register(open, s_open, entry);
        commands.Register(close, s_close, entry);
        commands.Register(toggle, s_toggle, entry);
        Ui.ClaimPanel(panel);
        SaveCompareState(entry);
        _entries[_count] = entry;
        _count++;
    }

    /// <summary>Opens a window at the front. An open window comes to the front.</summary>
    /// <remarks>
    /// <para>
    /// The first open builds the content root through <see cref="PanelController.EnsureRoot"/>. An exception of the
    /// factory leaves the call with no wrap. The window then stays closed, and the next open tries again. The factory
    /// can open or register another window.
    /// </para>
    /// <para>
    /// The check rule: each check comes before a change. The call throws when the context holds the element of the
    /// window as a root, because the manager owns that element. The window then stays closed, and the call reports
    /// nothing. The call adds the element to the layer before the window joins the stack, so an add that another
    /// context rejects leaves the stack and the open state as they were.
    /// </para>
    /// <para>
    /// The window joins the layer, so it starts no tween. The next <see cref="UiContext.Update(float)"/> gives it a
    /// style and a layout. The open of a window that is not modal keeps <see cref="UiContext.FocusedElement"/>.
    /// </para>
    /// <para>
    /// The modal rule: the open of a modal window puts it above every other window, and the layer places the blocker
    /// directly below it. The open of a window that is not modal during a modal window puts that window below the
    /// blocker. See the modal rule in the remarks of the class.
    /// </para>
    /// <para>
    /// The focus of a modal window: when the window shows as the front-most modal window for the first time since
    /// its last close, the first focusable element of its content gets the focus at once, before the report. A raise
    /// of a lower dialog takes its saved focus back and saves the focus of the old top. A press or a drag that runs
    /// outside the window ends with no click. For another start, call <see cref="UiContext.SetFocus(Element)"/>
    /// after this call or in
    /// <see cref="OpenChanged"/>. A call for the front-most modal window changes no focus. See the focus rule in the
    /// remarks of the class.
    /// </para>
    /// <para>
    /// The manager reports the open through <see cref="OpenChanged"/> after the state and the tree change. A re-open
    /// of an open window only brings it to the front, and reports nothing.
    /// </para>
    /// <para>
    /// When the current mode does not list the window, the window joins the stack, stays hidden, and the manager
    /// still reports the open one time. The window step of a later mode change shows it at its place in the stack.
    /// </para>
    /// </remarks>
    /// <param name="name">The UTF-8 name of a registered window.</param>
    /// <exception cref="ArgumentException">
    /// No registered window holds <paramref name="name"/>. The <see cref="ArgumentException.ParamName"/> is
    /// <c>name</c>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A binding handler or the mode diff runs, the factory of the panel returned <see langword="null"/>, the element
    /// of the window is a root of a <see cref="UiContext"/>, or the content root is a root of a
    /// <see cref="UiContext"/>.
    /// </exception>
    public void Open(ReadOnlySpan<byte> name)
    {
        Open(GetEntry(name));
    }

    /// <summary>Closes a window. The window keeps its content, its position, and its size.</summary>
    /// <remarks>
    /// <para>
    /// The call removes the element from the layer and the entry from the stack, orders the children of the layer,
    /// then reports the close through <see cref="OpenChanged"/>. The element holds the content, the position, and the
    /// size, so the next open shows the window as it was. A close of a closed window changes nothing and reports
    /// nothing. A close of a window that the mode hides takes the entry from the stack only. The close of the last
    /// modal window takes the blocker from the layer, so the presses reach the windows and the panels below again.
    /// </para>
    /// <para>
    /// The close of the last shown modal window gives the focus back at once, before the report, to the element that held
    /// it before the open. When that element cannot take it, no element holds the focus. When another modal window shows
    /// below, that window gets the scope and its saved focus back. A close discards the saved focus of its window, so the
    /// next open starts at the first element of the content.
    /// </para>
    /// <para>
    /// A focused element of a window that is not modal, a hover, and a running press lose their state in the stale rules
    /// of the next <see cref="UiContext.Update(float)"/>. The call allocates nothing.
    /// </para>
    /// </remarks>
    /// <param name="name">The UTF-8 name of a registered window.</param>
    /// <exception cref="ArgumentException">
    /// No registered window holds <paramref name="name"/>. The <see cref="ArgumentException.ParamName"/> is
    /// <c>name</c>.
    /// </exception>
    /// <exception cref="InvalidOperationException">A binding handler or the mode diff runs.</exception>
    public void Close(ReadOnlySpan<byte> name)
    {
        Close(GetEntry(name));
    }

    /// <summary>Closes an open window and opens a closed one.</summary>
    /// <remarks>
    /// <para>
    /// The call runs one guard, then <see cref="Close(ReadOnlySpan{byte})"/> or
    /// <see cref="Open(ReadOnlySpan{byte})"/>, with the same reports. An open window closes also when another window
    /// is in front of it, or when its mode hides it.
    /// </para>
    /// <para>A toggle of a window in the stack allocates nothing.</para>
    /// </remarks>
    /// <param name="name">The UTF-8 name of a registered window.</param>
    /// <exception cref="ArgumentException">
    /// No registered window holds <paramref name="name"/>. The <see cref="ArgumentException.ParamName"/> is
    /// <c>name</c>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A binding handler or the mode diff runs, or the guard of the inner open or close throws. See
    /// <see cref="Open(ReadOnlySpan{byte})"/>.
    /// </exception>
    public void Toggle(ReadOnlySpan<byte> name)
    {
        Toggle(GetEntry(name));
    }

    /// <summary>Tells whether a window is open.</summary>
    /// <remarks>
    /// The value is the recorded state. A window that its mode hides stays open, and
    /// <see cref="IsShown(ReadOnlySpan{byte})"/> is <see langword="false"/> for it.
    /// </remarks>
    /// <param name="name">The UTF-8 name of a registered window.</param>
    /// <returns><see langword="true"/> when the window is open.</returns>
    /// <exception cref="ArgumentException">
    /// No registered window holds <paramref name="name"/>. The <see cref="ArgumentException.ParamName"/> is
    /// <c>name</c>.
    /// </exception>
    public bool IsOpen(ReadOnlySpan<byte> name)
    {
        return GetEntry(name).IsOpen;
    }

    /// <summary>Tells whether a window is open and in the window layer now.</summary>
    /// <param name="name">The UTF-8 name of a registered window.</param>
    /// <returns><see langword="true"/> when the window layer holds the window.</returns>
    /// <exception cref="ArgumentException">
    /// No registered window holds <paramref name="name"/>. The <see cref="ArgumentException.ParamName"/> is
    /// <c>name</c>.
    /// </exception>
    public bool IsShown(ReadOnlySpan<byte> name)
    {
        return ReferenceEquals(GetEntry(name).Chrome.Parent, _layer);
    }

    /// <summary>Gets the one element of a window.</summary>
    /// <remarks>
    /// The call gives the same element for the life of the manager, also while the window is closed. Use it to set a
    /// report slot, such as <see cref="WindowChrome.Resized"/>, or to add a class. Do not add the element to a tree or
    /// remove it from one, because the manager does this.
    /// </remarks>
    /// <param name="name">The UTF-8 name of a registered window.</param>
    /// <returns>The element.</returns>
    /// <exception cref="ArgumentException">
    /// No registered window holds <paramref name="name"/>. The <see cref="ArgumentException.ParamName"/> is
    /// <c>name</c>.
    /// </exception>
    public WindowChrome GetChrome(ReadOnlySpan<byte> name)
    {
        return GetEntry(name).Chrome;
    }

    /// <summary>
    /// Hides the open windows that do not list the mode, and shows the open windows that list it.
    /// <see cref="UiManager"/> calls it as the last step of the mode diff.
    /// </summary>
    /// <remarks>
    /// The step calls <see cref="Arrange"/>, the one method that orders the children of the layer. A window that
    /// stays keeps its child index and starts no join. A window that comes back takes its place in the stack. The
    /// step runs no factory, reports nothing, and opens and closes no window.
    /// </remarks>
    /// <param name="mode">
    /// The index of the new mode, from <see cref="UiManager.CurrentModeIndex"/>. The value is -1 before the first
    /// mode.
    /// </param>
    internal void ApplyMode(int mode)
    {
        Arrange(mode);
    }

    /// <summary>
    /// Orders the children of the layer: the shown windows of <see cref="_open"/>, in the order of the stack, plus the
    /// blocker directly below the front-most shown modal window. This is the only code that moves a child of the layer.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The walk reads the stack in order and writes the children in the same order. A window that stays is at its
    /// index already, so it takes no join and no style bit. A window that the mode hides leaves the layer. A blocker
    /// that moves between two windows takes no join, so its tweens run on. The last step gives the front-most shown
    /// modal window to <see cref="SetTop"/>, which moves the scope and the focus. The children are in place then,
    /// because <see cref="UiContext.InputScope"/> needs an element that is in the roots.
    /// </para>
    /// <para>The call allocates nothing.</para>
    /// </remarks>
    /// <param name="mode">The mode index, or -1 before the first mode.</param>
    private void Arrange(int mode)
    {
        WindowEntry? top = null;
        for (int i = _openCount - 1; i >= 0 && top is null; i--)
        {
            top = _open[i].Definition.Modal && IsAllowed(_open[i], mode) ? _open[i] : null;
        }

        int at = 0;
        for (int i = 0; i < _openCount; i++)
        {
            WindowEntry entry = _open[i];
            if (!IsAllowed(entry, mode))
            {
                _layer.Children.Remove(entry.Chrome);
                continue;
            }

            if (ReferenceEquals(entry, top))
            {
                Place(at++, _blocker);
            }

            Place(at++, entry.Chrome);
        }

        if (top is null)
        {
            _layer.Children.Remove(_blocker);
        }

        SetTop(top);
    }

    /// <summary>
    /// Stores the front-most shown modal window, sets <see cref="UiContext.InputScope"/> to its element, and moves the
    /// focus: to the first element of a first top, to the saved element of a returning top, or back to
    /// <see cref="_baseFocus"/> when no modal window shows.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The same top changes nothing, so a raise of the top and a mode step that keeps it hold the focus of the player.
    /// When the old top stays open, the method saves the current owner as its focus, so a return brings it back. A
    /// closed entry saves nothing, because <see cref="Close(WindowEntry)"/> discards its saved focus. A returning top
    /// with no saved element, or with an element that cannot take the focus, ends with no owner (A7).
    /// </para>
    /// <para>
    /// The call runs no code of the game, because a focus change has no event. It allocates nothing.
    /// </para>
    /// </remarks>
    /// <param name="top">The new top window, or <see langword="null"/>. The layer must hold its element.</param>
    private void SetTop(WindowEntry? top)
    {
        WindowEntry? old = _top;
        if (ReferenceEquals(old, top))
        {
            return;
        }

        UiContext context = Ui.Context;
        Element? focused = context.FocusedElement;    // read it before the set of the scope clears an outside owner
        if (old is null)
        {
            _baseFocus = focused;
        }
        else if (old.IsOpen)
        {
            old.LastFocus = focused;                  // a closed window keeps nothing
        }

        _top = top;
        context.InputScope = top?.Chrome;

        Element? next;
        if (top is null)
        {
            next = _baseFocus;
            _baseFocus = null;
        }
        else if (!top.WasTop)
        {
            top.WasTop = true;
            FocusFirst(top.Chrome);                   // Q2 and A8
            return;
        }
        else
        {
            next = top.LastFocus;
            top.LastFocus = null;
        }

        if (next is null || !context.SetFocus(next))
        {
            // The owner can be in the window that left the layer. A failed SetFocus for another element keeps it.
            context.ClearFocus();
        }
    }

    /// <summary>
    /// Gives the focus to the first focusable element of the content of a window. When the content has none, the search
    /// takes the whole window, so the close button gets the focus.
    /// </summary>
    /// <remarks>
    /// The close button comes before the content in the tree, so a search in the whole window finds it first. Enter
    /// right after the open then closes the window. The method thus narrows the scope to the content for one search. No
    /// event runs between the sets of the scope.
    /// </remarks>
    /// <param name="chrome">The element of the window. It is the input scope before and after the call.</param>
    private void FocusFirst(WindowChrome chrome)
    {
        UiContext context = Ui.Context;
        if (chrome.Content is { } content)
        {
            context.InputScope = content;
            context.FocusNext();
            context.InputScope = chrome;    // the owner is inside the element, so it stays
        }

        if (context.FocusedElement is null)
        {
            context.FocusNext();
        }
    }

    /// <summary>
    /// Places one child of the layer at an index. The children before the index are in place already, so a child of
    /// the layer is never below it.
    /// </summary>
    /// <remarks>
    /// The call inserts when the layer does not hold the child, and moves it otherwise. A move from an index to the
    /// same index changes nothing and marks nothing.
    /// </remarks>
    /// <param name="at">The index the child takes.</param>
    /// <param name="child">The element to place.</param>
    private void Place(int at, Element child)
    {
        int index = _layer.Children.IndexOf(child);
        if (index < 0)
        {
            _layer.Children.Insert(at, child);
            return;
        }

        _layer.Children.Move(index, at);
    }

    /// <summary>
    /// Gives the index of the first modal entry of the stack, or <see cref="_openCount"/> when no open window is modal.
    /// A window that is not modal joins the stack at this index, so it stays below the blocker.
    /// </summary>
    /// <returns>The index after the last window that is not modal.</returns>
    private int ModalStart()
    {
        for (int i = 0; i < _openCount; i++)
        {
            if (_open[i].Definition.Modal)
            {
                return i;
            }
        }

        return _openCount;
    }

    /// <summary>Tells whether the window of an entry may show in a mode.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="mode">The mode index, or -1 before the first mode.</param>
    /// <returns>
    /// <see langword="true"/> when the entry lists no mode, or when its list holds <paramref name="mode"/>.
    /// </returns>
    private static bool IsAllowed(WindowEntry entry, int mode)
    {
        if (entry.Modes.Length == 0)
        {
            return true;
        }

        for (int i = 0; i < entry.Modes.Length; i++)
        {
            if (entry.Modes[i] == mode)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Builds the element of a window from its definition.</summary>
    /// <param name="window">The definition.</param>
    /// <returns>The element, with no content and no parent.</returns>
    private WindowChrome CreateChrome(WindowDefinition window)
    {
        WindowChrome chrome = new(new WindowChrome.CreateInfo
        {
            LocalizedTitle = window.LocalizedTitle,
            Position = window.DefaultPosition,

            // A size of (0, 0) sets no inline size, so the sheet or the content gives the size.
            Size = window.DefaultSize ?? default,
            MinimumSize = window.MinimumSize,
        })
        {
            Name = Encoding.UTF8.GetString(window.Name),
            Resizable = window.Resizable,
            Closable = window.Closable,

            // The slot is a single assignment, so a game that wants to ask first writes it with =.
            CloseRequested = _closeRequested,
        };

        // SetTitle clears the localized title, so an empty text must not reach it.
        if (!window.Title.IsEmpty)
        {
            chrome.SetTitle(window.Title);
        }

        return chrome;
    }

    /// <summary>Throws when a binding handler or the mode diff runs.</summary>
    /// <exception cref="InvalidOperationException">A binding handler or the mode diff runs.</exception>
    private void ThrowIfBlocked()
    {
        if (Ui.Context.IsBinding)
        {
            throw new InvalidOperationException(BindingMessage);
        }

        if (Ui.IsApplying)
        {
            throw new InvalidOperationException(ApplyingMessage);
        }
    }

    /// <summary>
    /// Tells whether the context of the <see cref="UiManager"/> holds an element as one of its roots.
    /// </summary>
    /// <remarks>The scan reads the roots as a span and allocates nothing.</remarks>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when <see cref="UiContext.Roots"/> holds the element.</returns>
    private bool IsRootOfContext(Element element)
    {
        ReadOnlySpan<Element> roots = Ui.Context.Roots;
        for (int i = 0; i < roots.Length; i++)
        {
            if (ReferenceEquals(roots[i], element))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Opens the window of an entry at the front of its group, or brings the open window to the front of its group,
    /// and reports the open.
    /// </summary>
    /// <remarks>
    /// A modal entry joins the stack last, and another entry joins it below every modal entry, so the window stays
    /// under the blocker. The call then runs <see cref="Arrange"/>, which places the element and the blocker, and
    /// reports after it.
    /// </remarks>
    /// <param name="entry">The entry.</param>
    private void Open(WindowEntry entry)
    {
        ThrowIfBlocked();
        if (entry.IsOpen)
        {
            BringToFront(entry);
            return;
        }

        if (IsRootOfContext(entry.Chrome))
        {
            throw new InvalidOperationException(ChromeIsRootMessage);
        }

        // Game code can run here: the factory can open or register another window. Read no state of the stack before it.
        entry.Chrome.Content = entry.Panel.EnsureRoot();

        // The add comes before the stack write, so a chrome that another context holds as a root leaves the stack as
        // it was. Arrange places the element after the write, and no code runs between the two, so the order invariant
        // holds. An open in a mode that the window does not list joins the stack and stays hidden, and the window step
        // of a later mode change shows it.
        if (IsAllowed(entry, Ui.CurrentModeIndex))
        {
            _layer.Children.Add(entry.Chrome);
        }

        // A modal entry goes last, at the front of the modal group. Another entry goes at the start of that group, so
        // it stays below the blocker. The slot after the last entry is free, because this entry was closed.
        int at = entry.Definition.Modal ? _openCount : ModalStart();
        for (int i = _openCount; i > at; i--)
        {
            _open[i] = _open[i - 1];
        }

        _open[at] = entry;
        _openCount++;
        entry.IsOpen = true;

        Arrange(Ui.CurrentModeIndex);
        OpenChanged?.Invoke(this, entry.Definition.Name, true);
    }

    /// <summary>
    /// Moves an open window to the front of its group: a modal window to the last index of the stack, another window
    /// to the index of the last window that is not modal. A window that the layer does not hold moves in the stack
    /// only.
    /// </summary>
    /// <remarks>
    /// The call changes the stack, then runs <see cref="Arrange"/> to order the children of the layer, so the blocker
    /// stays directly below the front-most shown modal window.
    /// </remarks>
    /// <param name="entry">The entry. An entry that is not in the stack changes nothing.</param>
    private void BringToFront(WindowEntry entry)
    {
        int index = 0;
        while (index < _openCount && !ReferenceEquals(_open[index], entry))
        {
            index++;
        }

        if (index == _openCount)
        {
            return;
        }

        // With no modal entry, ModalStart() is _openCount, so the target is the last index, as before.
        int target = entry.Definition.Modal ? _openCount - 1 : ModalStart() - 1;
        for (int i = index; i < target; i++)
        {
            _open[i] = _open[i + 1];
        }

        _open[target] = entry;

        Arrange(Ui.CurrentModeIndex);
    }

    /// <summary>
    /// Closes the window of an entry and reports the close. A closed entry changes nothing.
    /// </summary>
    /// <remarks>
    /// The call removes the element, runs <see cref="Arrange"/>, and then reports, so a handler of
    /// <see cref="OpenChanged"/> reads the new stack, the new children of the layer, and the new
    /// <see cref="HasModal"/>.
    /// </remarks>
    /// <param name="entry">The entry.</param>
    private void Close(WindowEntry entry)
    {
        ThrowIfBlocked();
        if (!entry.IsOpen)
        {
            return;
        }

        RemoveFromStack(entry);
        entry.IsOpen = false;

        // The remove detaches the element only. The chrome keeps its content, position, and size for the next open.
        _layer.Children.Remove(entry.Chrome);

        // Discard the saved focus before the arrange, so the next open starts at the first element of the content.
        entry.LastFocus = null;
        entry.WasTop = false;

        Arrange(Ui.CurrentModeIndex);
        OpenChanged?.Invoke(this, entry.Definition.Name, false);
    }

    /// <summary>Closes an open entry and opens a closed one.</summary>
    /// <param name="entry">The entry.</param>
    private void Toggle(WindowEntry entry)
    {
        ThrowIfBlocked();
        if (entry.IsOpen)
        {
            Close(entry);
            return;
        }

        Open(entry);
    }

    /// <summary>
    /// Removes an entry from the stack. The call shifts the later entries down by one and writes <see langword="null"/>
    /// into the free slot. An entry that is not in the stack changes nothing.
    /// </summary>
    /// <param name="entry">The entry.</param>
    private void RemoveFromStack(WindowEntry entry)
    {
        int index = 0;
        while (index < _openCount && !ReferenceEquals(_open[index], entry))
        {
            index++;
        }

        if (index == _openCount)
        {
            return;
        }

        for (int i = index; i < _openCount - 1; i++)
        {
            _open[i] = _open[i + 1];
        }

        _openCount--;
        _open[_openCount] = null!;
    }

    /// <summary>
    /// Closes the window of a click on the close button. A game that wants to ask first writes the
    /// <see cref="WindowChrome.CloseRequested"/> slot of the chrome with <c>=</c>.
    /// </summary>
    /// <param name="chrome">The element of the window.</param>
    private void OnCloseRequested(WindowChrome chrome)
    {
        if (Find(chrome) is { } entry)
        {
            Close(entry);
        }
    }

    /// <summary>
    /// Brings the window of a press to the front. The handler sits on the layer in the capture phase, so no handler
    /// below it can stop the raise. It does not stop the event.
    /// </summary>
    /// <remarks>
    /// The walk climbs to the child of the layer and raises it only when that child is a
    /// <see cref="WindowChrome"/>. A press on the blocker ends the walk at the blocker, which is no chrome, so it
    /// raises nothing.
    /// </remarks>
    /// <param name="e">The press.</param>
    private void OnLayerPointerDown(ref PointerEvent e)
    {
        Element? element = e.Header.Target;
        while (element is not null && !ReferenceEquals(element.Parent, _layer))
        {
            element = element.Parent;
        }

        if (element is WindowChrome chrome && Find(chrome) is { } entry)
        {
            BringToFront(entry);
        }
    }

    /// <summary>Finds the entry of a window by name.</summary>
    /// <param name="name">The UTF-8 name of the window.</param>
    /// <returns>The entry.</returns>
    /// <exception cref="ArgumentException">No registered window holds <paramref name="name"/>.</exception>
    private WindowEntry GetEntry(ReadOnlySpan<byte> name)
    {
        return Find(name) ?? throw new ArgumentException(UnknownWindowMessage, nameof(name));
    }

    /// <summary>Finds the entry of a window by name.</summary>
    /// <param name="name">The UTF-8 name of the window.</param>
    /// <returns>The entry, or <see langword="null"/>.</returns>
    private WindowEntry? Find(ReadOnlySpan<byte> name)
    {
        for (int i = 0; i < _count; i++)
        {
            if (_entries[i].Definition.Name.SequenceEqual(name))
            {
                return _entries[i];
            }
        }

        return null;
    }

    /// <summary>Finds the entry of a window by its element.</summary>
    /// <param name="chrome">The element.</param>
    /// <returns>The entry, or <see langword="null"/>.</returns>
    private WindowEntry? Find(WindowChrome chrome)
    {
        for (int i = 0; i < _count; i++)
        {
            if (ReferenceEquals(_entries[i].Chrome, chrome))
            {
                return _entries[i];
            }
        }

        return null;
    }

    /// <summary>
    /// The create-info of a <see cref="WindowManager"/>.
    /// </summary>
    public struct CreateInfo
    {
        /// <summary>
        /// The manager of the panels, the layouts, and the modes. It must not be <see langword="null"/>. The windows
        /// take their content panels from it, and the window layer goes into its <see cref="UiManager.Context"/>.
        /// </summary>
        public required UiManager Ui;
    }
}
