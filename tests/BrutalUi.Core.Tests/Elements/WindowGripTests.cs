using Brutal.Numerics;
using Xunit;

namespace BrutalUi.Core.Tests;

/// <summary>
/// Tests of the eight resize grips of <see cref="WindowChrome"/>: the rects, the hit points of the bands and the
/// corners, the rules that a sheet cannot break, the Tab order, the routing gate, and the capture slot of the window.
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
    /// <summary>The edges of the bottom-right corner grip.</summary>
    private const WindowEdges BottomRight = WindowEdges.Right | WindowEdges.Bottom;

    /// <summary>A fill that only the sheet of a test uses.</summary>
    private static readonly Rgba8 SheetFill = new(12, 34, 56, 255);

    /// <summary>A point inside the corner grip at the start position: the outer band at (403, 303).</summary>
    private static readonly float2 InOuterBand = new(403f, 303f);

    /// <summary>The center of the corner grip at the start position: (398, 298).</summary>
    private static readonly float2 InCorner = new(398f, 298f);

    /// <summary>The corner of the grip table, exclusive on both axes: (404, 304).</summary>
    private static readonly float2 PastCorner = new(404f, 304f);

    /// <summary>
    /// The constructor adds the corner grip last, at child index 9. After a layout the grip holds the corner row of the grip
    /// table: (288, 188, 16, 16) from the border box, and (388, 288, 16, 16) in viewport pixels.
    /// </summary>
    [Fact]
    public void TheCornerGripHoldsItsRect()
    {
        WindowTree tree = new();
        tree.Settle();
        WindowResizeGrip grip = GripOf(tree.Window, BottomRight);

        Assert.Equal(10, tree.Window.Children.Count);
        Assert.Same(grip, tree.Window.Children[9]);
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

        Assert.Equal(new float4(388f, 288f, 16f, 16f), PointerTree.ViewportRect(GripOf(border.Window, BottomRight)));

        WindowTree padding = new();
        padding.Window.Inline.Padding = LengthEdges.All(10f);
        padding.Settle();

        Assert.Equal(new float4(388f, 288f, 16f, 16f), PointerTree.ViewportRect(GripOf(padding.Window, BottomRight)));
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
        WindowResizeGrip grip = GripOf(tree.Window, BottomRight);

        Assert.Same(grip, tree.Context.HitTest(InOuterBand));
        Assert.Same(grip, tree.Context.HitTest(InCorner));
    }

    /// <summary>The hit at <see cref="PastCorner"/> is nothing: the point is on the exclusive edge of the grip.</summary>
    [Fact]
    public void TheGripIsNoHitPastTheCorner()
    {
        WindowTree tree = new();
        tree.Settle();
        WindowResizeGrip grip = GripOf(tree.Window, BottomRight);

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

    /// <summary>The eight grips follow the content area in the order of the grip table, and each holds its rect.</summary>
    [Fact]
    public void TheEightGripsHoldTheRectsOfTheTable()
    {
        WindowTree tree = new();
        tree.Settle();

        Assert.Equal(8, tree.Window.Grips.Length);
        for (int i = 0; i < tree.Window.Grips.Length; i++)
        {
            Assert.Same(tree.Window.Grips[i], tree.Window.Children[2 + i]);
        }

        AssertTable(tree.Window, 300f, 200f);
    }

    /// <summary>
    /// The hit in the middle of each edge is the edge. The hit at each corner point is the corner, because it is on top
    /// of the ends of its two edges.
    /// </summary>
    /// <param name="x">The x of the point.</param>
    /// <param name="y">The y of the point.</param>
    /// <param name="edges">The edges of the expected grip, as a number, because the type is internal.</param>
    [Theory]
    [InlineData(250f, 97f, (int)WindowEdges.Top)]
    [InlineData(250f, 303f, (int)WindowEdges.Bottom)]
    [InlineData(97f, 200f, (int)WindowEdges.Left)]
    [InlineData(403f, 200f, (int)WindowEdges.Right)]
    [InlineData(100f, 100f, (int)(WindowEdges.Left | WindowEdges.Top))]
    [InlineData(400f, 100f, (int)(WindowEdges.Right | WindowEdges.Top))]
    [InlineData(100f, 300f, (int)(WindowEdges.Left | WindowEdges.Bottom))]
    [InlineData(400f, 300f, (int)(WindowEdges.Right | WindowEdges.Bottom))]
    [InlineData(398f, 118f, (int)WindowEdges.Right)]
    [InlineData(390f, 104f, (int)(WindowEdges.Right | WindowEdges.Top))]
    public void TheCornersCoverTheEdges(float x, float y, int edges)
    {
        WindowTree tree = new();
        tree.Settle();

        Assert.Same(GripOf(tree.Window, (WindowEdges)edges), tree.Context.HitTest(new float2(x, y)));
    }

    /// <summary>
    /// The close button keeps its center (388, 112) and the point (386, 118): both lie outside the corner and outside
    /// the edge. A click there still reports.
    /// </summary>
    [Fact]
    public void TheCloseButtonKeepsItsCenter()
    {
        WindowTree tree = new();
        tree.Settle();
        int closes = 0;
        tree.Window.CloseRequested = _ => closes++;

        Assert.Same(tree.Window.CloseButton, tree.Context.HitTest(WindowTree.OverClose));
        Assert.Same(tree.Window.CloseButton, tree.Context.HitTest(new float2(386f, 118f)));

        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverClose, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Up(WindowTree.OverClose, PointerButton.Left));
        tree.Context.Update(0f);
        Assert.Equal(1, closes);
    }

    /// <summary>
    /// With <c>overflow: hidden</c> and a border of 2, the clip of the window is its padding box. The left grip takes
    /// the point at x 103, the window itself takes the border at x 101, and nothing takes the outer band at x 98.
    /// </summary>
    [Fact]
    public void AClipOfTheWindowCutsTheOuterBand()
    {
        WindowTree tree = new();
        tree.Window.Inline.Overflow = Overflow.Hidden;
        tree.Window.Inline.BorderWidth = LengthEdges.All(2f);
        tree.Settle();

        Assert.Same(GripOf(tree.Window, WindowEdges.Left), tree.Context.HitTest(new float2(103f, 200f)));
        Assert.Same(tree.Window, tree.Context.HitTest(new float2(101f, 200f)));
        Assert.Null(tree.Context.HitTest(new float2(98f, 200f)));
    }

    /// <summary>
    /// A rule with only <c>:hover</c> matches a hovered grip, and it neither paints nor hides it, because the inline
    /// values of the grip win. The hover state itself is on the grip.
    /// </summary>
    [Fact]
    public void AHoverRuleDoesNotPaintAGrip()
    {
        WindowTree tree = new();
        tree.Context.AddSheet(new StyleSheet.Builder()
            .Add(
                Selector.For(new CompoundSelector { States = PseudoStates.Hover }),
                new StyleProperties
                {
                    BackgroundColor = SheetFill,
                    BorderColor = SheetFill,
                    BorderWidth = LengthEdges.All(3f),
                    Opacity = 0f,
                    Display = Display.None,
                })
            .Build());
        tree.Settle();
        float2 point = new(250f, 97f);
        WindowResizeGrip grip = GripOf(tree.Window, WindowEdges.Top);

        tree.Context.PushEvent(PointerTree.Move(point));
        tree.Context.Update(0f);

        Assert.Equal(PseudoStates.Hover, grip.States);
        Assert.Equal(0, CountSheetFills(tree));
        Assert.Same(grip, tree.Context.HitTest(point));
        AssertTable(tree.Window, 300f, 200f);
    }

    /// <summary>
    /// A rule for the type <c>Element</c> matches the root, the bar, and the content area, and no grip. The three fills
    /// prove that the rule works.
    /// </summary>
    [Fact]
    public void AnElementRuleDoesNotPaintAGrip()
    {
        WindowTree tree = new();
        tree.Context.AddSheet(new StyleSheet.Builder()
            .Add(
                Selector.For(new CompoundSelector { Type = ElementType.Intern("Element") }),
                new StyleProperties { BackgroundColor = SheetFill })
            .Build());
        tree.Settle();

        Assert.Equal(3, CountSheetFills(tree));
        foreach (WindowResizeGrip grip in tree.Window.Grips)
        {
            Assert.Equal(Rgba8.Transparent, grip.Style.BackgroundColor);
        }
    }

    /// <summary>
    /// The grips take no focus, so Tab goes from the close button to the content and back to the close button, as it does
    /// for a window with no grip. A press on a grip clears the focus.
    /// </summary>
    [Fact]
    public void TheTabOrderHoldsNoGrip()
    {
        WindowTree tree = new();
        Button content = new(new Button.CreateInfo { Text = "Use" });
        tree.Window.Content = content;
        tree.Settle();

        foreach (Element expected in new Element[] { tree.Window.CloseButton, content, tree.Window.CloseButton })
        {
            tree.Context.PushEvent(PointerTree.Tab(shift: false));
            tree.Context.Update(0f);
            Assert.Same(expected, tree.Context.FocusedElement);
        }

        tree.Context.PushEvent(PointerTree.Down(InCorner, PointerButton.Left));
        tree.Context.Update(0f);
        Assert.Null(tree.Context.FocusedElement);
    }

    /// <summary>
    /// The routing gate is closed for the game in the outer band at x 403, so the game does not take a press that starts
    /// a resize. It is open at x 404, past the band.
    /// </summary>
    [Fact]
    public void ThePointerIsOverTheUiInTheOuterBand()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Move(new float2(403f, 200f)));
        tree.Context.Update(0f);
        Assert.True(tree.Context.RoutingGate.PointerOverUi);

        tree.Context.PushEvent(PointerTree.Move(new float2(404f, 200f)));
        tree.Context.Update(0f);
        Assert.False(tree.Context.RoutingGate.PointerOverUi);
    }

    /// <summary>
    /// The rects hold after an update with no change, and after a new layout of the parent that finds the window in its
    /// cache. They hold for a window in a layer and for a window that is a root.
    /// </summary>
    /// <param name="windowIsRoot"><see langword="true"/> for a window that is a root.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheRectsHoldAfterACacheHit(bool windowIsRoot)
    {
        WindowTree tree = new(windowIsRoot);
        tree.Settle();
        tree.Settle();
        AssertTable(tree.Window, 300f, 200f);

        Element other = new();
        other.Inline.Height = 10;
        if (tree.Root is null)
        {
            tree.Context.AddRoot(other);
        }
        else
        {
            tree.Root.Children.Add(other);
        }

        tree.Settle();
        AssertTable(tree.Window, 300f, 200f);
    }

    /// <summary>A window of 50% follows a new size of its parent, and the grips follow the window.</summary>
    [Fact]
    public void TheRectsFollowANewParentSize()
    {
        WindowTree tree = new();
        tree.Window.Inline.Width = Length.Percent(50f);
        tree.Window.Inline.Height = Length.Percent(50f);
        tree.Settle();
        AssertTable(tree.Window, 400f, 300f);

        tree.Root!.Inline.Width = 500;
        tree.Root.Inline.Height = 360;
        tree.Settle();
        AssertTable(tree.Window, 250f, 180f);
    }

    /// <summary>A hidden window takes no press on its bands. After a show, each grip holds its rect again.</summary>
    [Fact]
    public void TheRectsComeBackAfterAHideAndAShow()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Window.Inline.Display = Display.None;
        tree.Settle();
        Assert.Null(tree.Context.HitTest(InCorner));

        tree.Window.Inline.Display = Display.Flex;
        tree.Settle();
        AssertTable(tree.Window, 300f, 200f);
        Assert.Same(GripOf(tree.Window, BottomRight), tree.Context.HitTest(InCorner));
    }

    /// <summary>
    /// With <see cref="WindowChrome.Resizable"/> false, and with a disabled window, a press on each inner band
    /// reaches the bar, the content area, or the close button: no grip takes it and nothing resizes.
    /// </summary>
    /// <param name="viaDisabled"><see langword="true"/> to disable the window, or <see langword="false"/> to set
    /// <see cref="WindowChrome.Resizable"/> false.</param>
    /// <param name="x">The x of the band point.</param>
    /// <param name="y">The y of the band point.</param>
    /// <param name="part">The expected hit: 0 the bar, 1 the content area, 2 the close button.</param>
    [Theory]
    [InlineData(false, 250f, 102f, 0)]
    [InlineData(false, 250f, 298f, 1)]
    [InlineData(false, 102f, 110f, 0)]
    [InlineData(false, 102f, 200f, 1)]
    [InlineData(false, 398f, 200f, 1)]
    [InlineData(false, 398f, 110f, 2)]
    [InlineData(false, 102f, 298f, 1)]
    [InlineData(false, 398f, 298f, 1)]
    [InlineData(true, 250f, 102f, 0)]
    [InlineData(true, 250f, 298f, 1)]
    [InlineData(true, 102f, 110f, 0)]
    [InlineData(true, 102f, 200f, 1)]
    [InlineData(true, 398f, 200f, 1)]
    [InlineData(true, 398f, 110f, 2)]
    [InlineData(true, 102f, 298f, 1)]
    [InlineData(true, 398f, 298f, 1)]
    public void AnInactiveWindowPassesItsInnerBands(bool viaDisabled, float x, float y, int part)
    {
        WindowTree tree = new();
        tree.Settle();
        if (viaDisabled)
        {
            tree.Window.States = PseudoStates.Disabled;
        }
        else
        {
            tree.Window.Resizable = false;
        }

        Element expected = part switch
        {
            0 => tree.Window.TitleBar,
            1 => tree.Window.ContentArea,
            _ => tree.Window.CloseButton,
        };
        float2 point = new(x, y);
        Assert.Same(expected, tree.Context.HitTest(point));

        tree.Context.PushEvent(PointerTree.Down(point, PointerButton.Left));
        tree.Context.Update(0f);

        Assert.Equal(new float4(100f, 100f, 300f, 200f), PointerTree.ViewportRect(tree.Window));
        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);
    }

    /// <summary>
    /// With an inactive window, a press on an outer band reaches the element below, and a band point with nothing
    /// below takes nothing. While the window is active, the same point hits the grip.
    /// </summary>
    [Fact]
    public void AnInactiveGripReachesWhatLiesBelow()
    {
        WindowTree tree = new();
        Element under = new() { Name = "under" };
        under.Inline.Position = PositionType.Absolute;
        under.Inline.Left = 380f;
        under.Inline.Top = 150f;
        under.Inline.Width = 26f;
        under.Inline.Height = 100f;
        tree.Root!.Children.Remove(tree.Window);
        tree.Root.Children.Add(under);
        tree.Root.Children.Add(tree.Window);
        tree.Settle();

        float2 bandPoint = new(402f, 200f);
        Assert.Same(GripOf(tree.Window, WindowEdges.Right), tree.Context.HitTest(bandPoint));

        tree.Window.Resizable = false;
        Assert.Same(under, tree.Context.HitTest(bandPoint));
        Assert.Null(tree.Context.HitTest(new float2(408f, 200f)));
        Assert.Null(tree.Context.HitTest(new float2(98f, 200f)));

        tree.Window.States = PseudoStates.Disabled;
        tree.Window.Resizable = true;
        Assert.Same(under, tree.Context.HitTest(bandPoint));
    }

    /// <summary>A hidden window takes nothing: no band point hits, and a press there changes nothing.</summary>
    [Fact]
    public void AHiddenWindowTakesNothing()
    {
        WindowTree tree = new();
        tree.Settle();
        tree.Window.Inline.Display = Display.None;
        tree.Settle();

        foreach (float2 point in new float2[]
        {
            InCorner,
            InOuterBand,
            new(250f, 102f),
            new(250f, 298f),
            new(102f, 200f),
            new(398f, 200f),
            new(250f, 97f),
        })
        {
            Assert.Null(tree.Context.HitTest(point));
        }

        tree.Context.PushEvent(PointerTree.Down(InCorner, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(448f, 338f)));
        tree.Context.Update(0f);

        Assert.Equal(new float2(300f, 200f), tree.Window.Size);
        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);
    }

    /// <summary>
    /// A press on the top band of a window that is not resizable hits the bar and moves the window. The resize
    /// slots stay silent.
    /// </summary>
    [Fact]
    public void ATopBandPressMovesAWindowThatIsNotResizable()
    {
        WindowTree tree = new();
        tree.Settle();
        tree.Window.Resizable = false;
        int moved = 0;
        int resized = 0;
        tree.Window.Moved = _ => moved++;
        tree.Window.Resized = _ => resized++;

        tree.Context.PushEvent(PointerTree.Down(new float2(250f, 102f), PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(280f, 132f)));
        tree.Context.Update(0f);

        Assert.Equal(new float2(130f, 130f), tree.Window.Position);
        Assert.Equal(new float2(300f, 200f), tree.Window.Size);
        Assert.Equal(1, moved);
        Assert.Equal(0, resized);
    }

    /// <summary>
    /// A set to <see cref="WindowChrome.Resizable"/> false, a disable, and a hide during a drag each end the drag.
    /// The window keeps the last size, and no further move resizes it.
    /// </summary>
    /// <param name="way">0 sets <see cref="WindowChrome.Resizable"/> false, 1 disables, and 2 hides the window.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void AChangeDuringADragEndsTheDragAndKeepsTheLastSize(int way)
    {
        WindowTree tree = new();
        tree.Settle();
        int resized = 0;
        tree.Window.Resized = _ => resized++;

        tree.Context.PushEvent(PointerTree.Down(InCorner, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(418f, 318f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(320f, 220f), tree.Window.Size);
        Assert.Equal(1, resized);

        switch (way)
        {
            case 0:
                tree.Window.Resizable = false;
                break;
            case 1:
                tree.Window.States = PseudoStates.Disabled;
                break;
            default:
                tree.Window.Inline.Display = Display.None;
                break;
        }

        // The shown rule reads the style of the last update, so a hide needs one pass. The other two changes work
        // at once, and the extra update changes nothing for them.
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Move(new float2(448f, 348f)));
        tree.Context.Update(0f);

        Assert.Equal(new float2(320f, 220f), tree.Window.Size);
        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);
        Assert.Equal(1, resized);
    }

    /// <summary>
    /// With the pointer on the grip, a return to the active state inside the same gesture starts from a fresh
    /// anchor: the first move after the return stores the anchor and resizes nothing.
    /// </summary>
    [Fact]
    public void AReturnOnTheGripStartsFromAFreshAnchor()
    {
        WindowTree tree = new();
        tree.Settle();
        int resized = 0;
        tree.Window.Resized = _ => resized++;

        tree.Context.PushEvent(PointerTree.Down(InCorner, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(418f, 318f)));
        tree.Context.Update(0f);

        tree.Window.Resizable = false;
        tree.Context.PushEvent(PointerTree.Move(new float2(424f, 324f)));
        tree.Context.Update(0f);

        tree.Window.Resizable = true;
        tree.Context.PushEvent(PointerTree.Move(new float2(430f, 330f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(320f, 220f), tree.Window.Size);

        tree.Context.PushEvent(PointerTree.Move(new float2(440f, 340f)));
        tree.Context.Update(0f);

        // From a stale anchor the size would be 342 x 242. From the fresh anchor at (430, 330) it is 330 x 230.
        Assert.Equal(new float2(330f, 230f), tree.Window.Size);
        Assert.Equal(2, resized);
    }

    /// <summary>
    /// With the pointer off the grip, the capture query of the first move after a disable clears the anchor, so a
    /// re-enable inside the same gesture starts the next drag from a fresh anchor too.
    /// </summary>
    [Fact]
    public void AReturnOffTheGripStartsFromAFreshAnchor()
    {
        WindowTree tree = new();
        tree.Settle();
        int resized = 0;
        tree.Window.Resized = _ => resized++;

        tree.Context.PushEvent(PointerTree.Down(InCorner, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(418f, 318f)));
        tree.Context.Update(0f);

        tree.Window.States = PseudoStates.Disabled;
        tree.Context.PushEvent(PointerTree.Move(new float2(600f, 500f)));
        tree.Context.Update(0f);

        tree.Window.States = PseudoStates.None;
        tree.Context.PushEvent(PointerTree.Move(new float2(430f, 330f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(320f, 220f), tree.Window.Size);

        tree.Context.PushEvent(PointerTree.Move(new float2(440f, 340f)));
        tree.Context.Update(0f);

        Assert.Equal(new float2(330f, 230f), tree.Window.Size);
        Assert.Equal(2, resized);
    }

    /// <summary>
    /// A release clears the anchor (CR-2). After a corner drag and a release, code moves the window to (200, 200)
    /// at 200 x 100. A capture handler on the window then stops the next press on the grip, and no move runs before
    /// it. The first move finds no anchor, so it stores a fresh one and resizes nothing. The next move resizes from
    /// the fresh start, so the window never jumps back to the anchor of the old gesture.
    /// </summary>
    [Fact]
    public void AReleaseClearsTheAnchorForAStoppedPress()
    {
        WindowTree tree = new();
        tree.Settle();
        int resized = 0;
        int moved = 0;
        tree.Window.Resized = _ => resized++;
        tree.Window.Moved = _ => moved++;

        // Gesture one: drag the bottom-right corner, then release it. The anchor is (398, 298) and the start rect
        // is (100, 100, 300, 200).
        tree.Context.PushEvent(PointerTree.Down(InCorner, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(418f, 318f)));
        tree.Context.Update(0f);
        tree.Context.PushEvent(PointerTree.Up(new float2(418f, 318f), PointerButton.Left));
        tree.Context.Update(0f);
        Assert.Equal(new float2(320f, 220f), tree.Window.Size);
        Assert.Equal(1, resized);

        // Code moves and shrinks the window. The corner grip now covers the same viewport point (398, 298).
        tree.Window.Position = new float2(200f, 200f);
        tree.Window.Inline.Width = 200f;
        tree.Window.Inline.Height = 100f;
        tree.Settle();

        // Gesture two: the capture handler stops the press, so the grip stores no anchor at the press. The press
        // target is still the grip, so the grip still captures the moves.
        tree.Window.OnPointerDownCapture += (ref PointerEvent e) => e.Header.StopPropagation();
        tree.Context.PushEvent(PointerTree.Down(InCorner, PointerButton.Left));
        tree.Context.Update(0f);

        // The first move must not read the old anchor. It stores a fresh anchor and changes nothing. From the old
        // anchor it would resize the window to 301 x 201 at (100, 100).
        tree.Context.PushEvent(PointerTree.Move(new float2(399f, 299f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(200f, 200f), tree.Window.Position);
        Assert.Equal(new float2(200f, 100f), tree.Window.Size);

        // The next move resizes from the fresh start. From the old anchor the size would be 311 x 211 at (100, 100).
        tree.Context.PushEvent(PointerTree.Move(new float2(409f, 309f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(200f, 200f), tree.Window.Position);
        Assert.Equal(new float2(210f, 110f), tree.Window.Size);
        Assert.Equal(2, resized);
        Assert.Equal(0, moved);
    }

    /// <summary>Gives the grip of a window for one edge or one corner.</summary>
    /// <param name="window">The window.</param>
    /// <param name="edges">The edges of the grip.</param>
    /// <returns>The grip.</returns>
    internal static WindowResizeGrip GripOf(WindowChrome window, WindowEdges edges)
    {
        return Assert.Single(window.Grips, grip => grip.Edges == edges);
    }

    /// <summary>Checks the edges and the rect of each grip against the eight rows of the grip table.</summary>
    private static void AssertTable(WindowChrome window, float w, float h)
    {
        (WindowEdges Edges, float4 Rect)[] table =
        {
            (WindowEdges.Top, new float4(-4f, -4f, w + 8f, 8f)),
            (WindowEdges.Bottom, new float4(-4f, h - 4f, w + 8f, 8f)),
            (WindowEdges.Left, new float4(-4f, -4f, 8f, h + 8f)),
            (WindowEdges.Right, new float4(w - 4f, -4f, 8f, h + 8f)),
            (WindowEdges.Left | WindowEdges.Top, new float4(-4f, -4f, 16f, 16f)),
            (WindowEdges.Right | WindowEdges.Top, new float4(w - 12f, -4f, 16f, 16f)),
            (WindowEdges.Left | WindowEdges.Bottom, new float4(-4f, h - 12f, 16f, 16f)),
            (WindowEdges.Right | WindowEdges.Bottom, new float4(w - 12f, h - 12f, 16f, 16f)),
        };

        for (int i = 0; i < table.Length; i++)
        {
            Assert.Equal(table[i].Edges, window.Grips[i].Edges);
            Assert.Equal(table[i].Rect, window.Grips[i].Layout.Rect);
        }
    }

    /// <summary>Draws the scene, and counts the rects with the fill or the border color of the sheet.</summary>
    private static int CountSheetFills(WindowTree tree)
    {
        RecordingRenderer renderer = new();
        tree.Context.Draw(renderer);
        int count = 0;
        foreach (DrawCall call in renderer.Calls)
        {
            if (call.Kind == DrawCallKind.Rect
                && (call.Color.Equals(SheetFill) || (call.BorderWidth > 0f && call.BorderColor.Equals(SheetFill))))
            {
                count++;
            }
        }

        return count;
    }
}
