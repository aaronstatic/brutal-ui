using System;
using Brutal.Numerics;

namespace BrutalUi.Core;

/// <summary>
/// An invisible resize grip of a <see cref="WindowChrome"/>: one edge or one corner. A left press on the grip and a
/// pointer move resize the window with the pointer.
/// </summary>
/// <remarks>
/// <para>
/// The rect: the grip holds no size of its own. <see cref="WindowChrome.Place"/> writes the rect of each grip after
/// it places the window, from the grip table of the plan. A rect counts from the border box of the window, so the
/// band reaches 4 pixels outside the border, and a corner reaches past the corner of the window. The window
/// holds eight grips: the four edges, then the four corners on top of them.
/// </para>
/// <para>
/// The inline values: the constructor writes <see cref="PositionType.Absolute"/> with a size of 0, and locks the
/// paint values: <see cref="Core.Display.Flex"/>, an opacity of 1, a transparent background, and a border of 0. The
/// first three keep the grip out of the flex flow and skip its measurement. The other four stop a rule with only a
/// state, such as <c>:hover</c>, from the paint or the hide of a grip.
/// </para>
/// <para>
/// The type: the grip overrides <see cref="Element.TypeId"/> with the interned name <c>WindowResizeGrip</c>, so a
/// rule for the type <c>Element</c> does not match it. The grip has no class and no children. A sheet does not
/// style it. The grip is not focusable, so the Tab order does not change.
/// </para>
/// <para>
/// The drag: the grip implements <see cref="IDragCapture"/>, as the title bar does. The press stores the pointer
/// anchor and the shown rect of the window as the start. Each drag move computes the new size from the start and the
/// total delta, so two moves in one drain give the same result as two updates. The release clears the anchor, as
/// <see cref="OnStatesChanged"/> shows, so a stale anchor does not live to the next gesture. A move that is not a
/// drag move writes no anchor and walks on. A drag with no anchor stores the anchor and changes nothing, so a press
/// that no handler reaches still starts the next drag from a fresh anchor. The press and each drag move stop the
/// walk, because the grip uses the event.
/// </para>
/// <para>
/// The active rule: the grip starts no drag, continues no drag, and captures no move while its window cannot
/// resize, so while <see cref="WindowChrome.Resizable"/> is <see langword="false"/> or the window is disabled. A
/// change inside a drag ends the drag at once and keeps the last size, because the move handler and the capture
/// query clear the anchor.
/// </para>
/// <para>
/// The anchor rule follows <see cref="WindowTitleBar"/>. A press on the grip clears the keyboard focus, as a press
/// on the bar does, because the grip takes no focus.
/// </para>
/// <para>
/// The cursor: while the window can resize, the grip asks for the resize shape of its edge or corner through
/// <see cref="Element.CursorShape"/>, and <see cref="UiContext.CursorShape"/> passes it to the game. With
/// <see cref="WindowChrome.Resizable"/> false or a disabled window, the grip asks for no shape.
/// </para>
/// </remarks>
internal sealed class WindowResizeGrip : Element, IDragCapture
{
    /// <summary>The width of the grab band inside the border of the window, in pixels.</summary>
    internal const float BandInside = 4f;

    /// <summary>The width of the grab band outside the border of the window, in pixels.</summary>
    internal const float BandOutside = 4f;

    /// <summary>The width and the height of a corner grip, in pixels.</summary>
    internal const float CornerSize = 16f;

    /// <summary>The type id of each grip.</summary>
    private static readonly ElementTypeId s_typeId = ElementType.Intern("WindowResizeGrip");

    /// <summary>
    /// The press handler of each grip. The delegate has no target, so each grip shares it, and the constructor
    /// allocates no delegate.
    /// </summary>
    private static readonly UiEventHandler<PointerEvent> s_pointerDown = HandlePointerDown;

    /// <summary>
    /// The move handler of each grip. The delegate has no target, so each grip shares it, and the constructor
    /// allocates no delegate.
    /// </summary>
    private static readonly UiEventHandler<PointerEvent> s_pointerMove = HandlePointerMove;

    /// <summary>The value of <see cref="_anchor"/> that means no anchor: both components are NaN.</summary>
    private static readonly float2 NoAnchor = new(float.NaN, float.NaN);

    /// <summary>The window that this grip resizes.</summary>
    private readonly WindowChrome _window;

    /// <summary>The edges that this grip drags.</summary>
    private readonly WindowEdges _edges;

    /// <summary>
    /// The pointer position at the press, or <see cref="NoAnchor"/>. It is data only: the press target of the
    /// context tells if a drag runs.
    /// </summary>
    private float2 _anchor;

    /// <summary>
    /// The shown position and the shown size of the window at the press: X, Y, width, and height. A drag move reads
    /// this start with the total delta, so a stale layout rect inside a drain changes nothing.
    /// </summary>
    private float4 _start;

    /// <summary>Creates the grip of a window, and writes the inline values and the two drag handlers.</summary>
    /// <param name="window">The window that this grip resizes.</param>
    /// <param name="edges">The edges that this grip drags.</param>
    internal WindowResizeGrip(WindowChrome window, WindowEdges edges)
    {
        _window = window;
        _edges = edges;
        _anchor = NoAnchor;
        OnPointerDown = s_pointerDown;
        OnPointerMove = s_pointerMove;

        Inline.Position = PositionType.Absolute;
        Inline.Width = 0f;
        Inline.Height = 0f;
        Inline.Display = Display.Flex;
        Inline.Opacity = 1f;
        Inline.BackgroundColor = Rgba8.Transparent;
        Inline.BorderWidth = LengthEdges.All(0f);
    }

    /// <summary>Gets the edges of this grip, for the rect table of <see cref="WindowChrome"/>.</summary>
    internal WindowEdges Edges => _edges;

    /// <summary>Gets the type id of the grip: <c>WindowResizeGrip</c>.</summary>
    public override ElementTypeId TypeId => s_typeId;

    /// <summary>
    /// Gets the shape of the grip table while the window can resize, and <see cref="UiCursorShape.Default"/> else.
    /// </summary>
    /// <remarks>
    /// The top and the bottom edge give <see cref="UiCursorShape.ResizeNs"/>, the left and the right edge give
    /// <see cref="UiCursorShape.ResizeEw"/>, and each corner gives its diagonal shape. The read calls
    /// <see cref="WindowChrome.CanResize"/>, so <see cref="WindowChrome.Resizable"/> false and a disabled window
    /// give <see cref="UiCursorShape.Default"/> at once, with no pointer event. The read allocates nothing.
    /// </remarks>
    internal override UiCursorShape CursorShape => _window.CanResize ? ShapeOf(_edges) : UiCursorShape.Default;

    /// <summary>
    /// Gets a value that tells if the grip takes the moves of its drag: <see langword="true"/> unless the window
    /// cannot resize or the grip is hidden. A <see langword="false"/> result also clears the anchor.
    /// </summary>
    /// <remarks>
    /// The context reads this property for each move while the grip holds the left press, also when the pointer is
    /// off the grip. A window that is not <see cref="WindowChrome.Resizable"/>, a disabled window, and a hidden grip
    /// get no move, so this query is the last place inside a gesture where the grip can clear the anchor. The clear
    /// stops a set to <see langword="true"/>, a re-enable, and a show inside the same gesture from dragging from a
    /// stale anchor, as the bar does.
    /// </remarks>
    bool IDragCapture.CapturesMoves
    {
        get
        {
            if (!_window.CanResize || !FocusWalk.IsShown(this))
            {
                _anchor = NoAnchor;
                return false;
            }

            return true;
        }
    }

    /// <summary>
    /// Clears the anchor when a release takes the <see cref="PseudoStates.Active"/> state off the grip, so the next
    /// gesture cannot resize from the anchor of an old one.
    /// </summary>
    /// <remarks>
    /// The context clears <see cref="PseudoStates.Active"/> at the end of each release, also for a release off the
    /// grip, so this hook covers both release places. The setter writes the new value before it calls the hook, so
    /// a press that adds the state keeps the anchor of the new drag. The hook marks no dirty bit of its own and
    /// allocates nothing.
    /// </remarks>
    internal override void OnStatesChanged()
    {
        if ((States & PseudoStates.Active) == 0)
        {
            _anchor = NoAnchor;
        }
    }

    /// <summary>Stores the pointer anchor and the shown start rect of the window.</summary>
    /// <param name="position">The pointer position in viewport pixels.</param>
    private void SetAnchor(float2 position)
    {
        float2 place = _window.AppliedPosition();
        float2 size = _window.AppliedSize();
        _anchor = position;
        _start = new float4(place.X, place.Y, size.X, size.Y);
    }

    /// <summary>
    /// The press handler. It stores the anchor and the start rect while the window can resize. The window does not
    /// resize at the press.
    /// </summary>
    /// <param name="e">The press event.</param>
    private static void HandlePointerDown(ref PointerEvent e)
    {
        if (e.Header.CurrentTarget is not WindowResizeGrip grip
            || !WidgetInput.IsDragStart(grip, in e)
            || !grip._window.CanResize)
        {
            return;
        }

        e.Header.StopPropagation();
        grip.SetAnchor(e.Position);
    }

    /// <summary>
    /// The move handler. It resizes the window by the total delta from the anchor while the grip holds the left
    /// press and the window can resize. It stops the walk also when the window does not resize.
    /// </summary>
    /// <param name="e">The move event.</param>
    private static void HandlePointerMove(ref PointerEvent e)
    {
        if (e.Header.CurrentTarget is not WindowResizeGrip grip)
        {
            return;
        }

        if (!WidgetInput.IsDragMove(grip, in e) || !grip._window.CanResize)
        {
            grip._anchor = NoAnchor;
            return;
        }

        e.Header.StopPropagation();
        if (float.IsNaN(grip._anchor.X))
        {
            grip.SetAnchor(e.Position);
            return;
        }

        grip._window.ResizeTo(grip._edges, in grip._start, e.Position - grip._anchor);
    }

    /// <summary>
    /// Maps the edges of a grip to its cursor shape, by the grip table. A value that is not one of the eight grip
    /// rows gives <see cref="UiCursorShape.Default"/>.
    /// </summary>
    /// <param name="edges">The edges of the grip.</param>
    /// <returns>The wanted cursor shape.</returns>
    private static UiCursorShape ShapeOf(WindowEdges edges)
    {
        return edges switch
        {
            WindowEdges.Top or WindowEdges.Bottom => UiCursorShape.ResizeNs,
            WindowEdges.Left or WindowEdges.Right => UiCursorShape.ResizeEw,
            (WindowEdges.Left | WindowEdges.Top) or (WindowEdges.Right | WindowEdges.Bottom) => UiCursorShape.ResizeNwse,
            (WindowEdges.Right | WindowEdges.Top) or (WindowEdges.Left | WindowEdges.Bottom) => UiCursorShape.ResizeNesw,
            _ => UiCursorShape.Default,
        };
    }
}
