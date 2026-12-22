using System;
using Brutal.Numerics;
using Xunit;

namespace BrutalUi.Core.Tests;

/// <summary>
/// Tests of the clamp of <see cref="WindowChrome"/>: the full height of the title bar and 48 pixels of its drag area
/// stay in the containing block, on a drag, on a set from code, and on a viewport change.
/// </summary>
/// <remarks>
/// The scene is <see cref="WindowTree"/>: a viewport of 800 x 600, a window of 300 x 200, a bar of 300 x 24, and a close
/// button of 24 x 24 at x 276 of the bar. The range is x -228 to 752 and y 0 to 576. <see cref="Create"/> gives the root
/// an auto size, so the root follows the viewport. The far positions name a place past two ends of the range at once.
/// </remarks>
public sealed class WindowClampTests
{
    private static readonly float2 FarTopLeft = new(-5000f, -5000f);
    private static readonly float2 FarBottomRight = new(5000f, 5000f);
    private static readonly Rgba8 WindowFill = new(12, 34, 56, 255);

    /// <summary>
    /// The shown place stops at each end of the range, and a place on an end or inside does not change.
    /// <see cref="WindowChrome.Position"/> keeps the set value.
    /// </summary>
    /// <param name="x">The set x.</param>
    /// <param name="y">The set y.</param>
    /// <param name="shownX">The expected x of the layout rect.</param>
    /// <param name="shownY">The expected y of the layout rect.</param>
    [Theory]
    [InlineData(-229f, 100f, -228f, 100f)]
    [InlineData(-228f, 100f, -228f, 100f)]
    [InlineData(-227f, 100f, -227f, 100f)]
    [InlineData(753f, 100f, 752f, 100f)]
    [InlineData(752f, 100f, 752f, 100f)]
    [InlineData(751f, 100f, 751f, 100f)]
    [InlineData(100f, -1f, 100f, 0f)]
    [InlineData(100f, 0f, 100f, 0f)]
    [InlineData(100f, 1f, 100f, 1f)]
    [InlineData(100f, 577f, 100f, 576f)]
    [InlineData(100f, 576f, 100f, 576f)]
    [InlineData(100f, 575f, 100f, 575f)]
    public void TheShownPlaceStopsAtEachEndOfTheRange(float x, float y, float shownX, float shownY)
    {
        foreach (bool windowIsRoot in new[] { false, true })
        {
            WindowTree tree = Create(new float2(x, y), windowIsRoot);
            tree.Settle();

            Assert.Equal(new float4(shownX, shownY, 300f, 200f), tree.Window.Layout.Rect);
            Assert.Equal(new float2(shownX, shownY), tree.Window.AppliedPosition());
            Assert.Equal(new float2(x, y), tree.Window.Position);
        }
    }

    /// <summary>A drag past each end of the range stores the end in <see cref="WindowChrome.Position"/>.</summary>
    /// <param name="x">The x of the pointer at the end of the drag.</param>
    /// <param name="y">The y of the pointer at the end of the drag.</param>
    /// <param name="endX">The expected x of the position.</param>
    /// <param name="endY">The expected y of the position.</param>
    [Theory]
    [InlineData(-5000f, 110f, -228f, 100f)]
    [InlineData(5000f, 110f, 752f, 100f)]
    [InlineData(150f, -5000f, 100f, 0f)]
    [InlineData(150f, 5000f, 100f, 576f)]
    public void ADragStopsAtEachEndOfTheRange(float x, float y, float endX, float endY)
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(x, y)));
        tree.Context.Update(0f);

        Assert.Equal(new float2(endX, endY), tree.Window.Position);
        Assert.Equal(new float4(endX, endY, 300f, 200f), tree.Window.Layout.Rect);
    }

    /// <summary>
    /// A bar of 64 has a drag area of 40, so the full drag area stays inside: the range is x 0 to 760.
    /// </summary>
    [Fact]
    public void ANarrowDragAreaStaysInsideInFull()
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Window.TitleBar.Inline.Width = 64;
        tree.Settle();
        Assert.Equal(new float4(40f, 0f, 24f, 24f), tree.Window.CloseButton.Layout.Rect);

        AssertRange(tree, new float2(0f, 0f), new float2(760f, 576f));
    }

    /// <summary>
    /// A close button that fills the bar leaves no drag area, so the rule uses the full bar: the range is x -252 to 752.
    /// </summary>
    [Fact]
    public void ACloseButtonThatFillsTheBarUsesTheFullBar()
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Window.CloseButton.Inline.Width = 300;
        tree.Settle();
        Assert.Equal(new float4(0f, 0f, 300f, 24f), tree.Window.CloseButton.Layout.Rect);

        AssertRange(tree, new float2(-252f, 0f), new float2(752f, 576f));
    }

    /// <summary>A hidden close button makes the full bar the drag area: the range is x -252 to 752.</summary>
    [Fact]
    public void AHiddenCloseButtonMakesTheFullBarTheDragArea()
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Settle();
        tree.Window.CloseButton.Inline.Display = Display.None;
        tree.Settle();

        AssertRange(tree, new float2(-252f, 0f), new float2(752f, 576f));
    }

    /// <summary>
    /// A close button at the start of the bar puts the drag area after the button: the range is x -252 to 728.
    /// </summary>
    [Fact]
    public void ACloseButtonAtTheStartPutsTheDragAreaAfterIt()
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Window.TitleBar.Inline.FlexDirection = FlexDirection.RowReverse;
        tree.Settle();
        Assert.Equal(new float4(0f, 0f, 24f, 24f), tree.Window.CloseButton.Layout.Rect);

        AssertRange(tree, new float2(-252f, 0f), new float2(728f, 576f));
    }

    /// <summary>A viewport of 30 keeps 30 pixels of the drag area, so the area covers it: the range is x -246 to 0.</summary>
    [Fact]
    public void ANarrowViewportIsCoveredByTheDragArea()
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Context.ViewportSize = new float2(30f, 600f);

        AssertRange(tree, new float2(-246f, 0f), new float2(0f, 576f));
    }

    /// <summary>A viewport that is lower than the bar shows the top of the bar: y is 0 for each position.</summary>
    [Fact]
    public void ALowViewportShowsTheTopOfTheBar()
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Context.ViewportSize = new float2(800f, 10f);

        AssertRange(tree, new float2(-228f, 0f), new float2(752f, 0f));
    }

    /// <summary>A viewport of (0, 0) gives finite places and no exception.</summary>
    [Fact]
    public void AnEmptyViewportGivesAFinitePlace()
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Context.ViewportSize = default;

        AssertRange(tree, new float2(-276f, 0f), new float2(0f, 0f));
    }

    /// <summary>
    /// A hidden title bar has a rect of 0, so the top-left corner of the window stays in the containing block.
    /// </summary>
    [Fact]
    public void AHiddenTitleBarKeepsTheTopLeftCornerInside()
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Settle();
        tree.Window.TitleBar.Inline.Display = Display.None;

        AssertRange(tree, new float2(0f, 0f), new float2(800f, 600f));
    }

    /// <summary>A <c>NaN</c> bound turns the clamp of its axis off, and the other axis keeps its clamp.</summary>
    [Fact]
    public void ANaNBoundTurnsTheClampOfItsAxisOff()
    {
        WindowTree tree = Create(FarTopLeft, windowIsRoot: true);
        tree.Context.ViewportSize = new float2(float.NaN, 600f);
        AssertRange(tree, new float2(-5000f, 0f), new float2(5000f, 576f));

        tree.Context.ViewportSize = new float2(800f, float.NaN);
        AssertRange(tree, new float2(-228f, -5000f), new float2(752f, 5000f));

        tree.Context.ViewportSize = new float2(float.NaN, float.NaN);
        AssertRange(tree, FarTopLeft, FarBottomRight);
    }

    /// <summary>Before the first layout, the range is infinite, so the applied position is the set position.</summary>
    [Fact]
    public void BeforeTheFirstLayoutThereIsNoClamp()
    {
        WindowTree tree = Create(FarTopLeft);
        Assert.Equal(FarTopLeft, tree.Window.AppliedPosition());

        tree.Window.Position = FarBottomRight;
        Assert.Equal(FarBottomRight, tree.Window.AppliedPosition());

        tree.Window.DragTo(FarTopLeft);
        Assert.Equal(FarTopLeft, tree.Window.Position);
    }

    /// <summary>
    /// The borders of the parent (10, 20, 30, 40) give a containing block of 760 x 540 that starts at (10, 20). The
    /// applied range is x -228 to 712 and y 0 to 516, and the rect adds the leading borders.
    /// </summary>
    [Fact]
    public void AParentBorderMovesAndShrinksTheRange()
    {
        WindowTree tree = Create(FarTopLeft);
        tree.Root!.Inline.BorderWidth = new LengthEdges(10, 20, 30, 40);
        tree.Settle();
        Assert.Equal(new float2(-228f, 0f), tree.Window.AppliedPosition());
        Assert.Equal(new float4(-218f, 20f, 300f, 200f), tree.Window.Layout.Rect);

        tree.Window.Position = FarBottomRight;
        tree.Settle();
        Assert.Equal(new float2(712f, 516f), tree.Window.AppliedPosition());
        Assert.Equal(new float4(722f, 536f, 300f, 200f), tree.Window.Layout.Rect);
    }

    /// <summary>
    /// A margin moves the applied range and not the shown range: the shown place stops at the same ends with a pixel
    /// margin and with a percent margin. Both percents resolve against the width of 800.
    /// </summary>
    /// <param name="windowIsRoot"><see langword="true"/> for a window that is a root.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AWindowMarginKeepsTheShownRange(bool windowIsRoot)
    {
        WindowTree tree = Create(WindowTree.StartPosition, windowIsRoot);
        tree.Window.Inline.Margin = new LengthEdges(5, 7, 0, 0);
        tree.Settle();
        Assert.Equal(new float4(105f, 107f, 300f, 200f), tree.Window.Layout.Rect);
        AssertRange(tree, new float2(-228f, 0f), new float2(752f, 576f));
        Assert.Equal(new float2(747f, 569f), tree.Window.AppliedPosition());

        tree.Window.Inline.Margin = new LengthEdges(Length.Percent(10f), Length.Percent(10f), 0, 0);
        AssertRange(tree, new float2(-228f, 0f), new float2(752f, 576f));
        Assert.Equal(new float2(672f, 496f), tree.Window.AppliedPosition());
    }

    /// <summary>A parent with a reverse direction gives the same shown place and the same range.</summary>
    /// <param name="direction">The direction of the parent.</param>
    [Theory]
    [InlineData(FlexDirection.Row)]
    [InlineData(FlexDirection.RowReverse)]
    [InlineData(FlexDirection.Column)]
    [InlineData(FlexDirection.ColumnReverse)]
    public void AParentDirectionDoesNotChangeTheRange(FlexDirection direction)
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Root!.Inline.FlexDirection = direction;
        tree.Settle();
        Assert.Equal(new float4(100f, 100f, 300f, 200f), tree.Window.Layout.Rect);

        AssertRange(tree, new float2(-228f, 0f), new float2(752f, 576f));
    }

    /// <summary>
    /// The pointer grabs the bar at (50, 10). A drag past the left edge stops the window. The way back moves the window
    /// only when the pointer is on its point again, with one update for each move and also in one drain.
    /// </summary>
    /// <param name="updateEachMove"><see langword="true"/> to run an update after each event.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ThePointerKeepsItsPointAfterADragPastAnEdge(bool updateEachMove)
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Settle();

        Push(tree, PointerTree.Down(WindowTree.OverBar, PointerButton.Left), updateEachMove);
        Push(tree, PointerTree.Move(new float2(-2000f, -2000f)), updateEachMove);
        Assert.Equal(new float2(-228f, 0f), DrainedPosition(tree));

        // The pointer is still left of its point and above it, so the window stays.
        Push(tree, PointerTree.Move(new float2(-179f, 9f)), updateEachMove);
        Assert.Equal(new float2(-228f, 0f), DrainedPosition(tree));

        Push(tree, PointerTree.Move(new float2(-150f, 40f)), updateEachMove);
        Assert.Equal(new float2(-200f, 30f), DrainedPosition(tree));

        Push(tree, PointerTree.Move(WindowTree.OverBar), updateEachMove);
        tree.Context.Update(0f);
        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);
        Assert.Equal(new float4(100f, 100f, 300f, 200f), tree.Window.Layout.Rect);
    }

    /// <summary>
    /// A shrink from 800 x 600 to 400 x 300 moves the shown window from (700, 500) to (352, 276) and keeps
    /// <see cref="WindowChrome.Position"/>. An update with no change keeps the place. A growth brings the window back.
    /// </summary>
    /// <param name="windowIsRoot"><see langword="true"/> for a window that is a root.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AShrinkMovesTheShownWindowAndAGrowthBringsItBack(bool windowIsRoot)
    {
        float2 position = new(700f, 500f);
        WindowTree tree = Create(position, windowIsRoot);
        tree.Settle();
        Assert.Equal(new float4(700f, 500f, 300f, 200f), tree.Window.Layout.Rect);

        tree.Context.ViewportSize = new float2(400f, 300f);
        tree.Settle();
        Assert.Equal(new float4(352f, 276f, 300f, 200f), tree.Window.Layout.Rect);
        Assert.Equal(position, tree.Window.Position);

        tree.Settle();
        Assert.Equal(new float4(352f, 276f, 300f, 200f), tree.Window.Layout.Rect);

        tree.Context.ViewportSize = new float2(800f, 600f);
        tree.Settle();
        Assert.Equal(new float4(700f, 500f, 300f, 200f), tree.Window.Layout.Rect);
        Assert.Equal(position, tree.Window.Position);
    }

    /// <summary>
    /// After a shrink, a press on the shown bar moves nothing, and a move of (-10, -10) starts from the shown place
    /// (352, 276). The drag stores its result, so a growth does not bring the old position back.
    /// </summary>
    /// <param name="windowIsRoot"><see langword="true"/> for a window that is a root.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ADragAfterAShrinkStartsFromTheShownPlace(bool windowIsRoot)
    {
        WindowTree tree = Create(new float2(700f, 500f), windowIsRoot);
        tree.Settle();
        tree.Context.ViewportSize = new float2(400f, 300f);
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(new float2(372f, 286f), PointerButton.Left));
        tree.Context.Update(0f);
        Assert.Equal(new float2(700f, 500f), tree.Window.Position);

        tree.Context.PushEvent(PointerTree.Move(new float2(362f, 276f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(342f, 266f), tree.Window.Position);
        Assert.Equal(new float4(342f, 266f, 300f, 200f), tree.Window.Layout.Rect);

        tree.Context.ViewportSize = new float2(800f, 600f);
        tree.Settle();
        Assert.Equal(new float4(342f, 266f, 300f, 200f), tree.Window.Layout.Rect);
    }

    /// <summary>
    /// A shrink and a drag in one update: the drag runs before the layout, so it stores a place of the old range. The
    /// layout then shows the window in the new range, and the next move keeps the point of the pointer.
    /// </summary>
    [Fact]
    public void AShrinkInTheUpdateOfADragStillClampsTheShownPlace()
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(750f, 510f)));
        tree.Context.ViewportSize = new float2(400f, 300f);
        tree.Context.Update(0f);
        Assert.Equal(new float2(700f, 500f), tree.Window.Position);
        Assert.Equal(new float4(352f, 276f, 300f, 200f), tree.Window.Layout.Rect);

        tree.Context.PushEvent(PointerTree.Move(new float2(250f, 210f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(200f, 200f), tree.Window.Position);
    }

    /// <summary>
    /// After a shrink, the hit test finds the bar at the shown place and nothing at the set place. The draw gives the
    /// fill of the window at the shown place.
    /// </summary>
    /// <param name="windowIsRoot"><see langword="true"/> for a window that is a root.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheHitTestAndTheDrawUseTheShownPlace(bool windowIsRoot)
    {
        WindowTree tree = Create(new float2(700f, 500f), windowIsRoot);
        tree.Window.Inline.BackgroundColor = WindowFill;
        tree.Settle();
        Assert.Same(tree.Window.TitleBar, tree.Context.HitTest(new float2(720f, 510f)));

        tree.Context.ViewportSize = new float2(400f, 300f);
        tree.Settle();

        Assert.Same(tree.Window.TitleBar, tree.Context.HitTest(new float2(372f, 286f)));
        Assert.Null(tree.Context.HitTest(new float2(720f, 510f)));

        RecordingRenderer renderer = new();
        tree.Context.Draw(renderer);
        int fills = 0;
        foreach (DrawCall call in renderer.Calls)
        {
            if (call.Kind == DrawCallKind.Rect && call.Color.Equals(WindowFill))
            {
                fills++;
                Assert.Equal(new float4(352f, 276f, 300f, 200f), call.Rect);
            }
        }

        Assert.Equal(1, fills);
    }

    /// <summary>
    /// A new height of the bar changes the range: the shown window moves from y 576 to y 552, and a second change
    /// brings it back.
    /// </summary>
    [Fact]
    public void ANewSizeOfAPartRunsTheClampAgain()
    {
        WindowTree tree = Create(new float2(100f, 576f));
        tree.Settle();
        Assert.Equal(576f, tree.Window.Layout.Rect.Y);

        tree.Window.TitleBar.Inline.Height = 48;
        tree.Settle();
        Assert.Equal(552f, tree.Window.Layout.Rect.Y);

        tree.Window.TitleBar.Inline.Height = 24;
        tree.Settle();
        Assert.Equal(576f, tree.Window.Layout.Rect.Y);
    }

    /// <summary>The hook clamps a window only: an absolute sibling keeps its place outside the viewport.</summary>
    [Fact]
    public void AnotherAbsoluteElementGetsNoClamp()
    {
        WindowTree tree = Create(FarTopLeft);
        Element sibling = new();
        sibling.Inline.Position = PositionType.Absolute;
        sibling.Inline.Left = -5000;
        sibling.Inline.Top = -5000;
        sibling.Inline.Width = 10;
        sibling.Inline.Height = 10;
        tree.Root!.Children.Add(sibling);
        tree.Settle();

        Assert.Equal(new float4(-5000f, -5000f, 10f, 10f), sibling.Layout.Rect);
        Assert.Equal(new float4(-228f, 0f, 300f, 200f), tree.Window.Layout.Rect);
    }

    /// <summary>Creates the scene. The root has an auto size, so it takes the viewport size in each layout.</summary>
    /// <param name="position">The set position of the window.</param>
    /// <param name="windowIsRoot"><see langword="true"/> for a window that is a root.</param>
    /// <returns>The scene, before its first update.</returns>
    private static WindowTree Create(float2 position, bool windowIsRoot = false)
    {
        WindowTree tree = new(new WindowChrome.CreateInfo { Position = position }, windowIsRoot);
        if (tree.Root is not null)
        {
            tree.Root.Inline.Width = Length.Auto;
            tree.Root.Inline.Height = Length.Auto;
        }

        return tree;
    }

    /// <summary>Checks the shown place for a position far past the two minimum ends and the two maximum ends.</summary>
    /// <param name="tree">The scene.</param>
    /// <param name="minimum">The expected shown place at the minimum ends.</param>
    /// <param name="maximum">The expected shown place at the maximum ends.</param>
    private static void AssertRange(WindowTree tree, float2 minimum, float2 maximum)
    {
        tree.Window.Position = FarTopLeft;
        tree.Settle();
        Assert.Equal(minimum, Shown(tree));

        tree.Window.Position = FarBottomRight;
        tree.Settle();
        Assert.Equal(maximum, Shown(tree));
        Assert.Equal(FarBottomRight, tree.Window.Position);
    }

    /// <summary>Gives the shown place: X and Y of the layout rect.</summary>
    private static float2 Shown(WindowTree tree)
    {
        float4 rect = tree.Window.Layout.Rect;
        return new float2(rect.X, rect.Y);
    }

    /// <summary>Pushes an event, and runs an update after it when the flag is set.</summary>
    private static void Push(WindowTree tree, PointerEvent e, bool update)
    {
        tree.Context.PushEvent(e);
        if (update)
        {
            tree.Context.Update(0f);
        }
    }

    /// <summary>Drains the queue with no layout, and gives the position.</summary>
    private static float2 DrainedPosition(WindowTree tree)
    {
        tree.Context.DrainEvents();
        return tree.Window.Position;
    }
}
