using Brutal.Numerics;
using Xunit;

namespace BrutalUi.Core.Tests;

/// <summary>
/// Tests of the resize grip of <see cref="WindowChrome"/>: the rect of the bottom-right corner, the hit points of
/// the band, and the capture slot of the window. This build has one grip.
/// </summary>
/// <remarks>
/// <para>
/// The scene is <see cref="WindowTree"/>: the window is 300 x 200 at (100, 100). The corner grip rect is
/// X = W - 12, Y = H - 12, 16 x 16, counted from the border box of the window, so the rect is (288, 188, 16, 16),
/// and in viewport pixels (388, 288, 16, 16). The hit test is half-open: the point (403, 303) is inside, and
/// (404, 304) is outside. The tests intern no class.
/// </para>
/// <para>
/// A rect counts from the border box of the window, so a border and a padding of the window change no row of the
/// grip table: the window rect itself is the border box.
/// </para>
/// </remarks>
public sealed class WindowGripTests
{
    /// <summary>A point inside the corner grip at the start position: the outer band at (403, 303).</summary>
    private static readonly float2 InOuterBand = new(403f, 303f);

    /// <summary>The center of the corner grip at the start position: (398, 298).</summary>
    private static readonly float2 InCorner = new(398f, 298f);

    /// <summary>The corner of the grip table, exclusive on both axes: (404, 304).</summary>
    private static readonly float2 PastCorner = new(404f, 304f);

    /// <summary>
    /// The constructor adds one grip at child index 2. After a layout the grip holds the corner row of the grip
    /// table: (288, 188, 16, 16) from the border box, and (388, 288, 16, 16) in viewport pixels.
    /// </summary>
    [Fact]
    public void TheCornerGripHoldsItsRect()
    {
        WindowTree tree = new();
        tree.Settle();
        WindowResizeGrip grip = tree.Window.Grips[0];

        Assert.Equal(3, tree.Window.Children.Count);
        Assert.Same(grip, tree.Window.Children[2]);
        Assert.Equal(new float4(288f, 188f, 16f, 16f), grip.Layout.Rect);
        Assert.Equal(new float4(388f, 288f, 16f, 16f), PointerTree.ViewportRect(grip));
    }

    /// <summary>
    /// The corner row holds with a border of 6 and with a padding of 10 on the window: a rect counts from the border
    /// box, so the grip keeps (388, 288, 16, 16) in viewport pixels.
    /// </summary>
    [Fact]
    public void TheCornerGripRectHoldsForABorderAndAPadding()
    {
        WindowTree border = new();
        border.Window.Inline.BorderWidth = LengthEdges.All(6f);
        border.Settle();

        Assert.Equal(new float4(388f, 288f, 16f, 16f), PointerTree.ViewportRect(border.Window.Grips[0]));

        WindowTree padding = new();
        padding.Window.Inline.Padding = LengthEdges.All(10f);
        padding.Settle();

        Assert.Equal(new float4(388f, 288f, 16f, 16f), PointerTree.ViewportRect(padding.Window.Grips[0]));
    }

    /// <summary>
    /// The hit at <see cref="InOuterBand"/> is the grip, because the band reaches 4 pixels outside the border, and
    /// the hit test is half-open. The hit at <see cref="InCorner"/>, the center, is the grip too.
    /// </summary>
    [Fact]
    public void TheGripIsTheHitAtTheCornerPoints()
    {
        WindowTree tree = new();
        tree.Settle();
        WindowResizeGrip grip = tree.Window.Grips[0];

        Assert.Same(grip, tree.Context.HitTest(InOuterBand));
        Assert.Same(grip, tree.Context.HitTest(InCorner));
    }

    /// <summary>The hit at <see cref="PastCorner"/> is nothing: the point is on the exclusive edge of the grip.</summary>
    [Fact]
    public void TheGripIsNoHitPastTheCorner()
    {
        WindowTree tree = new();
        tree.Settle();
        WindowResizeGrip grip = tree.Window.Grips[0];

        Assert.NotSame(grip, tree.Context.HitTest(PastCorner));
        Assert.Null(tree.Context.HitTest(PastCorner));
    }

    /// <summary>
    /// The capture slot of the window gets a press on the grip, because the capture walk runs before the grip stops
    /// the press. The press alone resizes nothing.
    /// </summary>
    [Fact]
    public void TheWindowCaptureSlotGetsTheGripPress()
    {
        WindowTree tree = new();
        tree.Settle();

        int captureDowns = 0;
        tree.Window.OnPointerDownCapture += (ref PointerEvent e) => captureDowns++;

        tree.Context.PushEvent(PointerTree.Down(InCorner, PointerButton.Left));
        tree.Context.Update(0f);

        Assert.Equal(1, captureDowns);
        Assert.Equal(new float4(100f, 100f, 300f, 200f), PointerTree.ViewportRect(tree.Window));
    }
}
