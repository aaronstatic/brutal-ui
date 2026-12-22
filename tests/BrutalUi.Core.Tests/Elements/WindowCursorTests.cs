using Brutal.Numerics;
using Xunit;

namespace BrutalUi.Core.Tests;

/// <summary>
/// The cursor request of <see cref="UiContext.CursorShape"/>: the shape of each grip, and each row of the state
/// table of the plan.
/// </summary>
/// <remarks>
/// <para>
/// Each test builds the <see cref="WindowTree"/> scene: a window of 300 x 200 at (100, 100) in a root that fills the
/// 800 x 600 viewport. The hover points sit in the middle of each grip rect of the grip table, so each point hits
/// the grip alone: the edges at (250, 100), (250, 300), (100, 200), and (400, 200), and the corners at (104, 104),
/// (392, 104), (104, 292), and (392, 292).
/// </para>
/// <para>
/// The property is a live read (Decision 9). The tests that change the tree read it with no event and no
/// <see cref="UiContext.Update(float)"/> call between the change and the read. The hide case needs one
/// <see cref="UiContext.Update(float)"/> call, because <see cref="FocusWalk.IsShown"/> reads the style of the last
/// update.
/// </para>
/// </remarks>
public sealed class WindowCursorTests
{
    private static readonly float2 OverTop = new(250f, 100f);
    private static readonly float2 OverBottom = new(250f, 300f);
    private static readonly float2 OverLeft = new(100f, 200f);
    private static readonly float2 OverRight = new(400f, 200f);
    private static readonly float2 OverLeftTop = new(104f, 104f);
    private static readonly float2 OverRightTop = new(392f, 104f);
    private static readonly float2 OverLeftBottom = new(104f, 292f);
    private static readonly float2 OverRightBottom = new(392f, 292f);

    private static readonly float2 OverNothing = new(600f, 500f);
    private static readonly float2 LeavePosition = new(float.NaN, float.NaN);

    /// <summary>
    /// Each grip gives the shape of the grip table: the top and the bottom edge give <see cref="UiCursorShape.ResizeNs"/>,
    /// the left and the right edge give <see cref="UiCursorShape.ResizeEw"/>, and each corner gives its diagonal shape.
    /// </summary>
    /// <param name="edges">The edges of the expected grip, as a number, because the type is internal.</param>
    /// <param name="shape">The expected cursor shape.</param>
    /// <param name="x">The x of the hover point.</param>
    /// <param name="y">The y of the hover point.</param>
    [Theory]
    [InlineData((int)WindowEdges.Top, UiCursorShape.ResizeNs, 250f, 100f)]
    [InlineData((int)WindowEdges.Bottom, UiCursorShape.ResizeNs, 250f, 300f)]
    [InlineData((int)WindowEdges.Left, UiCursorShape.ResizeEw, 100f, 200f)]
    [InlineData((int)WindowEdges.Right, UiCursorShape.ResizeEw, 400f, 200f)]
    [InlineData((int)(WindowEdges.Left | WindowEdges.Top), UiCursorShape.ResizeNwse, 104f, 104f)]
    [InlineData((int)(WindowEdges.Right | WindowEdges.Top), UiCursorShape.ResizeNesw, 392f, 104f)]
    [InlineData((int)(WindowEdges.Left | WindowEdges.Bottom), UiCursorShape.ResizeNesw, 104f, 292f)]
    [InlineData((int)(WindowEdges.Right | WindowEdges.Bottom), UiCursorShape.ResizeNwse, 392f, 292f)]
    public void EachGripGivesItsShape(int edges, UiCursorShape shape, float x, float y)
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Move(new float2(x, y)));
        tree.Context.Update(0f);

        Assert.Same(WindowGripTests.GripOf(tree.Window, (WindowEdges)edges), tree.Context.PointerHit);
        Assert.Equal(shape, WindowGripTests.GripOf(tree.Window, (WindowEdges)edges).CursorShape);
        Assert.Equal(shape, tree.Context.CursorShape);
    }

    /// <summary>
    /// The pointer is on a grip and no button is down: the shape of the grip (row 1).
    /// </summary>
    [Fact]
    public void TheHoverOnAGripGivesItsShape()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Move(OverRightBottom));
        tree.Context.Update(0f);

        Assert.Equal(UiCursorShape.ResizeNwse, tree.Context.CursorShape);
    }

    /// <summary>
    /// A resize runs and the pointer is somewhere else: the shape of the dragged grip (row 2).
    /// </summary>
    [Fact]
    public void TheRunningDragKeepsItsShape()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(OverRightBottom, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(OverNothing));
        tree.Context.Update(0f);

        Assert.Equal(UiCursorShape.ResizeNwse, tree.Context.CursorShape);
    }

    /// <summary>
    /// A slider in the content holds the press and the pointer passes over a grip: <see cref="UiCursorShape.Default"/>
    /// (row 3).
    /// </summary>
    [Fact]
    public void ThePressOfASliderOverAGripGivesDefault()
    {
        WindowTree tree = new();
        Slider slider = new(new Slider.CreateInfo { Minimum = 0f, Maximum = 100f, Value = 0f }) { Name = "slider" };
        slider.Inline.Width = 300f;
        slider.Inline.Height = 100f;
        tree.Window.Content = slider;
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(new float2(250f, 174f), PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(OverRightBottom));
        tree.Context.Update(0f);

        Assert.Same(slider, tree.Context.ActiveElement);
        Assert.Same(WindowGripTests.GripOf(tree.Window, WindowEdges.Right | WindowEdges.Bottom), tree.Context.PointerHit);
        Assert.Equal(UiCursorShape.Default, tree.Context.CursorShape);
    }

    /// <summary>
    /// The title bar holds the press and the pointer passes over a grip: <see cref="UiCursorShape.Default"/> (row 3).
    /// </summary>
    [Fact]
    public void ThePressOfTheBarOverAGripGivesDefault()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(OverRightBottom));
        tree.Context.Update(0f);

        Assert.Same(tree.Window.TitleBar, tree.Context.ActiveElement);
        Assert.Equal(UiCursorShape.Default, tree.Context.CursorShape);
    }

    /// <summary>
    /// A press on no element holds a button and the pointer passes over a grip: <see cref="UiCursorShape.Default"/>
    /// (row 4).
    /// </summary>
    [Fact]
    public void ThePressOnNothingOverAGripGivesDefault()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(OverNothing, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(OverRightBottom));
        tree.Context.Update(0f);

        Assert.Null(tree.Context.ActiveElement);
        Assert.Equal(UiCursorShape.Default, tree.Context.CursorShape);
    }

    /// <summary>
    /// A right press on a grip gives <see cref="UiCursorShape.Default"/>: only a left press with no chord keeps a
    /// shape (row 5).
    /// </summary>
    [Fact]
    public void TheRightPressOnAGripGivesDefault()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(OverRightBottom, PointerButton.Right));
        tree.Context.Update(0f);

        Assert.Equal(UiCursorShape.Default, tree.Context.CursorShape);
    }

    /// <summary>
    /// A chord on a grip gives <see cref="UiCursorShape.Default"/> (row 5).
    /// </summary>
    [Fact]
    public void TheChordOnAGripGivesDefault()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(OverRightBottom, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Down(OverRightBottom, PointerButton.Right));
        tree.Context.Update(0f);

        Assert.Equal(UiCursorShape.Default, tree.Context.CursorShape);
    }

    /// <summary>
    /// The pointer leaves the grip: <see cref="UiCursorShape.Default"/> (row 6).
    /// </summary>
    [Fact]
    public void LeavingTheGripGivesDefault()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Move(OverRightBottom));
        tree.Context.Update(0f);
        Assert.Equal(UiCursorShape.ResizeNwse, tree.Context.CursorShape);

        tree.Context.PushEvent(PointerTree.Move(OverNothing));
        tree.Context.Update(0f);
        Assert.Equal(UiCursorShape.Default, tree.Context.CursorShape);
    }

    /// <summary>
    /// The pointer leaves the OS window: a move at (NaN, NaN) gives <see cref="UiCursorShape.Default"/> (row 6).
    /// </summary>
    [Fact]
    public void TheNanMoveGivesDefault()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Move(OverRightBottom));
        tree.Context.Update(0f);
        Assert.Equal(UiCursorShape.ResizeNwse, tree.Context.CursorShape);

        tree.Context.PushEvent(PointerTree.Move(LeavePosition));
        tree.Context.Update(0f);
        Assert.Equal(UiCursorShape.Default, tree.Context.CursorShape);
    }

    /// <summary>
    /// The drag ends off the edge: the release over nothing gives <see cref="UiCursorShape.Default"/> (row 6).
    /// </summary>
    [Fact]
    public void TheReleaseOffTheEdgeGivesDefault()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(OverRightBottom, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(OverLeftTop));
        tree.Context.PushEvent(PointerTree.Up(OverNothing, PointerButton.Left));
        tree.Context.Update(0f);

        Assert.Equal(UiCursorShape.Default, tree.Context.CursorShape);
    }

    /// <summary>
    /// The window leaves the tree: <see cref="UiCursorShape.Default"/> at once, with no pointer event (row 7).
    /// </summary>
    [Fact]
    public void RemovingTheWindowGivesDefaultAtOnce()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Move(OverRightBottom));
        tree.Context.Update(0f);
        Assert.Equal(UiCursorShape.ResizeNwse, tree.Context.CursorShape);

        tree.Root!.Children.Remove(tree.Window);

        Assert.Equal(UiCursorShape.Default, tree.Context.CursorShape);
    }

    /// <summary>
    /// The window turns disabled: <see cref="UiCursorShape.Default"/> at once, with no pointer event (row 7).
    /// </summary>
    [Fact]
    public void DisablingTheWindowGivesDefaultAtOnce()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Move(OverRightBottom));
        tree.Context.Update(0f);
        Assert.Equal(UiCursorShape.ResizeNwse, tree.Context.CursorShape);

        tree.Window.States |= PseudoStates.Disabled;

        Assert.Equal(UiCursorShape.Default, tree.Context.CursorShape);
    }

    /// <summary>
    /// The window turns not resizable: <see cref="UiCursorShape.Default"/> at once, with no pointer event (row 7).
    /// </summary>
    [Fact]
    public void TurningOffResizableGivesDefaultAtOnce()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Move(OverRightBottom));
        tree.Context.Update(0f);
        Assert.Equal(UiCursorShape.ResizeNwse, tree.Context.CursorShape);

        tree.Window.Resizable = false;

        Assert.Equal(UiCursorShape.Default, tree.Context.CursorShape);
    }

    /// <summary>
    /// The window hides: <see cref="UiCursorShape.Default"/> after the next <see cref="UiContext.Update(float)"/>
    /// (row 8).
    /// </summary>
    [Fact]
    public void HidingTheWindowGivesDefaultAfterUpdate()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Move(OverRightBottom));
        tree.Context.Update(0f);
        Assert.Equal(UiCursorShape.ResizeNwse, tree.Context.CursorShape);

        tree.Window.Inline.Display = Display.None;
        tree.Context.Update(0f);

        Assert.Equal(UiCursorShape.Default, tree.Context.CursorShape);
    }
}
