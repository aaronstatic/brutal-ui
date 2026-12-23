using System;
using Brutal.Localization;
using Brutal.Numerics;

namespace BrutalUi.Core;

/// <summary>
/// A composite window element: a title bar with a title and a close button, and a content area. A press and a move on
/// the title bar move the window.
/// </summary>
/// <remarks>
/// <para>
/// The parts: the constructor builds a fixed tree. The title bar (a <see cref="WindowTitleBar"/>) is child 0 and the
/// content area is child 1. The eight resize grips (<see cref="WindowResizeGrip"/>, an internal type) follow at
/// children 2 to 9: the top, the bottom, the left, and the right edge, and then the four corners. A later child is on
/// top, so a corner covers the ends of the edges. The bar holds the title <see cref="Label"/> at index 0 and the close
/// <see cref="Button"/> at index 1. The parts carry the classes <c>window-title-bar</c>, <c>window-title</c>, <c>window-close</c>, and
/// <c>window-content</c>, so a sheet reaches each part. The title and the content area get <c>flex-grow: 1</c> from
/// the sheet, so the title fills the bar and the content fills the window.
/// </para>
/// <para>
/// The game adds no child to the window, the title bar, or the content area directly. Write <see cref="Content"/> to
/// place one root in the content area. A pickable child in the title bar takes the press, so it stops the drag.
/// </para>
/// <para>
/// The inline values: the constructor sets <see cref="PositionType.Absolute"/> with the inline <c>Left</c>, <c>Top</c>,
/// <see cref="Length.Auto"/> <c>Right</c>, and <see cref="Length.Auto"/> <c>Bottom</c>, plus
/// <see cref="FlexDirection.Column"/>. The two <c>Auto</c> values matter: without them, a sheet rule such as
/// <c>right: 0</c> makes the engine compute the width from <c>Left</c> and <c>Right</c>, so a drag then resizes the
/// window instead of moving it.
/// </para>
/// <para>
/// The drag: a left press on the title bar and a pointer move move the window, as long as no other button is down.
/// <see cref="WindowTitleBar"/> holds the drag rule. A <see cref="PseudoStates.Disabled"/> title bar takes no press and
/// captures no move, so it stops the drag. A <see cref="PseudoStates.Disabled"/> window does the same: it starts no
/// drag, continues no drag, and captures no move.
/// </para>
/// <para>
/// The resize: a left press on an edge or a corner and a pointer move resize the window, as long as no other button is
/// down. A grip covers 4 pixels inside the border box and 4 pixels outside it. The opposite edge stands still, so a
/// drag of the left or the top edge also writes <see cref="Position"/>. The style minimum, the style maximum, and the
/// reach of the title bar stop the edge. With no style minimum, a floor of 96 pixels and of the title bar height plus
/// 24 pixels applies to a drag only. <see cref="ResizeTo"/> holds the formula.
/// </para>
/// <para>
/// The active rule: a grip resizes only while the window is <see cref="Resizable"/> and not
/// <see cref="PseudoStates.Disabled"/>. Otherwise the grips are not pickable, and a press on a band reaches the
/// title bar, the content, or an element below the window. A press on the top band of such a window moves the
/// window on the bar. A set to <see langword="false"/>, a disable, and a hide during a drag each end the drag, and
/// the window keeps the last size.
/// </para>
/// <para>
/// Three rules for a sheet. Put <c>overflow: hidden</c> on <c>.window-content</c> and not on the window, because a
/// clip of the window also cuts the outer part of each grip. Do not give the title bar a fixed width, and keep the
/// close button at one end of the bar. The reach rule expects a bar that grows and shrinks with the window. When a
/// sheet breaks the last two rules, the clamp still keeps the title bar reachable, but it can move the shown window.
/// </para>
/// <para>
/// The clamp: the layout shows the window at a place that keeps the title bar reachable. The full height of the bar
/// and a part of its drag area stay in the containing block. The part is 48 pixels wide, or the full drag area when it
/// is narrower. The drag area is the larger part of the bar next to the close button. The clamp changes the shown place
/// and never <see cref="Position"/>, so a window goes back to its place when a small viewport grows again. A drag
/// stores the clamped place. <see cref="Place"/> holds the formula.
/// </para>
/// <para>
/// The close button: a click on it, or Enter or Space on it, calls <see cref="CloseRequested"/>. The window never
/// closes itself. The constructor writes one handler into <see cref="Button.Clicked"/> of the button, so add a
/// handler of your own with <c>+=</c>: a set with <c>=</c> removes the report. Set <see cref="Closable"/> to
/// <see langword="false"/> to hide the button, so the full bar drags and no close reports come. The handler reads
/// that property, so a report never comes after a set to <see langword="false"/>. A sheet rule that hides the button
/// keeps its hold: a set of <see cref="Closable"/> to <see langword="true"/> clears only the inline value.
/// </para>
/// <para>
/// The reports: <see cref="Moved"/> runs after a drag or a resize writes a new position, <see cref="Resized"/> runs
/// after a drag resize writes a new size, and <see cref="CloseRequested"/> runs
/// after a click or a key on the close button. Only user input calls them. A set from code calls nothing.
/// </para>
/// <para>
/// The window takes no focus and no key. The game adds it to a layer that covers the viewport, or to the context as a
/// root. The window has no own size, so a sheet or the inline values give it one.
/// </para>
/// </remarks>
public sealed class WindowChrome : Element
{
    /// <summary>The type id of each window.</summary>
    private static readonly ElementTypeId s_typeId = ElementType.Intern("WindowChrome");

    /// <summary>The class of the title bar part.</summary>
    private static readonly ClassId s_classTitleBar = ClassName.Intern("window-title-bar");

    /// <summary>The class of the title part.</summary>
    private static readonly ClassId s_classTitle = ClassName.Intern("window-title");

    /// <summary>The class of the close button part.</summary>
    private static readonly ClassId s_classClose = ClassName.Intern("window-close");

    /// <summary>The class of the content area part.</summary>
    private static readonly ClassId s_classContent = ClassName.Intern("window-content");

    /// <summary>
    /// The close handler of each window. The delegate has no target, so each window shares it, and the constructor
    /// allocates no delegate.
    /// </summary>
    private static readonly Action<Button> s_closeClicked = ReportClose;

    /// <summary>The default text of the close button.</summary>
    private const string CloseText = "X";

    /// <summary>The width of the drag area that stays in the containing block, in pixels.</summary>
    /// <remarks>A narrower drag area or a narrower containing block gives a smaller width. See <see cref="Place"/>.</remarks>
    internal const float MinimumVisibleWidth = 48f;

    /// <summary>The smallest width that a resize gives when the style has no minimum width, in pixels.</summary>
    internal const float FloorWidth = 96f;

    /// <summary>
    /// The height below the title bar that a resize keeps when the style has no minimum height, in pixels. The floor of
    /// the height is the height of the title bar plus this value.
    /// </summary>
    internal const float FloorContentHeight = 24f;

    /// <summary>The title bar part, and the drag area of the window.</summary>
    private readonly WindowTitleBar _titleBar;

    /// <summary>The title label part.</summary>
    private readonly Label _titleLabel;

    /// <summary>The close button part.</summary>
    private readonly Button _closeButton;

    /// <summary>The content area part. It holds at most one child.</summary>
    private readonly Element _contentArea;

    /// <summary>
    /// The edges of the eight grips that the constructor adds, in child order: the four edges, then the four corners.
    /// The later child is on top, so a corner covers the ends of its two edges.
    /// </summary>
    private static readonly WindowEdges[] s_gripEdges =
    {
        WindowEdges.Top,
        WindowEdges.Bottom,
        WindowEdges.Left,
        WindowEdges.Right,
        WindowEdges.Left | WindowEdges.Top,
        WindowEdges.Right | WindowEdges.Top,
        WindowEdges.Left | WindowEdges.Bottom,
        WindowEdges.Right | WindowEdges.Bottom,
    };

    /// <summary>The resize grips. The constructor fills the array after it adds the content area.</summary>
    private readonly WindowResizeGrip[] _grips;

    /// <summary>The backing field of <see cref="Resizable"/>. The default is <see langword="true"/>.</summary>
    private bool _resizable = true;

    /// <summary>
    /// The size of the containing block, from the last <see cref="Place"/> call. It is NaN on both axes before the
    /// first layout.
    /// </summary>
    private float2 _bounds = new(float.NaN, float.NaN);

    /// <summary>
    /// The distance from the applied X to the start of the drag area, from the last <see cref="Place"/> call: the left
    /// margin, plus the X of the title bar, plus the start of the drag area in the bar. It is 0 before the first layout.
    /// </summary>
    private float _areaX;

    /// <summary>The width of the drag area, from the last <see cref="Place"/> call. It is 0 before the first layout.</summary>
    private float _areaWidth;

    /// <summary>
    /// The smallest applied position, from the last <see cref="Place"/> call. It is minus infinity before the first
    /// layout.
    /// </summary>
    private float2 _minimumPosition = new(float.NegativeInfinity, float.NegativeInfinity);

    /// <summary>
    /// The largest applied position, from the last <see cref="Place"/> call. It is infinity before the first layout.
    /// </summary>
    private float2 _maximumPosition = new(float.PositiveInfinity, float.PositiveInfinity);

    /// <summary>Creates a window with its four parts.</summary>
    /// <remarks>
    /// The constructor checks the two titles of the create-info first, so the message names the create-info before any
    /// part exists. It then writes the inline values of the window, including the two sizes of the create-info, through
    /// the properties, builds the parts with their classes, writes the cached close handler into the button, and joins
    /// the tree: the bar at index 0 with the title and the close button, the content area at index 1, and the resize
    /// grips after the content area.
    /// </remarks>
    /// <param name="info">The create-info.</param>
    /// <exception cref="ArgumentException"><see cref="CreateInfo.Title"/> and <see cref="CreateInfo.LocalizedTitle"/> are both set.</exception>
    public WindowChrome(in CreateInfo info)
    {
        if (info.Title is not null && info.LocalizedTitle is not null)
        {
            throw new ArgumentException(
                "Set Title or LocalizedTitle of the WindowChrome.CreateInfo, not both.",
                nameof(info));
        }

        Inline.Position = PositionType.Absolute;
        Position = info.Position;
        Inline.Right = Length.Auto;
        Inline.Bottom = Length.Auto;
        Inline.FlexDirection = FlexDirection.Column;
        Size = info.Size;
        MinimumSize = info.MinimumSize;

        _titleBar = new WindowTitleBar(this);
        _titleBar.Classes.Add(s_classTitleBar);
        _titleBar.Inline.FlexDirection = FlexDirection.Row;

        _titleLabel = new Label(new Label.CreateInfo { Text = info.Title, LocalizedText = info.LocalizedTitle });
        _titleLabel.Classes.Add(s_classTitle);
        _titleLabel.IsPickable = false;

        _closeButton = new Button(new Button.CreateInfo { Text = CloseText });
        _closeButton.Classes.Add(s_classClose);
        _closeButton.Clicked = s_closeClicked;

        _contentArea = new Element();
        _contentArea.Classes.Add(s_classContent);

        _titleBar.Children.Add(_titleLabel);
        _titleBar.Children.Add(_closeButton);
        Children.Add(_titleBar);
        Children.Add(_contentArea);

        _grips = new WindowResizeGrip[s_gripEdges.Length];
        for (int i = 0; i < s_gripEdges.Length; i++)
        {
            WindowResizeGrip grip = new(this, s_gripEdges[i]);
            _grips[i] = grip;
            Children.Add(grip);
        }
    }

    /// <summary>Gets the type id of the window: <c>WindowChrome</c>.</summary>
    public override ElementTypeId TypeId => s_typeId;

    /// <summary>Gets the title bar: the drag area of the window.</summary>
    /// <remarks>
    /// The bar holds the title and the close button. The game adds no child to it. Set
    /// <see cref="PseudoStates.Disabled"/> on the bar or on the window to stop the drag.
    /// </remarks>
    public Element TitleBar => _titleBar;

    /// <summary>Gets the close button. Its default text is <c>X</c>.</summary>
    /// <remarks>
    /// <para>
    /// The constructor writes one cached handler into <see cref="Button.Clicked"/>, so a click or a key on the button
    /// calls <see cref="CloseRequested"/>. Add a handler of your own to the slot with <c>+=</c>, because <c>=</c>
    /// removes the report. Do not add a child to the button.
    /// </para>
    /// <para>
    /// A disabled window keeps its close button enabled: the <see cref="PseudoStates.Disabled"/> bit blocks user input
    /// on the element that holds it, and a set on the window is not a set on the button.
    /// </para>
    /// </remarks>
    public Button CloseButton => _closeButton;

    /// <summary>Gets or sets a value that says whether the window shows its close button. The default is <see langword="true"/>.</summary>
    /// <remarks>
    /// <para>
    /// <see langword="false"/> writes <see cref="Display.None"/> into the inline <see cref="InlineStyle.Display"/> of
    /// the button, and <see langword="true"/> clears that inline value. A member with no inline value reads as
    /// <see cref="Display.Flex"/>, so the button shows again. A hidden button takes no space and has a rect of 0, so
    /// the clamp gives the full bar as the drag area, and no press hits the button. A display change marks the layout
    /// dirty, so the next update lays out again.
    /// </para>
    /// <para>
    /// The getter reads the inline value. A sheet rule that hides the button does not change the value, and a set to
    /// <see langword="true"/> does not clear such a rule: it removes only the inline value, so the rule keeps its
    /// hold. The close handler reads this property, so a set to <see langword="false"/> stops every report at once.
    /// The next update handles the input before it computes the new style. The create-info has no member for this,
    /// and the builder has no method.
    /// </para>
    /// </remarks>
    public bool Closable
    {
        get => _closeButton.Inline.Display != Display.None;

        set
        {
            if (value)
            {
                _closeButton.Inline.Clear(StyleProperty.Display);
            }
            else
            {
                _closeButton.Inline.Display = Display.None;
            }
        }
    }

    /// <summary>Gets or sets the content root, or <see langword="null"/> when the window shows no content.</summary>
    /// <remarks>
    /// <para>
    /// The get reads the first child of the content area. A set to the same reference returns with no change. A set
    /// else adds the new root first and removes the old root last, so a root that cannot join throws from
    /// <see cref="ElementList.Add(Element)"/> and changes nothing. A set of <see langword="null"/> removes the old
    /// root.
    /// </para>
    /// <para>
    /// The new root leaves its old parent first, as each add does. The game adds no other child to the window, the
    /// title bar, or the content area.
    /// </para>
    /// </remarks>
    public Element? Content
    {
        get
        {
            ElementList children = _contentArea.Children;
            return children.Count == 0 ? null : children[0];
        }

        set
        {
            Element? old = Content;
            if (ReferenceEquals(old, value))
            {
                return;
            }

            if (value is not null)
            {
                _contentArea.Children.Add(value);
            }

            if (old is not null)
            {
                _contentArea.Children.Remove(old);
            }
        }
    }

    /// <summary>Gets or sets the set position of the window in pixels, from the leading border of the parent.</summary>
    /// <remarks>
    /// <para>
    /// The property reads and writes the pixel values of the inline <c>Left</c> and <c>Top</c>. The element holds no
    /// second copy. A set component that is not finite gives 0. An inline <c>Left</c> or <c>Top</c> with another unit
    /// reads as 0, so the game writes this property and never the two inline members. A set calls nothing.
    /// </para>
    /// <para>
    /// The layout shows the window at this place, plus the leading margin of the window inside the leading border of
    /// the parent. It clamps the shown place, so the title bar stays reachable. The clamp does not change this value.
    /// <c>Layout.Rect</c> gives the shown place after each update.
    /// </para>
    /// <para>
    /// The bounds of the clamp are the padding box of the parent, or the viewport for a window that is a root. Give the
    /// window a parent that covers the viewport. With a smaller parent, the title bar stays reachable in that parent.
    /// </para>
    /// </remarks>
    public float2 Position
    {
        get => new(PixelValue(Inline.Left), PixelValue(Inline.Top));

        set
        {
            Inline.Left = Length.Px(FiniteOrZero(value.X));
            Inline.Top = Length.Px(FiniteOrZero(value.Y));
        }
    }

    /// <summary>Gets or sets the size of the window in pixels, the border box.</summary>
    /// <remarks>
    /// <para>
    /// The property reads and writes the inline <c>Width</c> and <c>Height</c>, in the manner of
    /// <see cref="Position"/>. The element holds no second copy. The getter gives the inline pixel value of an
    /// axis when it has one, and the width or the height of the last layout on each other axis. Before the first
    /// layout, an axis with no set value gives 0. The getter gives the set value, also when the layout shows a
    /// clamped one.
    /// </para>
    /// <para>
    /// The setter: a finite component above 0 writes the inline pixel value of its axis. Each other component
    /// clears the inline value of its axis, so the sheet gives the size again. A set calls nothing.
    /// </para>
    /// </remarks>
    public float2 Size
    {
        get
        {
            Length width = Inline.Width;
            Length height = Inline.Height;
            return new float2(
                IsPixelSize(width) ? width.Value : Layout.Rect.Z,
                IsPixelSize(height) ? height.Value : Layout.Rect.W);
        }

        set
        {
            if (float.IsFinite(value.X) && value.X > 0f)
            {
                Inline.Width = Length.Px(value.X);
            }
            else
            {
                Inline.Clear(StyleProperty.Width);
            }

            if (float.IsFinite(value.Y) && value.Y > 0f)
            {
                Inline.Height = Length.Px(value.Y);
            }
            else
            {
                Inline.Clear(StyleProperty.Height);
            }
        }
    }

    /// <summary>Gets or sets the smallest size of the window in pixels, the border box.</summary>
    /// <remarks>
    /// <para>
    /// The property reads and writes the inline <c>MinWidth</c> and <c>MinHeight</c>. The getter gives the inline
    /// pixel value of an axis and 0 on each other axis; it does not read the sheet. The setter follows the rule of
    /// <see cref="Size"/>: a finite component above 0 writes the value, and each other component clears the inline
    /// value of its axis. A value of (0, 0) clears both, so the sheet minimum or the built-in floor applies. A set
    /// calls nothing.
    /// </para>
    /// <para>
    /// The layout applies this minimum to a size from code and to a drag. The floor of <see cref="FloorWidth"/>
    /// and of the title bar height plus <see cref="FloorContentHeight"/> limits a drag only.
    /// </para>
    /// </remarks>
    public float2 MinimumSize
    {
        get
        {
            Length width = Inline.MinWidth;
            Length height = Inline.MinHeight;
            return new float2(
                IsPixelSize(width) ? width.Value : 0f,
                IsPixelSize(height) ? height.Value : 0f);
        }

        set
        {
            if (float.IsFinite(value.X) && value.X > 0f)
            {
                Inline.MinWidth = Length.Px(value.X);
            }
            else
            {
                Inline.Clear(StyleProperty.MinWidth);
            }

            if (float.IsFinite(value.Y) && value.Y > 0f)
            {
                Inline.MinHeight = Length.Px(value.Y);
            }
            else
            {
                Inline.Clear(StyleProperty.MinHeight);
            }
        }
    }

    /// <summary>Gets or sets a value that says whether the player can resize the window. The default is <see langword="true"/>.</summary>
    /// <remarks>
    /// <para>
    /// <see langword="false"/> writes <see langword="false"/> into <see cref="Element.IsPickable"/> of each grip,
    /// so the hit walk passes the bands on: a press there reaches the title bar, the content, or an element below
    /// the window, and no grip starts a drag. A set during a drag ends the drag, and the window keeps the last
    /// size. The value works at once, with no style pass.
    /// </para>
    /// <para>
    /// A <see cref="PseudoStates.Disabled"/> window acts the same way: the window is active when it is resizable
    /// and not disabled. The builder has no method for this property, and the create-info has no member, as for
    /// <see cref="Closable"/>.
    /// </para>
    /// </remarks>
    public bool Resizable
    {
        get => _resizable;

        set
        {
            _resizable = value;
            SyncGrips();
        }
    }

    /// <summary>Gets the owned UTF-8 text of the title.</summary>
    /// <remarks>The span is valid until the next change of the title text.</remarks>
    public ReadOnlySpan<byte> Title => _titleLabel.Text;

    /// <summary>
    /// Gets the localizable title, or <see langword="null"/> when the title comes from a string.
    /// </summary>
    public LString? LocalizedTitle => _titleLabel.LocalizedText;

    /// <summary>Copies a UTF-8 text into the title and clears <see cref="LocalizedTitle"/>.</summary>
    /// <remarks>
    /// The method calls <see cref="Label.SetText(ReadOnlySpan{byte})"/> on the title label: the same bytes mark
    /// nothing, other bytes mark layout and paint, and the buffer grows by doubling and never shrinks.
    /// </remarks>
    /// <param name="utf8">The UTF-8 text. An empty span gives an empty title.</param>
    public void SetTitle(ReadOnlySpan<byte> utf8)
    {
        _titleLabel.SetText(utf8);
    }

    /// <summary>Encodes a text to UTF-8 into the title and clears <see cref="LocalizedTitle"/>.</summary>
    /// <remarks>
    /// The method calls <see cref="Label.SetText(string?)"/> on the title label: the same text marks nothing
    /// (ordinal), and a text that fits the buffer allocates nothing.
    /// </remarks>
    /// <param name="text">The text. <see langword="null"/> gives an empty title.</param>
    public void SetTitle(string? text)
    {
        _titleLabel.SetText(text);
    }

    /// <summary>Sets the localizable title. The window shows <see cref="LString.Localized"/> as it is.</summary>
    /// <remarks>
    /// <para>
    /// The method calls <see cref="Label.SetText(LString?)"/> on the title label and keeps the
    /// <see cref="LString"/> on it. The label reads it again at <see cref="UiContext.RefreshLocalizedText"/> only.
    /// That walk reaches each label of each tree, so it reaches the title with no extra rule here. Call it after a
    /// locale change.
    /// </para>
    /// <para>
    /// An <see cref="LString"/> with replacement variables shows its localized template text. To show a formatted
    /// title, format it and call <see cref="SetTitle(ReadOnlySpan{byte})"/>.
    /// </para>
    /// </remarks>
    /// <param name="text">
    /// The localizable text. <see langword="null"/> clears <see cref="LocalizedTitle"/> and gives an empty title.
    /// </param>
    public void SetTitle(LString? text)
    {
        _titleLabel.SetText(text);
    }

    /// <summary>Gets or sets the delegate that a drag move calls. The delegate gets the window as the sender.</summary>
    /// <remarks>
    /// <para>
    /// Only the player calls the delegate, through a drag on the title bar or on an edge. The window calls it after
    /// <see cref="DragTo"/> or <see cref="ResizeTo"/> writes a new position, so the delegate reads the set
    /// <see cref="Position"/>, not the shown place. After a viewport clamp, the first drag move can call the delegate
    /// while the shown window stands still. A set from code, a clamp, and a move that changes nothing call nothing.
    /// </para>
    /// <para>
    /// A resize from the left or the top edge calls the delegate one time for each move that changes the size or the
    /// shown place. A move that only brings the far edge back, after a new minimum during the drag, calls the delegate
    /// and calls no <see cref="Resized"/>. A resize from the right or the bottom edge keeps the position, so it calls
    /// nothing. The one exception is the first such move after a viewport clamp: it stores the shown place. The new
    /// size is in place before the call.
    /// </para>
    /// <para>
    /// Register handlers at build time. <see cref="ElementBuilder.OnMoved(WindowChrome, Action{WindowChrome})"/> adds
    /// with <c>+=</c>.
    /// </para>
    /// </remarks>
    public Action<WindowChrome>? Moved { get; set; }

    /// <summary>Gets or sets the delegate that a drag resize calls. The delegate gets the window as the sender.</summary>
    /// <remarks>
    /// <para>
    /// Only the player calls the delegate, through a drag on an edge or a corner. The window calls it one time for
    /// each drag move that changes the size, after <see cref="Moved"/>. Both new values are in place before
    /// <see cref="Moved"/> runs. A left or a top move that keeps the size and only brings the far edge back calls
    /// nothing, so <see cref="Moved"/> runs alone. A set from code, a layout change, a viewport change, and a move at a
    /// limit call nothing.
    /// </para>
    /// <para>
    /// Register handlers at build time. <see cref="ElementBuilder.OnResized(WindowChrome, Action{WindowChrome})"/>
    /// adds with <c>+=</c>.
    /// </para>
    /// </remarks>
    public Action<WindowChrome>? Resized { get; set; }

    /// <summary>Gets or sets the delegate that a close request calls. The delegate gets the window as the sender.</summary>
    /// <remarks>
    /// <para>
    /// A click on the close button, or Enter or Space on it, calls the delegate. The window never closes itself: the
    /// game hides or removes it in the handler.
    /// </para>
    /// <para>
    /// The constructor writes one cached <see cref="Action{Button}"/> into <see cref="Button.Clicked"/> of the close
    /// button, and that handler calls this delegate. A game adds to the <see cref="Button.Clicked"/> slot of
    /// <see cref="CloseButton"/> with <c>+=</c>, because <c>=</c> removes the report.
    /// </para>
    /// </remarks>
    public Action<WindowChrome>? CloseRequested { get; set; }

    /// <summary>Gets the title label part, for the tests.</summary>
    internal Label TitleLabel => _titleLabel;

    /// <summary>Gets the content area part, for the tests.</summary>
    internal Element ContentArea => _contentArea;

    /// <summary>Gets the resize grips, for the tests. The child index of a grip is 2 plus its index here.</summary>
    internal WindowResizeGrip[] Grips => _grips;

    /// <summary>Gets a value that says whether a grip can resize the window now: <see cref="Resizable"/> is
    /// <see langword="true"/> and <see cref="Element.States"/> does not hold <see cref="PseudoStates.Disabled"/>.</summary>
    /// <remarks>
    /// The grip handlers, <see cref="IDragCapture.CapturesMoves"/>, and <see cref="SyncGrips"/> read this member
    /// only. It reads no style, so a set works at once.
    /// </remarks>
    internal bool CanResize => _resizable && (States & PseudoStates.Disabled) == 0;

    /// <summary>Syncs the pickable flag of each grip with <see cref="CanResize"/>.</summary>
    /// <remarks>
    /// The <see cref="Resizable"/> setter and the <see cref="Element.OnStatesChanged"/> override call the method. A
    /// grip that is not pickable passes the hit on, so a press on its band reaches the title bar, the content, or
    /// an element below the window. The method writes a plain property on each grip, marks no dirty bit, and
    /// allocates nothing.
    /// </remarks>
    private void SyncGrips()
    {
        bool pickable = CanResize;
        foreach (WindowResizeGrip grip in _grips)
        {
            grip.IsPickable = pickable;
        }
    }

    /// <summary>Syncs the grips when <see cref="Element.States"/> changes, so a disabled window turns its grips off.</summary>
    internal override void OnStatesChanged()
    {
        SyncGrips();
    }

    /// <summary>Gives the position that the layout shows: <see cref="Position"/> after the clamp (Decision 2).</summary>
    /// <remarks>
    /// The method clamps with the range of the last <see cref="Place"/> call. On each axis the minimum wins over the
    /// maximum. The drag and the layout hook read this one source, in the manner of <c>ScrollView.AppliedOffset</c>. It
    /// reads the newest <see cref="Position"/>, so it is correct between two drags in one drain, when
    /// <c>Layout.Rect</c> is stale.
    /// </remarks>
    /// <returns>The applied position in pixels.</returns>
    internal float2 AppliedPosition()
    {
        return ClampToRange(Position);
    }

    /// <summary>Gives the shown size with the newest inline values, in the manner of <see cref="AppliedPosition"/>.</summary>
    /// <remarks>
    /// On each axis: an inline pixel value of 0 or more gives the value, bound by <c>LayoutMath.BoundAxis</c> with the
    /// style limits and the bounds of the axis; another value gives the width or the height of the last layout. The
    /// drag reads this one source, so it compares with the newest inline size while the layout rect is stale inside
    /// a drain.
    /// </remarks>
    /// <returns>The applied size in pixels.</returns>
    internal float2 AppliedSize()
    {
        Length width = Inline.Width;
        Length height = Inline.Height;
        float x = IsPixelSize(width)
            ? LayoutMath.BoundAxis(Style, FlexDirection.Row, width.Value, _bounds.X, _bounds.X)
            : Layout.Rect.Z;
        float y = IsPixelSize(height)
            ? LayoutMath.BoundAxis(Style, FlexDirection.Column, height.Value, _bounds.Y, _bounds.X)
            : Layout.Rect.W;
        return new float2(x, y);
    }

    /// <summary>
    /// Stores the range that keeps the title bar reachable, writes the shown place into X and Y of the layout rect,
    /// and writes the rect of each grip. The layout engine calls it after it gives the window and its parts their
    /// sizes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The formula. <c>m</c> is <paramref name="margin"/>, <c>bar</c> is the rect of the title bar in the window, and
    /// <c>close</c> is the rect of the close button in the bar. <c>W</c> and <c>H</c> are the width and the height.
    /// </para>
    /// <code>
    /// closeStart = clamp(close.X, 0, bar.W)
    /// closeEnd   = clamp(close.X + close.W, 0, bar.W)
    /// left       = closeStart                            // the bar before the close button
    /// right      = bar.W - closeEnd                      // the bar after the close button
    /// start, width = left >= right ? (0, left) : (closeEnd, right)
    /// if width == 0:  start, width = (0, bar.W)
    ///
    /// areaX = m.X + bar.X + start
    /// need  = max(0, min(48, width, bounds.X))
    /// min.X = need - areaX - width
    /// max.X = bounds.X - need - areaX
    ///
    /// min.Y = -(m.Y + bar.Y)
    /// max.Y = bounds.Y - (m.Y + bar.Y + bar.H)
    ///
    /// applied = max(min, min(max, Position))             // on each axis, the minimum wins
    /// </code>
    /// <para>The cases:</para>
    /// <list type="table">
    /// <listheader><term>Case</term><description>Result</description></listheader>
    /// <item>
    /// <term>The drag area is narrower than 48 pixels.</term>
    /// <description><c>need</c> is the width of the drag area, so the full drag area stays inside.</description>
    /// </item>
    /// <item>
    /// <term>The close button fills the bar.</term>
    /// <description>No drag area exists. The rule uses the full bar.</description>
    /// </item>
    /// <item>
    /// <term>The close button has <c>display: none</c>.</term>
    /// <description>Its rect is 0, so <c>right</c> is the full bar. The full bar is the drag area.</description>
    /// </item>
    /// <item>
    /// <term>The close button is at the start of the bar.</term>
    /// <description><c>right</c> is the larger part, so the rule uses the bar after the button.</description>
    /// </item>
    /// <item>
    /// <term>The viewport is narrower than 48 pixels.</term>
    /// <description><c>need</c> is the viewport width. The drag area covers the viewport.</description>
    /// </item>
    /// <item>
    /// <term>The viewport is lower than the title bar.</term>
    /// <description><c>max.Y</c> is below <c>min.Y</c>. The minimum wins, so the top of the bar shows.</description>
    /// </item>
    /// <item>
    /// <term>The title bar has <c>display: none</c>.</term>
    /// <description>Its rect is 0. The top-left corner of the window stays in the containing block.</description>
    /// </item>
    /// <item>
    /// <term>A bound is <c>NaN</c>.</term>
    /// <description>The range of that axis is minus infinity to infinity, so there is no clamp.</description>
    /// </item>
    /// <item>
    /// <term>The first layout did not run.</term>
    /// <description>The range is infinite on both axes.</description>
    /// </item>
    /// </list>
    /// <para>
    /// Example: a viewport of 800 x 600, a window of 300 x 200, a bar of 300 x 24, and a close button of 24 x 24 at
    /// x 276 of the bar. The range is x -228 to 752 and y 0 to 576.
    /// </para>
    /// <para>
    /// The clamp protects the title bar only. A top border or a top padding of the window can go above the containing
    /// block. The method marks no dirty bit and calls nothing.
    /// </para>
    /// <para>
    /// The resize: the method also stores <paramref name="bounds"/>, <c>areaX</c>, and the width of the drag area for
    /// <see cref="ResizeTo"/>. A <c>NaN</c> bound changes neither of the last two.
    /// </para>
    /// <para>
    /// The grips: the method calls <see cref="PlaceGrips"/> at its end. The
    /// engine laid out the grips before this call, and <see cref="PlaceGrips"/> replaces the result with the grip
    /// table. On a cache hit of the window, this method writes the same values again. On a cache hit of the parent,
    /// no code writes, and the rects are still valid.
    /// </para>
    /// </remarks>
    /// <param name="bounds">
    /// The size of the containing block: the padding box of the parent, or the available size for a root. <c>NaN</c>
    /// means no limit.
    /// </param>
    /// <param name="parentBorder">The left and the top border of the parent, or 0 for a root.</param>
    /// <param name="margin">The left and the top margin of the window, in pixels.</param>
    internal void Place(float2 bounds, float2 parentBorder, float2 margin)
    {
        _bounds = bounds;
        float4 bar = _titleBar.Layout.ComputedRect;
        float4 close = _closeButton.Layout.ComputedRect;
        float barWidth = bar.Z;
        float barHeight = bar.W;

        // The drag area: the larger part of the bar next to the close button.
        float closeStart = Clamp(close.X, 0f, barWidth);
        float closeEnd = Clamp(close.X + close.Z, 0f, barWidth);
        float start = 0f;
        float width = closeStart;
        if (barWidth - closeEnd > closeStart)
        {
            start = closeEnd;
            width = barWidth - closeEnd;
        }

        if (width == 0f)
        {
            start = 0f;
            width = barWidth;
        }

        float areaX = margin.X + bar.X + start;
        _areaX = areaX;
        _areaWidth = width;

        if (float.IsNaN(bounds.X))
        {
            _minimumPosition.X = float.NegativeInfinity;
            _maximumPosition.X = float.PositiveInfinity;
        }
        else
        {
            float need = MathF.Max(0f, MathF.Min(MinimumVisibleWidth, MathF.Min(width, bounds.X)));
            _minimumPosition.X = need - areaX - width;
            _maximumPosition.X = bounds.X - need - areaX;
        }

        if (float.IsNaN(bounds.Y))
        {
            _minimumPosition.Y = float.NegativeInfinity;
            _maximumPosition.Y = float.PositiveInfinity;
        }
        else
        {
            // The subtraction from 0 gives 0 and not the negative zero for a bar at the top of the window.
            float barY = margin.Y + bar.Y;
            _minimumPosition.Y = 0f - barY;
            _maximumPosition.Y = bounds.Y - (barY + barHeight);
        }

        float2 applied = AppliedPosition();
        ref LayoutNode layout = ref Layout;
        layout.ComputedRect.X = applied.X + parentBorder.X + margin.X;
        layout.ComputedRect.Y = applied.Y + parentBorder.Y + margin.Y;
        PlaceGrips();
    }

    /// <summary>
    /// Writes the rect of each grip from the grip table, counted from the border box of the window. The method reads
    /// Z and W of the own <see cref="LayoutNode.ComputedRect"/>, the final size of the window.
    /// </summary>
    /// <remarks>
    /// A rect holds pixels from the outer top-left corner of the window, so the table holds for each border width,
    /// each padding, each direction, a window in a layer, and a window that is a root. A band is
    /// <see cref="WindowResizeGrip.BandInside"/> pixels inside the border and <see cref="WindowResizeGrip.BandOutside"/>
    /// pixels outside it. A corner is <see cref="WindowResizeGrip.CornerSize"/> pixels wide. The method allocates
    /// nothing.
    /// </remarks>
    private void PlaceGrips()
    {
        float width = Layout.ComputedRect.Z;
        float height = Layout.ComputedRect.W;
        foreach (WindowResizeGrip grip in _grips)
        {
            grip.Layout.ComputedRect = GripRect(grip.Edges, width, height);
        }
    }

    /// <summary>Gives the rect of one row of the grip table.</summary>
    /// <param name="edges">The edges of the grip.</param>
    /// <param name="width">The width of the window.</param>
    /// <param name="height">The height of the window.</param>
    /// <returns>X, Y, the width, and the height, in pixels from the outer top-left corner of the window.</returns>
    private static float4 GripRect(WindowEdges edges, float width, float height)
    {
        const float Outside = WindowResizeGrip.BandOutside;
        const float Band = WindowResizeGrip.BandInside + WindowResizeGrip.BandOutside;
        const float Corner = WindowResizeGrip.CornerSize;
        const float CornerStart = WindowResizeGrip.CornerSize - WindowResizeGrip.BandOutside;

        return edges switch
        {
            WindowEdges.Top => new float4(-Outside, -Outside, width + Band, Band),
            WindowEdges.Bottom => new float4(-Outside, height - Outside, width + Band, Band),
            WindowEdges.Left => new float4(-Outside, -Outside, Band, height + Band),
            WindowEdges.Right => new float4(width - Outside, -Outside, Band, height + Band),
            WindowEdges.Left | WindowEdges.Top => new float4(-Outside, -Outside, Corner, Corner),
            WindowEdges.Right | WindowEdges.Top => new float4(width - CornerStart, -Outside, Corner, Corner),
            WindowEdges.Left | WindowEdges.Bottom => new float4(-Outside, height - CornerStart, Corner, Corner),
            WindowEdges.Right | WindowEdges.Bottom => new float4(width - CornerStart, height - CornerStart, Corner, Corner),
            _ => new float4(-Outside, -Outside, 0f, 0f),
        };
    }

    /// <summary>
    /// Writes a dragged position into <see cref="Position"/>, after the clamp with the stored range. A value that is not
    /// finite gives nothing.
    /// </summary>
    /// <remarks>
    /// The method writes only a new value, and the inline write marks <see cref="DirtyFlags.Style"/>. It stores the
    /// clamped value, so a later growth of the viewport does not move a window that the player put at an edge. The
    /// method then calls <see cref="Moved"/> once, after the one write. A value that changes nothing calls nothing.
    /// </remarks>
    /// <param name="value">The new position in pixels.</param>
    internal void DragTo(float2 value)
    {
        if (!float.IsFinite(value.X) || !float.IsFinite(value.Y))
        {
            return;
        }

        float2 clamped = ClampToRange(value);
        float2 old = Position;
        if (clamped.X == old.X && clamped.Y == old.Y)
        {
            return;
        }

        Position = clamped;
        Moved?.Invoke(this);
    }

    /// <summary>
    /// Resizes the window from the press start and the total delta: it writes the inline width and height, and
    /// <see cref="Position"/> for a left or a top edge. A delta component that is not finite gives nothing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The formula. <paramref name="start"/> is (X, Y, W0, H0). <c>V</c> is <c>max(0, min(48, bounds.X))</c>.
    /// <c>insets</c> is the sum of the two content insets of the axis. <c>areaX</c>, <c>areaWidth</c>, <c>bounds</c>,
    /// <c>minimumPosition</c>, and <c>maximumPosition</c> come from the last <see cref="Place"/> call, and <c>L</c> is
    /// the width of that layout.
    /// </para>
    /// <code>
    /// // The size limits, on each axis.
    /// low  = the style minimum in pixels when it is 0 or more, else the floor
    /// high = the style maximum in pixels when it is 0 or more, else infinity
    /// low  = max(low, insets)
    /// floor of X = 96            floor of Y = title bar height + 24
    ///
    /// // The predicted width of the drag area for a window width w.
    /// area(w) = areaWidth + (w - L)
    ///
    /// // The reach on X, only when bounds.X is not NaN.
    /// Right edge:  s = X + areaX                         // the start of the area does not move
    /// Left edge:   s = bounds.X - (X + areaX + area(W0)) // the end of the area does not move
    /// if s &lt; 0:             low  = max(low,  W0 + (V - s) - area(W0))
    /// if bounds.X - s &lt; V:  high = min(high, W0 + (bounds.X - s) - area(W0))
    ///
    /// // The reach on Y, only for the top edge.
    /// low  = max(low,  H0 + Y - maximumPosition.Y)
    /// high = min(high, H0 + Y - minimumPosition.Y)
    ///
    /// // The start value is always in the range.
    /// low  = min(low, start size)
    /// high = max(high, start size)
    ///
    /// Right:   W = max(low, min(high, W0 + delta.X))     newX = X
    /// Left:    W = max(low, min(high, W0 - delta.X))     newX = X + (W0 - W)
    /// Bottom:  H = max(low, min(high, H0 + delta.Y))     newY = Y
    /// Top:     H = max(low, min(high, H0 - delta.Y))     newY = Y + (H0 - H)
    /// </code>
    /// <para>
    /// The write: the method compares each dragged axis with <see cref="AppliedSize"/>. For a left or a top edge, it
    /// also compares the new position with <see cref="AppliedPosition"/>, so a clamp of the viewport alone is no
    /// change. The method returns when nothing changed. It else writes each changed axis, so an auto value of the other
    /// axis stays auto. It then writes <see cref="Position"/> when the new position differs, and calls
    /// <see cref="Moved"/> one time after that write. It calls <see cref="Resized"/> one time at the end, and only for
    /// a changed size, so a move that brings the far edge back calls <see cref="Moved"/> with no
    /// <see cref="Resized"/>. Both new values are in place before <see cref="Moved"/> runs.
    /// </para>
    /// <para>The cases:</para>
    /// <list type="table">
    /// <listheader><term>Case</term><description>Result</description></listheader>
    /// <item>
    /// <term>The minimum or the maximum stops the edge.</term>
    /// <description>The opposite edge stands still. For a left or a top edge, the position stops too.</description>
    /// </item>
    /// <item>
    /// <term>The size is below the floor or above a limit at the press.</term>
    /// <description>
    /// The start value widens the range, so the size does not jump. A small window can grow, and it cannot shrink.
    /// </description>
    /// </item>
    /// <item>
    /// <term>The minimum is above the maximum.</term>
    /// <description>The range holds one value, so the axis does not resize.</description>
    /// </item>
    /// <item>
    /// <term>The style has no minimum, and its maximum is below the floor.</term>
    /// <description>The start value and the maximum bound the range.</description>
    /// </item>
    /// <item>
    /// <term>The window is partly off the left side, and the right edge shrinks.</term>
    /// <description>The edge stops when 48 pixels of the drag area stay in the containing block.</description>
    /// </item>
    /// <item>
    /// <term>The window is partly off the right side, and the left edge shrinks.</term>
    /// <description>The same rule on the other side.</description>
    /// </item>
    /// <item>
    /// <term>The left edge moves out past the left side.</term>
    /// <description>No stop. The end of the drag area stays in the containing block.</description>
    /// </item>
    /// <item>
    /// <term>The drag area is narrower than 48 pixels and near a side.</term>
    /// <description>
    /// A growth stops when the drag area reaches the side, because the full area must stay inside at that width.
    /// </description>
    /// </item>
    /// <item>
    /// <term>The top edge goes above the containing block.</term>
    /// <description>The edge stops when the top of the title bar is at 0.</description>
    /// </item>
    /// <item>
    /// <term>The top edge goes down past the bottom.</term>
    /// <description>The edge stops when the full bar still fits above the bottom, or earlier at the minimum.</description>
    /// </item>
    /// <item>
    /// <term>The right or the bottom edge goes past the containing block.</term>
    /// <description>No stop.</description>
    /// </item>
    /// <item>
    /// <term>The viewport is lower than the title bar.</term>
    /// <description>The top edge does not move.</description>
    /// </item>
    /// <item>
    /// <term>A bound is <c>NaN</c>.</term>
    /// <description>No reach limit on that axis. A percent limit counts as not set.</description>
    /// </item>
    /// <item>
    /// <term>The title bar has a fixed width, or the close button does not follow the end of the bar.</term>
    /// <description>
    /// The prediction of <c>area</c> is wrong. <see cref="Place"/> then moves the shown window, so the bar stays
    /// reachable.
    /// </description>
    /// </item>
    /// <item>
    /// <term>The bar is not wider than the close button, at the start or at any move of the drag.</term>
    /// <description>
    /// The prediction of <c>area</c> is wrong. <see cref="Place"/> then moves the shown window, so the bar stays
    /// reachable. Keep the minimum width above the width of the close button plus the insets.
    /// </description>
    /// </item>
    /// <item>
    /// <term>The delta is not finite, for example after a cursor leave.</term>
    /// <description>Nothing changes. The next finite move continues.</description>
    /// </item>
    /// </list>
    /// <para>
    /// Example: a viewport of 800 x 600, a window of 300 x 200 at (100, 100), a bar of 24, and a close button of 24.
    /// Then <c>areaX</c> is 0, <c>areaWidth</c> is 276, <c>L</c> is 300, and <c>V</c> is 48. The drag starts at
    /// (102, 102) on the top-left corner, so the start is (100, 100, 300, 200).
    /// </para>
    /// <list type="number">
    /// <item><description>A move to (52, 42) gives the position (50, 40) and the size 350 x 260.</description></item>
    /// <item><description>
    /// A move to (52, -58) gives the delta y -160. The height limit is 200 + 100 - 0 = 300, so the position is (50, 0)
    /// and the size is 350 x 300.
    /// </description></item>
    /// <item><description>
    /// A move to (52, -8) gives the delta y -110. The height stays 300 and nothing runs, because the pointer is still
    /// above its point.
    /// </description></item>
    /// <item><description>
    /// A move to (52, 22) gives the position (50, 20) and the size 350 x 280. The right edge is 400 and the bottom edge
    /// is 300 after each move.
    /// </description></item>
    /// </list>
    /// <para>
    /// Each move reads the same start and the total delta, so two moves in one drain equal two updates. <c>L</c> and
    /// <c>areaWidth</c> come from the same layout, so <c>area(w)</c> gives the same value before and after a new layout.
    /// The inline write marks <see cref="DirtyFlags.Style"/>, so the next update lays out again. The method allocates
    /// nothing.
    /// </para>
    /// </remarks>
    /// <param name="edges">The edges of the grip that runs the drag.</param>
    /// <param name="start">The shown position and the shown size at the press: X, Y, width, and height.</param>
    /// <param name="delta">The total pointer distance from the anchor, in pixels.</param>
    internal void ResizeTo(WindowEdges edges, in float4 start, float2 delta)
    {
        if (!float.IsFinite(delta.X) || !float.IsFinite(delta.Y))
        {
            return;
        }

        float2 applied = AppliedSize();
        float2 size = applied;
        float2 position = new(start.X, start.Y);
        bool fromLeft = (edges & WindowEdges.Left) != 0;
        bool fromTop = (edges & WindowEdges.Top) != 0;

        // The parentheses in the two position terms matter: a size that does not change gives the exact start position.
        if (fromLeft || (edges & WindowEdges.Right) != 0)
        {
            float2 range = WidthRange(fromLeft, in start);
            size.X = Clamp(fromLeft ? start.Z - delta.X : start.Z + delta.X, range.X, range.Y);
            position.X = fromLeft ? start.X + (start.Z - size.X) : start.X;
        }

        if (fromTop || (edges & WindowEdges.Bottom) != 0)
        {
            float2 range = HeightRange(fromTop, in start);
            size.Y = Clamp(fromTop ? start.W - delta.Y : start.W + delta.Y, range.X, range.Y);
            position.Y = fromTop ? start.Y + (start.W - size.Y) : start.Y;
        }

        // An axis with no dragged edge still holds its applied size, so it never counts as changed.
        bool widthChanged = size.X != applied.X;
        bool heightChanged = size.Y != applied.Y;

        // A minimum that grows inside a drag changes the shown size and keeps the position, so the far edge moves. The
        // dragged place then differs from the shown place, while the limited size equals the shown size. Read the
        // shown place, so a clamp of the viewport alone is no change.
        float2 shown = AppliedPosition();
        bool placeChanged = (fromLeft && position.X != shown.X) || (fromTop && position.Y != shown.Y);
        if (!widthChanged && !heightChanged && !placeChanged)
        {
            return;
        }

        if (widthChanged)
        {
            Inline.Width = size.X;
        }

        if (heightChanged)
        {
            Inline.Height = size.Y;
        }

        float2 old = Position;
        if (position.X != old.X || position.Y != old.Y)
        {
            Position = position;
            Moved?.Invoke(this);
        }

        // A move that only brings the far edge back changes no size, so it reports no resize.
        if (widthChanged || heightChanged)
        {
            Resized?.Invoke(this);
        }
    }

    /// <summary>Gives the range of the width for a resize, by the formula of <see cref="ResizeTo"/>.</summary>
    /// <param name="fromLeft"><see langword="true"/> for the left edge, or <see langword="false"/> for the right edge.</param>
    /// <param name="start">The shown position and the shown size at the press.</param>
    /// <returns>The smallest width in X and the largest width in Y. The range holds the start width.</returns>
    private float2 WidthRange(bool fromLeft, in float4 start)
    {
        float4 insets = Layout.ContentInsets;
        float2 range = SizeLimits(FlexDirection.Row, _bounds.X, FloorWidth, insets.X + insets.Z);
        if (!float.IsNaN(_bounds.X))
        {
            // The side of the drag area that the drag does not move, as a distance from its side of the containing block.
            float visible = MathF.Max(0f, MathF.Min(MinimumVisibleWidth, _bounds.X));
            float area = _areaWidth + (start.Z - Layout.Rect.Z);
            float side = fromLeft ? _bounds.X - (start.X + _areaX + area) : start.X + _areaX;
            float room = _bounds.X - side;
            if (side < 0f)
            {
                range.X = MathF.Max(range.X, start.Z + (visible - side) - area);
            }

            if (room < visible)
            {
                range.Y = MathF.Min(range.Y, start.Z + room - area);
            }
        }

        return new float2(MathF.Min(range.X, start.Z), MathF.Max(range.Y, start.Z));
    }

    /// <summary>Gives the range of the height for a resize, by the formula of <see cref="ResizeTo"/>.</summary>
    /// <remarks>
    /// The range of the position on Y does not depend on the height, so the stored range gives the reach. A <c>NaN</c>
    /// bound gives an infinite stored range, so it sets no limit here.
    /// </remarks>
    /// <param name="fromTop"><see langword="true"/> for the top edge, or <see langword="false"/> for the bottom edge.</param>
    /// <param name="start">The shown position and the shown size at the press.</param>
    /// <returns>The smallest height in X and the largest height in Y. The range holds the start height.</returns>
    private float2 HeightRange(bool fromTop, in float4 start)
    {
        float4 insets = Layout.ContentInsets;
        float floor = _titleBar.Layout.Rect.W + FloorContentHeight;
        float2 range = SizeLimits(FlexDirection.Column, _bounds.Y, floor, insets.Y + insets.W);
        if (fromTop)
        {
            range.X = MathF.Max(range.X, start.W + start.Y - _maximumPosition.Y);
            range.Y = MathF.Min(range.Y, start.W + start.Y - _minimumPosition.Y);
        }

        return new float2(MathF.Min(range.X, start.W), MathF.Max(range.Y, start.W));
    }

    /// <summary>Gives the size limits of one axis: the style limits, the floor, and the content insets.</summary>
    /// <remarks>A limit that does not resolve, such as a percent of a <c>NaN</c> bound, counts as not set.</remarks>
    /// <param name="axis">The axis: a row for the width, or a column for the height.</param>
    /// <param name="bound">The size of the containing block on the axis, for a percent.</param>
    /// <param name="floor">The minimum when the style has none.</param>
    /// <param name="insets">The sum of the padding and the border on the axis.</param>
    /// <returns>The minimum in X, and the maximum or infinity in Y. The minimum can be above the maximum.</returns>
    private float2 SizeLimits(FlexDirection axis, float bound, float floor, float insets)
    {
        // A compare with NaN is false, so an undefined limit takes the else value.
        float minimum = LayoutMath.ResolvedMinDimension(in Style, axis, bound);
        float maximum = LayoutMath.ResolvedMaxDimension(in Style, axis, bound);
        return new float2(
            MathF.Max(minimum >= 0f ? minimum : floor, insets),
            maximum >= 0f ? maximum : float.PositiveInfinity);
    }

    /// <summary>
    /// The close handler of each window. It finds the window through the parent of the button, which is the
    /// <see cref="WindowTitleBar"/>, and calls that window's <see cref="CloseRequested"/> only while the window is
    /// <see cref="Closable"/>.
    /// </summary>
    /// <remarks>
    /// The button is a direct child of the bar, so the parent is always a bar of a window. The input pass runs before
    /// the style pass and the layout pass, so the hit test and the focus check can still reach a button that a set of
    /// <see cref="Closable"/> hid. The property test covers that case. It reads the inline value, so it has no delay.
    /// The method allocates nothing on the call path.
    /// </remarks>
    /// <param name="button">The close button that was clicked.</param>
    private static void ReportClose(Button button)
    {
        if (button.Parent is WindowTitleBar bar && bar.Window.Closable)
        {
            bar.Window.CloseRequested?.Invoke(bar.Window);
        }
    }

    /// <summary>Clamps a position with the stored range. On each axis the minimum wins.</summary>
    /// <param name="value">The position in pixels. Both components are finite.</param>
    /// <returns>The clamped position.</returns>
    private float2 ClampToRange(float2 value)
    {
        return new float2(
            Clamp(value.X, _minimumPosition.X, _maximumPosition.X),
            Clamp(value.Y, _minimumPosition.Y, _maximumPosition.Y));
    }

    /// <summary>Clamps a value. The minimum wins when it is above the maximum. <see cref="Math"/> throws there.</summary>
    /// <param name="value">The value.</param>
    /// <param name="minimum">The minimum.</param>
    /// <param name="maximum">The maximum.</param>
    /// <returns>The clamped value.</returns>
    private static float Clamp(float value, float minimum, float maximum)
    {
        return MathF.Max(minimum, MathF.Min(maximum, value));
    }

    /// <summary>Gives the pixel value of a length, or 0 for another unit or a value that is not finite.</summary>
    /// <param name="length">The inline length.</param>
    /// <returns>The pixel value.</returns>
    private static float PixelValue(Length length)
    {
        return length.Unit == LengthUnit.Pixel && float.IsFinite(length.Value) ? length.Value : 0f;
    }

    /// <summary>Tells if a length holds a usable pixel size: unit pixel, finite, and 0 or more.</summary>
    /// <param name="length">The inline length.</param>
    /// <returns><see langword="true"/> when the length gives a pixel size.</returns>
    private static bool IsPixelSize(Length length)
    {
        return length.Unit == LengthUnit.Pixel && float.IsFinite(length.Value) && length.Value >= 0f;
    }

    /// <summary>Gives the value, or 0 when the value is not finite.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The finite value, or 0.</returns>
    private static float FiniteOrZero(float value)
    {
        return float.IsFinite(value) ? value : 0f;
    }

    /// <summary>The create-info of a <see cref="WindowChrome"/>.</summary>
    /// <remarks>The create-info has no required member: each member has a safe default.</remarks>
    public struct CreateInfo
    {
        /// <summary>The title text. The window encodes it to UTF-8 one time. <see langword="null"/> gives an empty title.</summary>
        /// <remarks>Set <see cref="Title"/> or <see cref="LocalizedTitle"/>, not both.</remarks>
        public string? Title;

        /// <summary>
        /// The localizable title. The window encodes <see cref="LString.Localized"/> to UTF-8 one time.
        /// <see langword="null"/> gives no localizable title.
        /// </summary>
        /// <remarks>
        /// Set <see cref="Title"/> or <see cref="LocalizedTitle"/>, not both. Call
        /// <see cref="UiContext.RefreshLocalizedText"/> after a locale change.
        /// </remarks>
        public LString? LocalizedTitle;

        /// <summary>The start position in pixels. The default is (0, 0).</summary>
        public float2 Position;

        /// <summary>
        /// The start size in pixels, the border box. The constructor writes it through the
        /// <see cref="WindowChrome.Size"/> property, so a component that is not above 0 leaves the sheet in charge.
        /// The default is (0, 0): the sheet gives the size.
        /// </summary>
        public float2 Size;

        /// <summary>
        /// The smallest size in pixels, the border box. The constructor writes it through the
        /// <see cref="WindowChrome.MinimumSize"/> property, so a component that is not above 0 leaves the sheet
        /// minimum or the built-in floor in charge. The default is (0, 0).
        /// </summary>
        public float2 MinimumSize;
    }
}
