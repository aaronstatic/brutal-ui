using Brutal.Numerics;
using Xunit;

namespace BrutalUi.Core.Tests;

/// <summary>
/// Tests of the corner resize of <see cref="WindowChrome"/>: a left press on the bottom-right grip and a move
/// resize the window with the pointer. The drag changes the size only, and keeps <see cref="WindowChrome.Position"/>.
/// </summary>
/// <remarks>
/// <para>
/// The scene is <see cref="WindowTree"/>: the window is 300 x 200 at (100, 100), and the shown rect is the border
/// box. The corner grip rect is (388, 288, 16, 16) in viewport pixels. A press at its center, (398, 298), starts a
/// drag. A move to (448, 338) is the delta (50, 40), so the size becomes 350 x 240. The tests intern no class.
/// </para>
/// <para>
/// This build has no minimum, no maximum, and no reach limit: the only limit is 0 or more on each axis. No test
/// checks a report, because this phase calls nothing.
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
}
