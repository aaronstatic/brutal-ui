using System;
using Brutal.Numerics;
using Xunit;

namespace BrutalUi.Core.Tests;

/// <summary>
/// The allocation gate of the window resize (the twenty-fifth gate). After warm-up, a resize from two corners, a stop at
/// the minimum, <c>Update</c>, and <c>Draw</c> on a tree of 10 windows must allocate 0 bytes.
/// </summary>
/// <remarks>
/// <para>
/// The scene follows <see cref="WindowAllocationTests"/>: a root that fills the viewport of 800 x 600, and 10
/// <see cref="WindowChrome"/> elements of 300 x 200 at (100, 100) with one label as content. A sheet gives each window a
/// fill and a minimum of 120 x 60. The last window is on top. It takes the input.
/// </para>
/// <para>
/// Each step sets the position and the size of the top window through <see cref="WindowChrome.Position"/> and
/// <see cref="WindowChrome.Size"/> and runs <c>Update</c>, so each step starts from the same state. The step then
/// pushes 8 events and drains them one time. A press on the top-left corner and three moves resize the window: to
/// a place inside, past the minimum, and back to a place inside. After the release, a press and a move on the
/// bottom-right corner resize it again. The first drag keeps the bottom-right corner at (400, 300), so the second
/// press hits its grip in the same drain. After the release a move hovers that grip, the step reads
/// <see cref="UiContext.CursorShape"/>, and a move at (NaN, NaN) leaves the window. The step ends with <c>Update</c>
/// and <c>Draw</c>.
/// </para>
/// <para>
/// The gate calls <see cref="AllocationGate.ReleaseAllocationContext"/> right before the measure. The measured body
/// creates no lambda, no string, no boxed value, and no Assert. The <see cref="WindowChrome.Moved"/> handler only
/// writes two fields of the scene, and the <see cref="WindowChrome.Resized"/> handler only adds to a field. The
/// test adds no warm-up round to hide an allocation.
/// </para>
/// </remarks>
public sealed class WindowResizeAllocationTests
{
    private const int Iterations = 100;
    private const int WarmUpRounds = 2;
    private const int WindowCount = 10;

    private static readonly float2 Viewport = new(800f, 600f);
    private static readonly float2 OverTopLeft = new(102f, 102f);
    private static readonly float2 OverBottomRight = new(398f, 298f);
    private static readonly float2 PastTheMinimum = new(5000f, 5000f);

    private static readonly Rgba8 White = new(255, 255, 255, 255);
    private static readonly Rgba8 WindowFill = new(32, 32, 32, 255);

    /// <summary>The tree and the values that the measured body uses. The test builds all of it before the measure.</summary>
    private sealed class Scene
    {
        public required UiContext Context { get; init; }

        public required RecordingRenderer Renderer { get; init; }

        public required WindowChrome[] Windows { get; init; }

        /// <summary>Gets the top window. It takes the input.</summary>
        public WindowChrome Top => Windows[WindowCount - 1];

        public required PointerEvent PressTopLeft;
        public required PointerEvent MoveInside;
        public required PointerEvent MovePast;
        public required PointerEvent MoveBack;
        public required PointerEvent ReleaseTopLeft;
        public required PointerEvent PressBottomRight;
        public required PointerEvent MoveBottomRight;
        public required PointerEvent ReleaseBottomRight;
        public required PointerEvent HoverGrip;
        public required PointerEvent Leave;

        /// <summary>The sum of the <see cref="UiContext.CursorShape"/> reads of the steps. It keeps the compiler from removing the read.</summary>
        public int CursorSum;

        /// <summary>The number of walks of the last step. It keeps the compiler from removing the drain.</summary>
        public int LastWalks;

        /// <summary>The number of <see cref="WindowChrome.Moved"/> calls on the top window.</summary>
        public int MovedCalls;

        /// <summary>The number of <see cref="WindowChrome.Resized"/> calls on the top window.</summary>
        public int ResizedCalls;

        /// <summary>The smallest size that a <see cref="WindowChrome.Moved"/> call read. It proves the stop.</summary>
        public float2 SmallestSize = new(float.PositiveInfinity, float.PositiveInfinity);
    }

    private static Scene BuildScene()
    {
        RecordingRenderer renderer = new();
        UiContext context = new(new UiContext.CreateInfo { Measurer = renderer })
        {
            ViewportSize = Viewport,
        };

        context.AddSheet(new StyleSheet.Builder()
            .Add(
                Selector.For(new CompoundSelector { Type = ElementType.Intern("WindowChrome") }),
                new StyleProperties { BackgroundColor = WindowFill, MinWidth = 120, MinHeight = 60 })
            .Build());

        Element root = new() { Name = "root" };
        root.Inline.Color = White;
        root.IsPickable = false;
        context.AddRoot(root);

        WindowChrome[] windows = new WindowChrome[WindowCount];
        for (int i = 0; i < windows.Length; i++)
        {
            WindowChrome window = new(new WindowChrome.CreateInfo
            {
                Title = "Bag",
                Position = WindowTree.StartPosition,
            });
            window.Inline.Width = 300;
            window.Inline.Height = 200;
            window.TitleBar.Inline.Height = 24;
            window.TitleLabel.Inline.FlexGrow = 1;
            window.CloseButton.Inline.Width = 24;
            window.CloseButton.Inline.Height = 24;
            window.ContentArea.Inline.FlexGrow = 1;
            window.Content = new Label(new Label.CreateInfo { Text = "Content" });
            root.Children.Add(window);
            windows[i] = window;
        }

        context.Update(0f);

        float2 bottomRightEnd = OverBottomRight + new float2(50f, 40f);
        float2 back = OverTopLeft + new float2(-20f, -10f);
        Scene scene = new Scene
        {
            Context = context,
            Renderer = renderer,
            Windows = windows,
            PressTopLeft = PointerTree.Down(OverTopLeft, PointerButton.Left),
            MoveInside = PointerTree.Move(OverTopLeft + new float2(-50f, -60f)),
            MovePast = PointerTree.Move(PastTheMinimum),
            MoveBack = PointerTree.Move(back),
            ReleaseTopLeft = PointerTree.Up(back, PointerButton.Left),
            PressBottomRight = PointerTree.Down(OverBottomRight, PointerButton.Left),
            MoveBottomRight = PointerTree.Move(bottomRightEnd),
            ReleaseBottomRight = PointerTree.Up(bottomRightEnd, PointerButton.Left),
            HoverGrip = PointerTree.Move(OverBottomRight),
            Leave = PointerTree.Move(new float2(float.NaN, float.NaN)),
        };

        // The report delegates run inside the measured body. The test builds them here, before the measure.
        scene.Top.Moved = window =>
        {
            float2 size = window.AppliedSize();
            scene.MovedCalls++;
            scene.SmallestSize = new float2(
                MathF.Min(scene.SmallestSize.X, size.X),
                MathF.Min(scene.SmallestSize.Y, size.Y));
        };
        scene.Top.Resized = _ => scene.ResizedCalls++;
        return scene;
    }

    /// <summary>
    /// The measured body. It uses no lambda, no boxing, no string, and no Assert.
    /// </summary>
    private static void ResizeStep(Scene scene)
    {
        UiContext context = scene.Context;

        // Each step starts from the same rect, so each press hits its grip. The Size property writes the inline
        // pixel values, so the step also passes the size setter.
        scene.Top.Position = WindowTree.StartPosition;
        scene.Top.Size = new float2(300f, 200f);
        context.Update(0.016f);

        context.PushEvent(in scene.PressTopLeft);
        context.PushEvent(in scene.MoveInside);
        context.PushEvent(in scene.MovePast);
        context.PushEvent(in scene.MoveBack);
        context.PushEvent(in scene.ReleaseTopLeft);

        context.PushEvent(in scene.PressBottomRight);
        context.PushEvent(in scene.MoveBottomRight);
        context.PushEvent(in scene.ReleaseBottomRight);
        context.PushEvent(in scene.HoverGrip);
        scene.LastWalks = context.DrainEvents();

        // The cursor read sits inside the measured body, after the drain and before the leave. The hit is the
        // bottom-right grip of the stale layout, so the read gives its shape.
        scene.CursorSum += (int)context.CursorShape;

        context.PushEvent(in scene.Leave);
        context.DrainEvents();

        context.Update(0.016f);
        context.Draw(scene.Renderer);
    }

    private static void RunSteps(Scene scene, int steps)
    {
        for (int i = 0; i < steps; i++)
        {
            ResizeStep(scene);
        }
    }

    /// <summary>
    /// A resize allocates nothing after warm-up: two presses, four moves with a stop at the minimum, two releases, a
    /// hover, a <see cref="UiContext.CursorShape"/> read, a leave, the drain, <c>Update</c>, and <c>Draw</c>.
    /// </summary>
    [Fact]
    public void TheResizeAllocatesNothing()
    {
        Scene scene = BuildScene();
        RunSteps(scene, WarmUpRounds);

        AllocationGate.ReleaseAllocationContext();
        long before = GC.GetAllocatedBytesForCurrentThread();
        RunSteps(scene, Iterations);
        long after = GC.GetAllocatedBytesForCurrentThread();

        Assert.Equal(0L, after - before);
    }

    /// <summary>
    /// The measured body does real work. The top-left drag ends at (80, 90) with the size 320 x 210, and the bottom-right
    /// drag then gives 370 x 250. The way there stops at the minimum of 120 x 60. The other windows do not change. The
    /// hover of the step reads the shape of the bottom-right grip, and the leave clears it. The draw shows the fill of
    /// each window.
    /// </summary>
    [Fact]
    public void TheMeasuredBodyDoesRealWork()
    {
        Scene scene = BuildScene();
        Assert.Same(
            WindowGripTests.GripOf(scene.Top, WindowEdges.Left | WindowEdges.Top),
            scene.Context.HitTest(OverTopLeft));
        Assert.Same(
            WindowGripTests.GripOf(scene.Top, WindowEdges.Right | WindowEdges.Bottom),
            scene.Context.HitTest(OverBottomRight));

        // Two steps, so the second one proves that a step starts from the same state.
        RunSteps(scene, 2);

        Assert.True(scene.LastWalks > 0);
        Assert.Equal(new float2(80f, 90f), scene.Top.Position);
        Assert.Equal(new float2(370f, 250f), scene.Top.AppliedSize());
        Assert.Equal(new float4(80f, 90f, 370f, 250f), scene.Top.Layout.Rect);
        Assert.Equal(new float2(120f, 60f), scene.SmallestSize);
        Assert.Equal(new float4(100f, 100f, 300f, 200f), scene.Windows[0].Layout.Rect);

        // Each step gives three Moved calls, one for each move of the top-left corner. The other corner gives none.
        Assert.Equal(2 * 3, scene.MovedCalls);

        // Each step gives four Resized calls: the three size changes of the top-left corner and the one of the
        // bottom-right corner.
        Assert.Equal(2 * 4, scene.ResizedCalls);

        // Each step hovers the bottom-right grip after the release and reads its shape once: ResizeNwse.
        Assert.Equal(2 * (int)UiCursorShape.ResizeNwse, scene.CursorSum);

        int fills = 0;
        foreach (DrawCall call in scene.Renderer.Calls)
        {
            fills += call.Kind == DrawCallKind.Rect && call.Color.Equals(WindowFill) ? 1 : 0;
        }

        Assert.Equal(WindowCount, fills);
    }
}
