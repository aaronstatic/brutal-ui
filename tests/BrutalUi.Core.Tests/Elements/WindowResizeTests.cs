using System;
using Brutal.Numerics;
using Xunit;

namespace BrutalUi.Core.Tests;

/// <summary>
/// Tests of the resize of <see cref="WindowChrome"/>: a left press on a grip and a move resize the window with the
/// pointer. The opposite edge stands still, and the minimum, the maximum, and the reach of the title bar stop the edge.
/// </summary>
/// <remarks>
/// <para>
/// The scene is <see cref="WindowTree"/>: the window is 300 x 200 at (100, 100), and the shown rect is the border
/// box. The corner grip rect is (388, 288, 16, 16) in viewport pixels. A press at its center, (398, 298), starts a
/// drag. A move to (448, 338) is the delta (50, 40), so the size becomes 350 x 240. The tests intern no class.
/// </para>
/// <para>
/// With no limit in the style, the smallest size of a drag is the floor of 96 x 48: the bar of 24 plus 24. The tests
/// that need another limit write it into <see cref="Element.Inline"/> or into a sheet. <see cref="Drag"/> presses the
/// middle of an edge or the point of a corner, checks that the hit is the grip, and moves by a distance.
/// </para>
/// </remarks>
public sealed class WindowResizeTests
{
    /// <summary>The center of the corner grip at the start position: (398, 298).</summary>
    private static readonly float2 OverCorner = new(398f, 298f);

    /// <summary>
    /// A left press at <see cref="OverCorner"/> resizes nothing. A move to (448, 338) gives the size (350, 240):
    /// the start size plus the pointer distance. The layout then shows the window there, and the position stands.
    /// </summary>
    [Fact]
    public void ACornerDragResizesTheWindowWithThePointer()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(OverCorner, PointerButton.Left));
        tree.Context.Update(0f);
        Assert.Equal(new float4(100f, 100f, 300f, 200f), PointerTree.ViewportRect(tree.Window));

        tree.Context.PushEvent(PointerTree.Move(new float2(448f, 338f)));
        tree.Context.Update(0f);

        Assert.Equal(new float4(100f, 100f, 350f, 240f), PointerTree.ViewportRect(tree.Window));
        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);
    }

    /// <summary>A press at <see cref="OverCorner"/> and a move by (-20, -20) shrink the window to 280 x 180.</summary>
    [Fact]
    public void ACornerDragShrinksTheWindow()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(OverCorner, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(378f, 278f)));
        tree.Context.Update(0f);

        Assert.Equal(new float4(100f, 100f, 280f, 180f), PointerTree.ViewportRect(tree.Window));
        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);
    }

    /// <summary>
    /// A press at <see cref="OverCorner"/> and a move to (500, 420) resize the window by (102, 122). The capture
    /// keeps the drag on the grip, and the hit of the move is nothing.
    /// </summary>
    [Fact]
    public void ADragPastTheCornerKeepsResizing()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(OverCorner, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(500f, 420f)));
        tree.Context.Update(0f);

        Assert.Equal(new float4(100f, 100f, 402f, 322f), PointerTree.ViewportRect(tree.Window));
    }

    /// <summary>
    /// A press at <see cref="OverCorner"/> and a move to (418, 318) give the size 320 x 220. After the release, a
    /// move to (438, 338) changes nothing, because the capture has ended.
    /// </summary>
    [Fact]
    public void AMoveAfterTheReleaseResizesNothing()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(OverCorner, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(418f, 318f)));
        tree.Context.Update(0f);
        Assert.Equal(new float4(100f, 100f, 320f, 220f), PointerTree.ViewportRect(tree.Window));

        tree.Context.PushEvent(PointerTree.Up(new float2(418f, 318f), PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(438f, 338f)));
        tree.Context.Update(0f);

        Assert.Equal(new float4(100f, 100f, 320f, 220f), PointerTree.ViewportRect(tree.Window));
    }

    /// <summary>
    /// A right press at <see cref="OverCorner"/> and a move give no drag. A left press that follows a right press on
    /// the grip is a chord with no press target, so it and a move give no drag either.
    /// </summary>
    [Fact]
    public void ARightPressAndAChordResizeNothing()
    {
        WindowTree right = new();
        right.Settle();

        right.Context.PushEvent(PointerTree.Down(OverCorner, PointerButton.Right));
        right.Context.PushEvent(PointerTree.Move(new float2(448f, 338f)));
        right.Context.Update(0f);

        Assert.Equal(new float4(100f, 100f, 300f, 200f), PointerTree.ViewportRect(right.Window));

        // The chord: the left press follows a right press on the grip, so it has no press target.
        WindowTree chord = new();
        chord.Settle();

        chord.Context.PushEvent(PointerTree.Down(OverCorner, PointerButton.Right));
        chord.Context.PushEvent(PointerTree.Down(OverCorner, PointerButton.Left));
        chord.Context.PushEvent(PointerTree.Move(new float2(448f, 338f)));
        chord.Context.Update(0f);

        Assert.Equal(new float4(100f, 100f, 300f, 200f), PointerTree.ViewportRect(chord.Window));
    }

    /// <summary>
    /// Two moves in one drain equal two updates. Each move reads the start rect and the total delta, so the second
    /// move does not read the result of the first one while the layout rect is stale.
    /// </summary>
    [Fact]
    public void TwoMovesInOneDrainEqualTwoUpdates()
    {
        WindowTree drain = new();
        drain.Settle();

        drain.Context.PushEvent(PointerTree.Down(OverCorner, PointerButton.Left));
        drain.Context.PushEvent(PointerTree.Move(new float2(418f, 318f)));
        drain.Context.PushEvent(PointerTree.Move(new float2(438f, 338f)));
        drain.Context.Update(0f);

        WindowTree updates = new();
        updates.Settle();

        updates.Context.PushEvent(PointerTree.Down(OverCorner, PointerButton.Left));
        updates.Context.PushEvent(PointerTree.Move(new float2(418f, 318f)));
        updates.Context.Update(0f);
        updates.Context.PushEvent(PointerTree.Move(new float2(438f, 338f)));
        updates.Context.Update(0f);

        Assert.Equal(new float4(100f, 100f, 340f, 240f), PointerTree.ViewportRect(drain.Window));
        Assert.Equal(
            PointerTree.ViewportRect(updates.Window),
            PointerTree.ViewportRect(drain.Window));
    }

    /// <summary>
    /// A move at (NaN, NaN) changes nothing, because a delta component that is not finite returns at once. The next
    /// finite move continues from the same anchor.
    /// </summary>
    [Fact]
    public void ANaNMoveChangesNothingAndTheNextMoveContinues()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(OverCorner, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(float.NaN, float.NaN)));
        tree.Context.Update(0f);

        Assert.Equal(new float4(100f, 100f, 300f, 200f), PointerTree.ViewportRect(tree.Window));

        tree.Context.PushEvent(PointerTree.Move(new float2(428f, 328f)));
        tree.Context.Update(0f);

        Assert.Equal(new float4(100f, 100f, 330f, 230f), PointerTree.ViewportRect(tree.Window));
    }

    /// <summary>
    /// The window of a context that has it as a root resizes: the root pass runs <c>Place</c> in each update, so the
    /// grip rect is valid. A press at <see cref="OverCorner"/> and a move to (448, 338) give 350 x 240, as in
    /// <see cref="ACornerDragResizesTheWindowWithThePointer"/>.
    /// </summary>
    [Fact]
    public void AResizeWorksForAWindowThatIsARoot()
    {
        WindowTree tree = new(windowIsRoot: true);
        tree.Settle();
        Assert.Null(tree.Root);
        Assert.Equal(new float4(100f, 100f, 300f, 200f), PointerTree.ViewportRect(tree.Window));

        tree.Context.PushEvent(PointerTree.Down(OverCorner, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(448f, 338f)));
        tree.Context.Update(0f);

        Assert.Equal(new float2(100f, 100f), tree.Window.Position);
        Assert.Equal(new float4(100f, 100f, 350f, 240f), PointerTree.ViewportRect(tree.Window));
    }

    /// <summary>
    /// Each grip resizes its own edges only. The delta has a part on both axes, so an edge ignores the other axis. The
    /// opposite edge stands still.
    /// </summary>
    /// <param name="edges">The edges of the grip, as a number, because the type is internal.</param>
    /// <param name="dx">The distance on X.</param>
    /// <param name="dy">The distance on Y.</param>
    /// <param name="x">The expected x of the position.</param>
    /// <param name="y">The expected y of the position.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    [Theory]
    [InlineData((int)WindowEdges.Top, 30f, 20f, 100f, 120f, 300f, 180f)]
    [InlineData((int)WindowEdges.Top, -30f, -20f, 100f, 80f, 300f, 220f)]
    [InlineData((int)WindowEdges.Bottom, 30f, 20f, 100f, 100f, 300f, 220f)]
    [InlineData((int)WindowEdges.Bottom, -30f, -20f, 100f, 100f, 300f, 180f)]
    [InlineData((int)WindowEdges.Left, 30f, 20f, 130f, 100f, 270f, 200f)]
    [InlineData((int)WindowEdges.Left, -30f, -20f, 70f, 100f, 330f, 200f)]
    [InlineData((int)WindowEdges.Right, 30f, 20f, 100f, 100f, 330f, 200f)]
    [InlineData((int)WindowEdges.Right, -30f, -20f, 100f, 100f, 270f, 200f)]
    [InlineData((int)(WindowEdges.Left | WindowEdges.Top), 30f, 20f, 130f, 120f, 270f, 180f)]
    [InlineData((int)(WindowEdges.Left | WindowEdges.Top), -30f, -20f, 70f, 80f, 330f, 220f)]
    [InlineData((int)(WindowEdges.Right | WindowEdges.Top), 30f, 20f, 100f, 120f, 330f, 180f)]
    [InlineData((int)(WindowEdges.Right | WindowEdges.Top), -30f, -20f, 100f, 80f, 270f, 220f)]
    [InlineData((int)(WindowEdges.Left | WindowEdges.Bottom), 30f, 20f, 130f, 100f, 270f, 220f)]
    [InlineData((int)(WindowEdges.Left | WindowEdges.Bottom), -30f, -20f, 70f, 100f, 330f, 180f)]
    [InlineData((int)(WindowEdges.Right | WindowEdges.Bottom), 30f, 20f, 100f, 100f, 330f, 220f)]
    [InlineData((int)(WindowEdges.Right | WindowEdges.Bottom), -30f, -20f, 100f, 100f, 270f, 180f)]
    public void EachGripMovesItsOwnEdgesOnly(int edges, float dx, float dy, float x, float y, float width, float height)
    {
        WindowTree tree = Create(WindowTree.StartPosition);

        Drag(tree, (WindowEdges)edges, new float2(dx, dy));

        AssertShown(tree, new float4(x, y, width, height));
    }

    /// <summary>
    /// The worked example of the plan, with one update for each move and in one drain. The height stops when the top of
    /// the bar is at 0, and the edge moves again only when the pointer is back on its point.
    /// </summary>
    /// <param name="updateEachMove"><see langword="true"/> to run an update after each move.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheWorkedExampleGivesEachStep(bool updateEachMove)
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        int moved = 0;
        tree.Window.Moved = _ => moved++;
        tree.Context.PushEvent(PointerTree.Down(new float2(102f, 102f), PointerButton.Left));

        MoveTo(tree, new float2(52f, 42f), updateEachMove);
        AssertSet(tree, new float4(50f, 40f, 350f, 260f));
        Assert.Equal(1, moved);

        MoveTo(tree, new float2(52f, -58f), updateEachMove);
        AssertSet(tree, new float4(50f, 0f, 350f, 300f));
        Assert.Equal(2, moved);

        MoveTo(tree, new float2(52f, -8f), updateEachMove);
        AssertSet(tree, new float4(50f, 0f, 350f, 300f));
        Assert.Equal(2, moved);

        MoveTo(tree, new float2(52f, 22f), updateEachMove);
        AssertSet(tree, new float4(50f, 20f, 350f, 280f));
        Assert.Equal(3, moved);

        tree.Settle();
        AssertShown(tree, new float4(50f, 20f, 350f, 280f));
    }

    /// <summary>
    /// Each row of the value table of the plan, for a window in a layer and for a window that is a root: the floor on
    /// each edge, the reach on both sides, the bottom end, and the edges that have no stop.
    /// </summary>
    /// <param name="edges">The edge, as a number, because the type is internal.</param>
    /// <param name="distance">The distance on the axis of the edge.</param>
    /// <param name="startX">The x of the start position.</param>
    /// <param name="startY">The y of the start position.</param>
    /// <param name="x">The expected x of the position.</param>
    /// <param name="y">The expected y of the position.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    [Theory]
    [InlineData((int)WindowEdges.Right, -250f, 100f, 100f, 100f, 100f, 96f, 200f)]
    [InlineData((int)WindowEdges.Left, 250f, 100f, 100f, 304f, 100f, 96f, 200f)]
    [InlineData((int)WindowEdges.Bottom, -190f, 100f, 100f, 100f, 100f, 300f, 48f)]
    [InlineData((int)WindowEdges.Top, 190f, 100f, 100f, 100f, 252f, 300f, 48f)]
    [InlineData((int)WindowEdges.Right, -100f, -200f, 100f, -200f, 100f, 272f, 200f)]
    [InlineData((int)WindowEdges.Left, 100f, 700f, 100f, 752f, 100f, 248f, 200f)]
    [InlineData((int)WindowEdges.Left, -200f, 100f, 100f, -100f, 100f, 500f, 200f)]
    [InlineData((int)WindowEdges.Top, 150f, 100f, 500f, 100f, 576f, 300f, 124f)]
    [InlineData((int)WindowEdges.Right, 500f, 700f, 500f, 700f, 500f, 800f, 200f)]
    [InlineData((int)WindowEdges.Bottom, 500f, 700f, 500f, 700f, 500f, 300f, 700f)]
    [InlineData((int)WindowEdges.Top, -150f, 100f, 100f, 100f, 0f, 300f, 300f)]
    public void EachRowOfTheValueTableHolds(
        int edges, float distance, float startX, float startY, float x, float y, float width, float height)
    {
        foreach (bool windowIsRoot in new[] { false, true })
        {
            WindowTree tree = Create(new float2(startX, startY), windowIsRoot);

            Drag(tree, (WindowEdges)edges, AlongAxis((WindowEdges)edges, distance));

            AssertShown(tree, new float4(x, y, width, height));
        }
    }

    /// <summary>
    /// A close button at the start of the bar moves the drag area by 24. The right edge at x -200 then stops at 248:
    /// the area starts at -176, and 48 pixels of it stay in the viewport.
    /// </summary>
    [Fact]
    public void TheReachFollowsADragAreaAfterTheCloseButton()
    {
        WindowTree tree = Create(new float2(-200f, 100f));
        tree.Window.TitleBar.Inline.FlexDirection = FlexDirection.RowReverse;
        tree.Settle();

        Drag(tree, WindowEdges.Right, new float2(-150f, 0f));

        AssertShown(tree, new float4(-200f, 100f, 248f, 200f));
    }

    /// <summary>
    /// A window of 60 has a drag area of 36, and the full area must stay inside while it is narrower than 48. A growth
    /// thus stops when the area reaches the side of the viewport: at 45 from x 755, and at 41 for a left edge from x 5.
    /// The clamp of the layout does not move the window.
    /// </summary>
    /// <param name="edges">The edge, as a number, because the type is internal.</param>
    /// <param name="distance">The distance on X.</param>
    /// <param name="startX">The x of the start position.</param>
    /// <param name="x">The expected x of the position.</param>
    /// <param name="width">The expected width.</param>
    [Theory]
    [InlineData((int)WindowEdges.Right, 50f, 755f, 755f, 69f)]
    [InlineData((int)WindowEdges.Right, 50f, 764f, 764f, 60f)]
    [InlineData((int)WindowEdges.Left, -50f, 5f, 0f, 65f)]
    public void ANarrowDragAreaStopsTheGrowthAtTheSide(int edges, float distance, float startX, float x, float width)
    {
        WindowTree tree = Create(new float2(startX, 100f));
        tree.Window.Inline.Width = 60;
        tree.Settle();

        Drag(tree, (WindowEdges)edges, new float2(distance, 0f));

        AssertShown(tree, new float4(x, 100f, width, 200f));
    }

    /// <summary>
    /// The reach limit is the same in each move of one drag, with a new layout between the moves and in one drain. The
    /// second move goes past the limit, after the first one changed the width of the drag area.
    /// </summary>
    /// <param name="updateEachMove"><see langword="true"/> to run an update after each move.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheReachDoesNotChangeDuringADrag(bool updateEachMove)
    {
        WindowTree right = Create(new float2(-200f, 100f));
        right.Context.PushEvent(PointerTree.Down(new float2(100f, 200f), PointerButton.Left));
        MoveTo(right, new float2(80f, 200f), updateEachMove);
        AssertSet(right, new float4(-200f, 100f, 280f, 200f));
        MoveTo(right, new float2(0f, 200f), updateEachMove);
        AssertSet(right, new float4(-200f, 100f, 272f, 200f));

        WindowTree left = Create(new float2(700f, 100f));
        left.Context.PushEvent(PointerTree.Down(new float2(700f, 200f), PointerButton.Left));
        MoveTo(left, new float2(720f, 200f), updateEachMove);
        AssertSet(left, new float4(720f, 100f, 280f, 200f));
        MoveTo(left, new float2(799f, 200f), updateEachMove);
        AssertSet(left, new float4(752f, 100f, 248f, 200f));
    }

    /// <summary>
    /// A maximum of 320 x 220 stops each edge. The opposite edge stands still, so the position stops too: the top-left
    /// corner gives the position (80, 80).
    /// </summary>
    [Fact]
    public void TheMaximumStopsEachEdge()
    {
        WindowTree topLeft = Create(WindowTree.StartPosition);
        SetMaximum(topLeft, 320, 220);
        Drag(topLeft, WindowEdges.Left | WindowEdges.Top, new float2(-90f, -90f));
        AssertShown(topLeft, new float4(80f, 80f, 320f, 220f));

        WindowTree bottomRight = Create(WindowTree.StartPosition);
        SetMaximum(bottomRight, 320, 220);
        Drag(bottomRight, WindowEdges.Right | WindowEdges.Bottom, new float2(90f, 90f));
        AssertShown(bottomRight, new float4(100f, 100f, 320f, 220f));
    }

    /// <summary>A minimum of 25% resolves against the viewport of 800 x 600, so the edges stop at 200 x 150.</summary>
    [Fact]
    public void APercentMinimumResolvesAgainstTheContainingBlock()
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Window.Inline.MinWidth = Length.Percent(25f);
        tree.Window.Inline.MinHeight = Length.Percent(25f);
        tree.Settle();

        Drag(tree, WindowEdges.Left | WindowEdges.Top, new float2(500f, 500f));

        AssertShown(tree, new float4(200f, 150f, 200f, 150f));
    }

    /// <summary>
    /// A sheet minimum of 150 x 60 replaces the floor. An inline minimum of 120 x 40 wins over the sheet, also when it
    /// is smaller.
    /// </summary>
    [Fact]
    public void AnInlineMinimumWinsOverASheetMinimum()
    {
        StyleSheet sheet = new StyleSheet.Builder()
            .Add(
                Selector.For(new CompoundSelector { Type = ElementType.Intern("WindowChrome") }),
                new StyleProperties { MinWidth = 150, MinHeight = 60 })
            .Build();

        WindowTree fromSheet = Create(WindowTree.StartPosition);
        fromSheet.Context.AddSheet(sheet);
        fromSheet.Settle();
        Drag(fromSheet, WindowEdges.Right | WindowEdges.Bottom, new float2(-500f, -500f));
        AssertShown(fromSheet, new float4(100f, 100f, 150f, 60f));

        WindowTree inline = Create(WindowTree.StartPosition);
        inline.Context.AddSheet(sheet);
        inline.Window.Inline.MinWidth = 120;
        inline.Window.Inline.MinHeight = 40;
        inline.Settle();
        Drag(inline, WindowEdges.Right | WindowEdges.Bottom, new float2(-500f, -500f));
        AssertShown(inline, new float4(100f, 100f, 120f, 40f));
    }

    /// <summary>
    /// A left drag to x 280 gives the rect (280, 100, 120, 200), so the right edge is 400. Code then sets a minimum
    /// width of 200. The layout grows the window and keeps the position, so the shown right edge goes to 480. Each next
    /// move holds at the minimum size and writes the position back to x 200, so the right edge stands still at 400.
    /// That move calls <see cref="WindowChrome.Moved"/> and calls no <see cref="WindowChrome.Resized"/>.
    /// </summary>
    /// <param name="updateEachMove"><see langword="true"/> to run an update after each move, or <see langword="false"/>
    /// to drain the moves with no layout between them.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ANewInlineMinimumMidLeftDragKeepsTheRightEdge(bool updateEachMove)
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        int moved = 0;
        int resized = 0;
        tree.Window.Moved = _ => moved++;
        tree.Window.Resized = _ => resized++;

        // The drag shrinks the window to a width of 120. The right edge is 400.
        tree.Context.PushEvent(PointerTree.Down(new float2(100f, 200f), PointerButton.Left));
        MoveTo(tree, new float2(280f, 200f), updateEachMove);
        AssertSet(tree, new float4(280f, 100f, 120f, 200f));
        tree.Settle();
        AssertShown(tree, new float4(280f, 100f, 120f, 200f));
        Assert.Equal(1, moved);
        Assert.Equal(1, resized);

        // The new minimum grows the window and keeps the position, so the layout shows the wrong right edge.
        tree.Window.MinimumSize = new float2(200f, 0f);
        tree.Settle();
        AssertShown(tree, new float4(280f, 100f, 200f, 200f));
        Assert.Equal(1, moved);
        Assert.Equal(1, resized);

        // The next move changes no size, so only the position write brings the far edge back.
        MoveTo(tree, new float2(281f, 200f), updateEachMove);
        AssertSet(tree, new float4(200f, 100f, 200f, 200f));
        tree.Settle();
        AssertShown(tree, new float4(200f, 100f, 200f, 200f));
        Assert.Equal(2, moved);
        Assert.Equal(1, resized);

        // A move with the same delta changes nothing and calls nothing.
        MoveTo(tree, new float2(281f, 200f), updateEachMove);
        Assert.Equal(2, moved);
        Assert.Equal(1, resized);
        tree.Settle();
        AssertShown(tree, new float4(200f, 100f, 200f, 200f));

        // A move back grows the window on the far side of the pointer, and the edge holds at 400.
        MoveTo(tree, new float2(190f, 200f), updateEachMove);
        AssertSet(tree, new float4(190f, 100f, 210f, 200f));
        tree.Settle();
        AssertShown(tree, new float4(190f, 100f, 210f, 200f));
        Assert.Equal(3, moved);
        Assert.Equal(2, resized);

        Release(tree);
        tree.Settle();
        AssertShown(tree, new float4(190f, 100f, 210f, 200f));
    }

    /// <summary>
    /// A top drag to y 180 gives the rect (100, 180, 300, 120), so the bottom edge is 300. Code then sets a minimum
    /// height of 150, and the shown bottom edge goes to 330. Each next move holds at the minimum height and writes the
    /// position back to y 150, so the bottom edge stands still at 300.
    /// </summary>
    /// <param name="updateEachMove"><see langword="true"/> to run an update after each move, or <see langword="false"/>
    /// to drain the moves with no layout between them.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ANewInlineMinimumMidTopDragKeepsTheBottomEdge(bool updateEachMove)
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        int moved = 0;
        int resized = 0;
        tree.Window.Moved = _ => moved++;
        tree.Window.Resized = _ => resized++;

        // The drag shrinks the window to a height of 120. The bottom edge is 300.
        tree.Context.PushEvent(PointerTree.Down(new float2(250f, 100f), PointerButton.Left));
        MoveTo(tree, new float2(250f, 180f), updateEachMove);
        AssertSet(tree, new float4(100f, 180f, 300f, 120f));
        tree.Settle();
        AssertShown(tree, new float4(100f, 180f, 300f, 120f));
        Assert.Equal(1, moved);
        Assert.Equal(1, resized);

        // The new minimum grows the window and keeps the position, so the layout shows the wrong bottom edge.
        tree.Window.MinimumSize = new float2(0f, 150f);
        tree.Settle();
        AssertShown(tree, new float4(100f, 180f, 300f, 150f));
        Assert.Equal(1, moved);
        Assert.Equal(1, resized);

        // The next move changes no size, so only the position write brings the far edge back.
        MoveTo(tree, new float2(250f, 190f), updateEachMove);
        AssertSet(tree, new float4(100f, 150f, 300f, 150f));
        tree.Settle();
        AssertShown(tree, new float4(100f, 150f, 300f, 150f));
        Assert.Equal(2, moved);
        Assert.Equal(1, resized);

        // A move with the same delta changes nothing and calls nothing.
        MoveTo(tree, new float2(250f, 190f), updateEachMove);
        Assert.Equal(2, moved);
        Assert.Equal(1, resized);
        tree.Settle();
        AssertShown(tree, new float4(100f, 150f, 300f, 150f));

        // A move back grows the window on the far side of the pointer, and the edge holds at 300.
        MoveTo(tree, new float2(250f, 120f), updateEachMove);
        AssertSet(tree, new float4(100f, 120f, 300f, 180f));
        tree.Settle();
        AssertShown(tree, new float4(100f, 120f, 300f, 180f));
        Assert.Equal(3, moved);
        Assert.Equal(2, resized);

        Release(tree);
        tree.Settle();
        AssertShown(tree, new float4(100f, 120f, 300f, 180f));
    }

    /// <summary>
    /// The same scene as <see cref="ANewInlineMinimumMidLeftDragKeepsTheRightEdge"/>, and a sheet gives the minimum of
    /// 200 during the drag instead of an inline value. The right edge stands still at 400.
    /// </summary>
    /// <param name="updateEachMove"><see langword="true"/> to run an update after each move, or <see langword="false"/>
    /// to drain the moves with no layout between them.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ANewSheetMinimumMidLeftDragKeepsTheRightEdge(bool updateEachMove)
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        int moved = 0;
        int resized = 0;
        tree.Window.Moved = _ => moved++;
        tree.Window.Resized = _ => resized++;

        tree.Context.PushEvent(PointerTree.Down(new float2(100f, 200f), PointerButton.Left));
        MoveTo(tree, new float2(280f, 200f), updateEachMove);
        tree.Settle();
        AssertShown(tree, new float4(280f, 100f, 120f, 200f));
        Assert.Equal(1, moved);
        Assert.Equal(1, resized);

        // The new sheet rule grows the window and keeps the position, so the layout shows the wrong right edge.
        tree.Context.AddSheet(MinimumSheet(200f, 0f));
        tree.Settle();
        AssertShown(tree, new float4(280f, 100f, 200f, 200f));
        Assert.Equal(1, moved);
        Assert.Equal(1, resized);

        MoveTo(tree, new float2(281f, 200f), updateEachMove);
        AssertSet(tree, new float4(200f, 100f, 200f, 200f));
        tree.Settle();
        AssertShown(tree, new float4(200f, 100f, 200f, 200f));
        Assert.Equal(2, moved);
        Assert.Equal(1, resized);

        MoveTo(tree, new float2(190f, 200f), updateEachMove);
        AssertSet(tree, new float4(190f, 100f, 210f, 200f));
        tree.Settle();
        AssertShown(tree, new float4(190f, 100f, 210f, 200f));
        Assert.Equal(3, moved);
        Assert.Equal(2, resized);

        Release(tree);
        tree.Settle();
        AssertShown(tree, new float4(190f, 100f, 210f, 200f));
    }

    /// <summary>
    /// The same scene as <see cref="ANewInlineMinimumMidTopDragKeepsTheBottomEdge"/>, and a sheet gives the minimum of
    /// 150 during the drag instead of an inline value. The bottom edge stands still at 300.
    /// </summary>
    /// <param name="updateEachMove"><see langword="true"/> to run an update after each move, or <see langword="false"/>
    /// to drain the moves with no layout between them.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ANewSheetMinimumMidTopDragKeepsTheBottomEdge(bool updateEachMove)
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        int moved = 0;
        int resized = 0;
        tree.Window.Moved = _ => moved++;
        tree.Window.Resized = _ => resized++;

        tree.Context.PushEvent(PointerTree.Down(new float2(250f, 100f), PointerButton.Left));
        MoveTo(tree, new float2(250f, 180f), updateEachMove);
        tree.Settle();
        AssertShown(tree, new float4(100f, 180f, 300f, 120f));
        Assert.Equal(1, moved);
        Assert.Equal(1, resized);

        // The new sheet rule grows the window and keeps the position, so the layout shows the wrong bottom edge.
        tree.Context.AddSheet(MinimumSheet(0f, 150f));
        tree.Settle();
        AssertShown(tree, new float4(100f, 180f, 300f, 150f));
        Assert.Equal(1, moved);
        Assert.Equal(1, resized);

        MoveTo(tree, new float2(250f, 190f), updateEachMove);
        AssertSet(tree, new float4(100f, 150f, 300f, 150f));
        tree.Settle();
        AssertShown(tree, new float4(100f, 150f, 300f, 150f));
        Assert.Equal(2, moved);
        Assert.Equal(1, resized);

        MoveTo(tree, new float2(250f, 120f), updateEachMove);
        AssertSet(tree, new float4(100f, 120f, 300f, 180f));
        tree.Settle();
        AssertShown(tree, new float4(100f, 120f, 300f, 180f));
        Assert.Equal(3, moved);
        Assert.Equal(2, resized);

        Release(tree);
        tree.Settle();
        AssertShown(tree, new float4(100f, 120f, 300f, 180f));
    }

    /// <summary>
    /// A minimum of 0 is a set value, so the floor does not apply. The border of 6 and the padding of 10 then give the
    /// smallest size of the engine: 32 x 32. The opposite corner stands still at (400, 300).
    /// </summary>
    [Fact]
    public void TheBorderAndThePaddingBoundAMinimumOfZero()
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Window.Inline.MinWidth = 0;
        tree.Window.Inline.MinHeight = 0;
        tree.Window.Inline.BorderWidth = LengthEdges.All(6f);
        tree.Window.Inline.Padding = LengthEdges.All(10f);
        tree.Settle();

        Drag(tree, WindowEdges.Left | WindowEdges.Top, new float2(500f, 500f));

        AssertShown(tree, new float4(368f, 268f, 32f, 32f));
    }

    /// <summary>
    /// A window of 60 x 30 is below the floor of 96 x 48. The start size widens the range: the window does not jump, it
    /// does not shrink, and it grows with the pointer.
    /// </summary>
    [Fact]
    public void AWindowBelowTheFloorGrowsAndDoesNotShrink()
    {
        WindowTree shrink = CreateSmall();
        Drag(shrink, WindowEdges.Right | WindowEdges.Bottom, new float2(-10f, -10f));
        AssertShown(shrink, new float4(100f, 100f, 60f, 30f));

        WindowTree grow = CreateSmall();
        Drag(grow, WindowEdges.Right | WindowEdges.Bottom, new float2(5f, 5f));
        AssertShown(grow, new float4(100f, 100f, 65f, 35f));

        static WindowTree CreateSmall()
        {
            WindowTree tree = Create(WindowTree.StartPosition);
            tree.Window.Inline.Width = 60;
            tree.Window.Inline.Height = 30;
            tree.Settle();
            return tree;
        }
    }

    /// <summary>
    /// A minimum of 250 above a maximum of 200 leaves one value in the range, so neither side resizes the width. The
    /// engine shows the maximum. The drag writes nothing and calls nothing.
    /// </summary>
    [Fact]
    public void AMinimumAboveTheMaximumLocksTheAxis()
    {
        foreach (float distance in new[] { -50f, 50f })
        {
            WindowTree tree = Create(WindowTree.StartPosition);
            tree.Window.Inline.MinWidth = 250;
            tree.Window.Inline.MaxWidth = 200;
            tree.Settle();
            int moved = 0;
            tree.Window.Moved = _ => moved++;

            Drag(tree, WindowEdges.Left, new float2(distance, 0f));

            AssertShown(tree, new float4(100f, 100f, 200f, 200f));
            Assert.Equal(Length.Px(300f), tree.Window.Inline.Width);
            Assert.Equal(0, moved);
        }
    }

    /// <summary>
    /// A maximum of 80 is below the floor of 96, and the style has no minimum. The start width of 60 and the maximum
    /// bound the range.
    /// </summary>
    /// <param name="distance">The distance of the right edge.</param>
    /// <param name="width">The expected width.</param>
    [Theory]
    [InlineData(-50f, 60f)]
    [InlineData(10f, 70f)]
    [InlineData(50f, 80f)]
    public void AMaximumBelowTheFloorBoundsTheRangeWithTheStart(float distance, float width)
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Window.Inline.Width = 60;
        tree.Window.Inline.MaxWidth = 80;
        tree.Settle();

        Drag(tree, WindowEdges.Right, new float2(distance, 0f));

        AssertShown(tree, new float4(100f, 100f, width, 200f));
    }

    /// <summary>
    /// A viewport of 10 is lower than the bar of 24, so the window shows at y 0. The top edge does not move, and the
    /// drag keeps the set position and calls nothing.
    /// </summary>
    [Fact]
    public void AViewportLowerThanTheBarLocksTheTopEdge()
    {
        foreach (float distance in new[] { -20f, 20f })
        {
            WindowTree tree = Create(WindowTree.StartPosition);
            tree.Context.ViewportSize = new float2(800f, 10f);
            tree.Settle();
            int moved = 0;
            tree.Window.Moved = _ => moved++;

            Drag(tree, WindowEdges.Top, new float2(0f, distance));

            Assert.Equal(new float4(100f, 0f, 300f, 200f), tree.Window.Layout.Rect);
            Assert.Equal(WindowTree.StartPosition, tree.Window.Position);
            Assert.Equal(0, moved);
        }
    }

    /// <summary>
    /// A <c>NaN</c> bound gives no reach limit on its axis, and a percent minimum there counts as not set. The left edge
    /// goes to the floor past the place of 752, and the top edge goes above 0.
    /// </summary>
    [Fact]
    public void ANaNBoundGivesNoReachLimit()
    {
        WindowTree left = Create(new float2(700f, 100f), windowIsRoot: true);
        left.Context.ViewportSize = new float2(float.NaN, 600f);
        left.Window.Inline.MinWidth = Length.Percent(25f);
        left.Settle();
        Drag(left, WindowEdges.Left, new float2(500f, 0f));
        AssertShown(left, new float4(904f, 100f, 96f, 200f));

        WindowTree top = Create(WindowTree.StartPosition, windowIsRoot: true);
        top.Context.ViewportSize = new float2(800f, float.NaN);
        top.Settle();
        Drag(top, WindowEdges.Top, new float2(0f, -500f));
        AssertShown(top, new float4(100f, -400f, 300f, 700f));
    }

    /// <summary>
    /// A bar with a fixed width of 64 breaks the prediction of the drag area. The left edge goes to -100, and the clamp
    /// of the layout then shows the window at 0, so the full drag area of 40 stays reachable.
    /// </summary>
    [Fact]
    public void AFixedBarWidthKeepsTheBarReachableThroughTheClamp()
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Window.TitleBar.Inline.Width = 64;
        tree.Settle();

        Drag(tree, WindowEdges.Left, new float2(-200f, 0f));

        AssertSet(tree, new float4(-100f, 100f, 500f, 200f));
        Assert.Equal(new float4(0f, 100f, 500f, 200f), tree.Window.Layout.Rect);
    }

    /// <summary>
    /// A move with one component that is not finite changes nothing on both axes and calls nothing. The next finite move
    /// continues from the same start.
    /// </summary>
    /// <param name="x">The x of the bad move.</param>
    /// <param name="y">The y of the bad move.</param>
    [Theory]
    [InlineData(float.NaN, 80f)]
    [InlineData(80f, float.NaN)]
    [InlineData(float.PositiveInfinity, 80f)]
    [InlineData(80f, float.NegativeInfinity)]
    public void AMoveThatIsNotFiniteChangesNoAxis(float x, float y)
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        int moved = 0;
        tree.Window.Moved = _ => moved++;
        tree.Context.PushEvent(PointerTree.Down(new float2(100f, 100f), PointerButton.Left));

        MoveTo(tree, new float2(x, y), update: true);
        AssertShown(tree, new float4(100f, 100f, 300f, 200f));
        Assert.Equal(0, moved);

        MoveTo(tree, new float2(80f, 90f), update: true);
        AssertShown(tree, new float4(80f, 90f, 320f, 210f));
        Assert.Equal(1, moved);
    }

    /// <summary>
    /// The borders of the parent (10, 20, 30, 40) give a containing block of 760 x 540. The position counts from it: the
    /// top edge stops at y 0 of the block, and the left edge stops at x 712, the end of the range.
    /// </summary>
    [Fact]
    public void AParentBorderMovesTheReach()
    {
        WindowTree topLeft = Create(WindowTree.StartPosition);
        topLeft.Root!.Inline.BorderWidth = new LengthEdges(10, 20, 30, 40);
        topLeft.Settle();
        Drag(topLeft, WindowEdges.Left | WindowEdges.Top, new float2(-200f, -200f));
        AssertSet(topLeft, new float4(-100f, 0f, 500f, 300f));
        Assert.Equal(new float4(-90f, 20f, 500f, 300f), topLeft.Window.Layout.Rect);

        WindowTree left = Create(new float2(700f, 100f));
        left.Root!.Inline.BorderWidth = new LengthEdges(10, 20, 30, 40);
        left.Settle();
        Drag(left, WindowEdges.Left, new float2(100f, 0f));
        AssertSet(left, new float4(712f, 100f, 288f, 200f));
        Assert.Equal(new float4(722f, 120f, 288f, 200f), left.Window.Layout.Rect);
    }

    /// <summary>
    /// A window margin of (5, 7) moves the range of the position and not the shown range: the top edge stops at the
    /// shown y 0, and the left edge stops at the shown x 752.
    /// </summary>
    /// <param name="windowIsRoot"><see langword="true"/> for a window that is a root.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AWindowMarginKeepsTheShownReach(bool windowIsRoot)
    {
        WindowTree top = Create(WindowTree.StartPosition, windowIsRoot);
        top.Window.Inline.Margin = new LengthEdges(5, 7, 0, 0);
        top.Settle();
        Drag(top, WindowEdges.Top, new float2(0f, -500f));
        AssertSet(top, new float4(100f, -7f, 300f, 307f));
        Assert.Equal(new float4(105f, 0f, 300f, 307f), top.Window.Layout.Rect);

        WindowTree left = Create(new float2(700f, 100f), windowIsRoot);
        left.Window.Inline.Margin = new LengthEdges(5, 7, 0, 0);
        left.Settle();
        Drag(left, WindowEdges.Left, new float2(100f, 0f));
        AssertSet(left, new float4(747f, 100f, 253f, 200f));
        Assert.Equal(new float4(752f, 107f, 253f, 200f), left.Window.Layout.Rect);
    }

    /// <summary>
    /// The left edge goes past the minimum and back. The edge stays while the pointer is still past its point, and the
    /// pointer then finds the same point of the edge, with one update for each move and in one drain.
    /// </summary>
    /// <param name="updateEachMove"><see langword="true"/> to run an update after each move.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ThePointerKeepsItsPointAfterAMovePastTheMinimum(bool updateEachMove)
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        int moved = 0;
        tree.Window.Moved = _ => moved++;
        tree.Context.PushEvent(PointerTree.Down(new float2(98f, 200f), PointerButton.Left));

        MoveTo(tree, new float2(500f, 200f), updateEachMove);
        AssertSet(tree, new float4(304f, 100f, 96f, 200f));

        MoveTo(tree, new float2(303f, 200f), updateEachMove);
        AssertSet(tree, new float4(304f, 100f, 96f, 200f));
        Assert.Equal(1, moved);

        MoveTo(tree, new float2(198f, 200f), updateEachMove);
        AssertSet(tree, new float4(200f, 100f, 200f, 200f));

        MoveTo(tree, new float2(98f, 200f), updateEachMove);
        tree.Settle();
        AssertShown(tree, new float4(100f, 100f, 300f, 200f));
        Assert.Equal(3, moved);
    }

    /// <summary>
    /// A right and a bottom edge call <see cref="WindowChrome.Moved"/> 0 times. A left edge calls it one time for each
    /// move that changes the size, with the window as the sender and with the new size in place.
    /// </summary>
    [Fact]
    public void MovedRunsOnceForEachChangedLeftMoveOnly()
    {
        WindowTree right = Create(WindowTree.StartPosition);
        int rightCalls = 0;
        right.Window.Moved = _ => rightCalls++;
        Drag(right, WindowEdges.Right, new float2(50f, 0f));
        Release(right);
        Drag(right, WindowEdges.Bottom, new float2(0f, 50f));
        Assert.Equal(0, rightCalls);

        WindowTree left = Create(WindowTree.StartPosition);
        int leftCalls = 0;
        WindowChrome? sender = null;
        float2 sizeInCall = default;
        left.Window.Moved = w =>
        {
            leftCalls++;
            sender = w;
            sizeInCall = w.AppliedSize();
        };

        // The third move repeats the second one, and the fourth one moves on the other axis. Both change nothing.
        left.Context.PushEvent(PointerTree.Down(new float2(100f, 200f), PointerButton.Left));
        MoveTo(left, new float2(90f, 200f), update: false);
        MoveTo(left, new float2(80f, 200f), update: false);
        MoveTo(left, new float2(80f, 200f), update: false);
        MoveTo(left, new float2(80f, 230f), update: false);

        Assert.Equal(2, leftCalls);
        Assert.Same(left.Window, sender);
        Assert.Equal(new float2(320f, 200f), sizeInCall);
    }

    /// <summary>
    /// A shrink of the viewport to 400 x 300 shows the window at (352, 276) and keeps the set position (700, 500). A left
    /// drag by -20 starts from the shown place, so it gives (332, 276) and a width of 320, and it calls
    /// <see cref="WindowChrome.Moved"/> one time.
    /// </summary>
    [Fact]
    public void ALeftDragAfterAShrinkStartsFromTheShownPlace()
    {
        WindowTree tree = CreateShrunk(out Func<int> moved);

        tree.Context.PushEvent(PointerTree.Down(new float2(352f, 295f), PointerButton.Left));
        tree.Context.Update(0f);
        Assert.Equal(new float2(700f, 500f), tree.Window.Position);

        MoveTo(tree, new float2(332f, 295f), update: true);
        AssertShown(tree, new float4(332f, 276f, 320f, 200f));
        Assert.Equal(1, moved());
    }

    /// <summary>
    /// After the same shrink, the first right move that changes the size stores the shown place, so it calls
    /// <see cref="WindowChrome.Moved"/> one time. The second one calls nothing.
    /// </summary>
    [Fact]
    public void ARightDragAfterAShrinkStoresTheShownPlaceOnce()
    {
        WindowTree tree = CreateShrunk(out Func<int> moved);

        tree.Context.PushEvent(PointerTree.Down(new float2(652f, 295f), PointerButton.Left));
        MoveTo(tree, new float2(662f, 295f), update: true);
        AssertShown(tree, new float4(352f, 276f, 310f, 200f));
        Assert.Equal(1, moved());

        MoveTo(tree, new float2(672f, 295f), update: true);
        AssertShown(tree, new float4(352f, 276f, 320f, 200f));
        Assert.Equal(1, moved());
    }

    /// <summary>
    /// A right edge keeps an auto height, and a move on a corner that changes the width only does so too. A bottom edge
    /// starts from the height of the layout.
    /// </summary>
    [Fact]
    public void ADragWritesAChangedAxisOnly()
    {
        WindowTree tree = Create(WindowTree.StartPosition);
        tree.Window.Inline.Height = Length.Auto;
        tree.Window.ContentArea.Inline.Height = 100;
        tree.Settle();
        Assert.Equal(new float4(100f, 100f, 300f, 124f), tree.Window.Layout.Rect);

        Drag(tree, WindowEdges.Right, new float2(20f, 0f));
        Release(tree);
        Drag(tree, WindowEdges.Right | WindowEdges.Bottom, new float2(20f, 0f));
        Release(tree);
        Assert.Equal(Length.Auto, tree.Window.Inline.Height);
        Assert.Equal(new float4(100f, 100f, 340f, 124f), tree.Window.Layout.Rect);

        Drag(tree, WindowEdges.Bottom, new float2(0f, 30f));
        AssertShown(tree, new float4(100f, 100f, 340f, 154f));
    }

    /// <summary>
    /// Creates the settled scene. The root has an auto size, so it takes the viewport size in each layout.
    /// </summary>
    /// <param name="position">The set position of the window.</param>
    /// <param name="windowIsRoot"><see langword="true"/> for a window that is a root.</param>
    /// <returns>The scene after one update.</returns>
    private static WindowTree Create(float2 position, bool windowIsRoot = false)
    {
        WindowTree tree = new(new WindowChrome.CreateInfo { Position = position }, windowIsRoot);
        if (tree.Root is not null)
        {
            tree.Root.Inline.Width = Length.Auto;
            tree.Root.Inline.Height = Length.Auto;
        }

        tree.Settle();
        return tree;
    }

    /// <summary>Creates a window at (700, 500) that a viewport of 400 x 300 shows at (352, 276).</summary>
    /// <param name="moved">Gives the number of <see cref="WindowChrome.Moved"/> calls.</param>
    /// <returns>The settled scene.</returns>
    private static WindowTree CreateShrunk(out Func<int> moved)
    {
        WindowTree tree = Create(new float2(700f, 500f));
        tree.Context.ViewportSize = new float2(400f, 300f);
        tree.Settle();
        Assert.Equal(new float4(352f, 276f, 300f, 200f), tree.Window.Layout.Rect);

        int calls = 0;
        tree.Window.Moved = _ => calls++;
        moved = () => calls;
        return tree;
    }

    /// <summary>Writes an inline maximum and settles the scene.</summary>
    private static void SetMaximum(WindowTree tree, float width, float height)
    {
        tree.Window.Inline.MaxWidth = width;
        tree.Window.Inline.MaxHeight = height;
        tree.Settle();
    }

    /// <summary>Builds a sheet that gives the window a minimum on one axis.</summary>
    /// <param name="width">The minimum width in pixels, or 0 for no rule on the width.</param>
    /// <param name="height">The minimum height in pixels, or 0 for no rule on the height.</param>
    /// <returns>The built sheet.</returns>
    private static StyleSheet MinimumSheet(float width, float height)
    {
        StyleProperties properties = new();
        if (width > 0f)
        {
            properties.MinWidth = width;
        }

        if (height > 0f)
        {
            properties.MinHeight = height;
        }

        return new StyleSheet.Builder()
            .Add(
                Selector.For(new CompoundSelector { Type = ElementType.Intern("WindowChrome") }),
                properties)
            .Build();
    }

    /// <summary>
    /// Presses the middle of an edge or the point of a corner of the shown window, moves by a distance, and updates. It
    /// checks that the press hits the grip of the edges. The button stays down.
    /// </summary>
    private static void Drag(WindowTree tree, WindowEdges edges, float2 distance)
    {
        float4 rect = PointerTree.ViewportRect(tree.Window);
        float2 press = new(
            rect.X + (rect.Z * Part(edges, WindowEdges.Left, WindowEdges.Right)),
            rect.Y + (rect.W * Part(edges, WindowEdges.Top, WindowEdges.Bottom)));
        Assert.Same(WindowGripTests.GripOf(tree.Window, edges), tree.Context.HitTest(press));

        tree.Context.PushEvent(PointerTree.Down(press, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(press + distance));
        tree.Context.Update(0f);
    }

    /// <summary>Releases the left button outside the window, and updates.</summary>
    private static void Release(WindowTree tree)
    {
        tree.Context.PushEvent(PointerTree.Up(new float2(790f, 590f), PointerButton.Left));
        tree.Context.Update(0f);
    }

    /// <summary>Gives 0 for the start edge, 1 for the end edge, and 0.5 for no edge of the axis.</summary>
    private static float Part(WindowEdges edges, WindowEdges start, WindowEdges end)
    {
        return (edges & start) != 0 ? 0f : (edges & end) != 0 ? 1f : 0.5f;
    }

    /// <summary>Gives a distance along the axis that an edge moves on.</summary>
    private static float2 AlongAxis(WindowEdges edge, float distance)
    {
        return edge is WindowEdges.Left or WindowEdges.Right ? new float2(distance, 0f) : new float2(0f, distance);
    }

    /// <summary>Pushes a move and drains it, with a full update when the flag is set.</summary>
    private static void MoveTo(WindowTree tree, float2 point, bool update)
    {
        tree.Context.PushEvent(PointerTree.Move(point));
        if (update)
        {
            tree.Context.Update(0f);
        }
        else
        {
            tree.Context.DrainEvents();
        }
    }

    /// <summary>Checks the set position and the newest size. It needs no layout after the move.</summary>
    private static void AssertSet(WindowTree tree, float4 expected)
    {
        float2 position = tree.Window.Position;
        float2 size = tree.Window.AppliedSize();
        Assert.Equal(expected, new float4(position.X, position.Y, size.X, size.Y));
    }

    /// <summary>
    /// Checks the set position, the newest size, and the shown rect. The scene has no parent border and no margin, so
    /// they hold the same values.
    /// </summary>
    private static void AssertShown(WindowTree tree, float4 expected)
    {
        AssertSet(tree, expected);
        Assert.Equal(expected, tree.Window.Layout.Rect);
    }
}
