using Brutal.Numerics;

namespace BrutalUi.Core;

/// <summary>
/// The title bar of a <see cref="WindowChrome"/>: the drag area. A left press on the bar and a pointer move move the
/// window with the pointer.
/// </summary>
/// <remarks>
/// <para>
/// The grab rule (Decision 4): <c>_grab</c> holds the pointer position minus the applied window position, from the
/// drag press or the last drag move. Each drag move writes the pointer position minus <c>_grab</c> into the window
/// position, so the window follows the pointer with no jump. A press sets the grab and moves nothing.
/// </para>
/// <para>
/// The anchor rule: <see cref="NoAnchor"/> (both components NaN) means no anchor. A move that is not a drag move
/// writes <see cref="NoAnchor"/> and walks on, so a stale anchor does not live to the next gesture. A drag move with
/// no anchor stops the walk, stores the anchor, and moves nothing. An ancestor capture handler can stop a press, so
/// the bar gets no press and no anchor; the first move then sets the anchor and the later moves drag.
/// </para>
/// <para>
/// The stop rule: the press and each drag move stop the walk, because the bar uses the event. A press on the close
/// button has the button as the hit element, so the bar is not the press target and no drag starts.
/// </para>
/// <para>
/// The capture rule: the bar implements <see cref="IDragCapture"/>. While the bar holds the left press with no chord,
/// each pointer move with no target walks to the bar, also when the pointer leaves the bar. A disabled bar or a
/// disabled window captures no move, so it stops the drag.
/// </para>
/// <para>
/// The disabled rule: a window that holds <see cref="PseudoStates.Disabled"/> starts no drag, continues no drag, and
/// captures no move. The two <see cref="WidgetInput"/> checks read the bar itself, and the bar's handlers read the
/// window. A disable during a drag ends the drag at once, and the capture query of the next move clears the anchor,
/// also when the pointer is off the bar, so re-enabling inside the same gesture starts no drag from a stale anchor.
/// A disabled window does not disable its close button: the bit blocks user input on the element that holds it only.
/// </para>
/// <para>
/// The bar takes no focus and no key, and it sets no cursor shape. The game adds no child to the bar: the window
/// builds the bar with the title and the close button. A pickable child in the bar takes the press, so it stops the
/// drag.
/// </para>
/// </remarks>
internal sealed class WindowTitleBar : Element, IDragCapture
{
    /// <summary>
    /// The press handler of each bar. The delegate has no target, so each bar shares it, and the constructor allocates
    /// no delegate.
    /// </summary>
    private static readonly UiEventHandler<PointerEvent> s_pointerDown = HandlePointerDown;

    /// <summary>
    /// The move handler of each bar. The delegate has no target, so each bar shares it, and the constructor allocates
    /// no delegate.
    /// </summary>
    private static readonly UiEventHandler<PointerEvent> s_pointerMove = HandlePointerMove;

    /// <summary>The value of <see cref="_grab"/> that means no anchor: both components are NaN.</summary>
    private static readonly float2 NoAnchor = new(float.NaN, float.NaN);

    /// <summary>The window that this bar moves.</summary>
    private readonly WindowChrome _window;

    /// <summary>
    /// The pointer position minus the applied window position, from the drag press or the last drag move, or
    /// <see cref="NoAnchor"/>. It is data only: the press target of the context tells if a drag runs.
    /// </summary>
    private float2 _grab;

    /// <summary>Creates the title bar of a window, and writes the two drag handlers.</summary>
    /// <param name="window">The window that this bar moves.</param>
    internal WindowTitleBar(WindowChrome window)
    {
        _window = window;
        OnPointerDown = s_pointerDown;
        OnPointerMove = s_pointerMove;
        _grab = NoAnchor;
    }

    /// <summary>
    /// Gets a value that tells if the bar takes the moves of its drag: <see langword="true"/> unless the bar or its
    /// window is disabled, or the bar is hidden. A <see langword="false"/> result also clears the grab anchor.
    /// </summary>
    /// <remarks>
    /// The context reads this property for each move while the bar holds the left press, also when the pointer is
    /// off the bar. A disabled or hidden bar gets no move, so this query is the last place where the bar can clear
    /// the anchor. The clear stops a re-enable or a show inside the same gesture from dragging from a stale anchor
    /// (CR-1, Decision 29).
    /// </remarks>
    bool IDragCapture.CapturesMoves
    {
        get
        {
            if ((States & PseudoStates.Disabled) != 0 || WindowIsDisabled || !FocusWalk.IsShown(this))
            {
                _grab = NoAnchor;
                return false;
            }

            return true;
        }
    }

    /// <summary>Gets the window that this bar moves, for the close handler of the window.</summary>
    internal WindowChrome Window => _window;

    /// <summary>Gets a value that tells if the window holds <see cref="PseudoStates.Disabled"/>.</summary>
    private bool WindowIsDisabled => (_window.States & PseudoStates.Disabled) != 0;

    /// <summary>
    /// The press handler. It stores the grab when the press starts a drag on the bar of a window that is not
    /// disabled. The window does not move at the press.
    /// </summary>
    /// <param name="e">The press event.</param>
    private static void HandlePointerDown(ref PointerEvent e)
    {
        if (e.Header.CurrentTarget is not WindowTitleBar bar
            || !WidgetInput.IsDragStart(bar, in e)
            || bar.WindowIsDisabled)
        {
            return;
        }

        e.Header.StopPropagation();
        bar._grab = e.Position - bar._window.AppliedPosition();
    }

    /// <summary>
    /// The move handler. It moves the window by the pointer position minus the grab while the bar holds the left
    /// press and neither the bar nor the window is disabled. It stops the walk also when the window does not move.
    /// </summary>
    /// <param name="e">The move event.</param>
    private static void HandlePointerMove(ref PointerEvent e)
    {
        if (e.Header.CurrentTarget is not WindowTitleBar bar)
        {
            return;
        }

        if (!WidgetInput.IsDragMove(bar, in e) || bar.WindowIsDisabled)
        {
            bar._grab = NoAnchor;
            return;
        }

        e.Header.StopPropagation();
        if (float.IsNaN(bar._grab.X))
        {
            bar._grab = e.Position - bar._window.AppliedPosition();
            return;
        }

        bar._window.DragTo(e.Position - bar._grab);
    }
}
