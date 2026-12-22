using System;
using Brutal.Numerics;
using Xunit;

namespace BrutalUi.Core.Tests;

/// <summary>
/// The allocation gate of the window (the twenty-fourth gate). After warm-up, <c>Update</c> and <c>Draw</c> on a tree of
/// 10 windows, a drag past an edge, and a clamp by a new viewport size must allocate 0 bytes.
/// </summary>
/// <remarks>
/// <para>
/// The scene is a root with an auto size, so it follows the viewport, and 10 <see cref="WindowChrome"/> elements. Each
/// window is 300 x 200 with a bar of 24 and a close button of 24 x 24, as in <see cref="WindowTree"/>. Each window holds
/// one label as content. A sheet styles the window and three parts, with a state rule for the bar. The last window is on
/// top. It takes the input.
/// </para>
/// <para>
/// Each step of the input test sets the position of the top window to (100, 100) and the viewport to 800 x 600, and runs
/// <c>Update</c>, so each step starts from the same state. The step then pushes 6 events: a press on the close button, a
/// release on it, a press on the bar, a move inside the viewport, a move past the bottom-right corner, and a release. It
/// drains them, sets the viewport to 400 x 300, and runs <c>Update</c> and <c>Draw</c>. Thus each step holds a close
/// click, a drag, a clamp of the drag, a shrink, and a growth. The top window holds one <see cref="WindowChrome.Moved"/>
/// handler and one <see cref="WindowChrome.CloseRequested"/> handler, both set before the measure, so each step calls
/// them.
/// </para>
/// <para>
/// Each gate calls <see cref="AllocationGate.ReleaseAllocationContext"/> right before the measure. The measured bodies
/// create no lambda, no string, no boxed value, and no Assert. The handler bodies only add to a field of the scene. The
/// test adds no warm-up round to hide an allocation.
/// </para>
/// </remarks>
public sealed class WindowAllocationTests
{
    private const int Iterations = 100;
    private const int WarmUpRounds = 2;
    private const int WindowCount = 10;

    private static readonly float2 LargeViewport = new(800f, 600f);
    private static readonly float2 SmallViewport = new(400f, 300f);
    private static readonly float2 PastTheCorner = new(5000f, 5000f);

    private static readonly Rgba8 White = new(255, 255, 255, 255);
    private static readonly Rgba8 WindowFill = new(32, 32, 32, 255);
    private static readonly Rgba8 BarFill = new(48, 96, 192, 255);
    private static readonly Rgba8 ActiveFill = new(200, 64, 64, 255);
    private static readonly Rgba8 CloseFill = new(96, 96, 96, 255);

    /// <summary>The tree and the values that the measured body uses. The test builds all of it before the measure.</summary>
    private sealed class Scene
    {
        public required UiContext Context { get; init; }

        public required RecordingRenderer Renderer { get; init; }

        public required WindowChrome[] Windows { get; init; }

        /// <summary>Gets the top window. It takes the input.</summary>
        public WindowChrome Top => Windows[WindowCount - 1];

        public required PointerEvent PressClose;
        public required PointerEvent ReleaseClose;
        public required PointerEvent PressBar;
        public required PointerEvent MoveInside;
        public required PointerEvent MovePast;
        public required PointerEvent ReleasePast;

        /// <summary>The number of walks of the last step. It keeps the compiler from removing the drain.</summary>
        public int LastWalks;

        /// <summary>The number of <see cref="WindowChrome.Moved"/> calls on the top window.</summary>
        public int MovedCalls;

        /// <summary>The number of <see cref="WindowChrome.CloseRequested"/> calls on the top window.</summary>
        public int CloseCalls;
    }

    private static Scene BuildScene()
    {
        RecordingRenderer renderer = new();
        UiContext context = new(new UiContext.CreateInfo { Measurer = renderer })
        {
            ViewportSize = LargeViewport,
        };

        ClassId barClass = ClassName.Intern("window-title-bar");
        StyleSheet sheet = new StyleSheet.Builder()
            .Add(
                Selector.For(new CompoundSelector { Type = ElementType.Intern("WindowChrome") }),
                new StyleProperties { BackgroundColor = WindowFill })
            .Add(
                Selector.For(new CompoundSelector { Class = barClass }),
                new StyleProperties { BackgroundColor = BarFill })
            .Add(
                Selector.For(new CompoundSelector { Class = barClass, States = PseudoStates.Active }),
                new StyleProperties { BackgroundColor = ActiveFill })
            .Add(
                Selector.For(new CompoundSelector { Class = ClassName.Intern("window-close") }),
                new StyleProperties { BackgroundColor = CloseFill })
            .Build();
        context.AddSheet(sheet);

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

        Scene scene = new Scene
        {
            Context = context,
            Renderer = renderer,
            Windows = windows,
            PressClose = PointerTree.Down(WindowTree.OverClose, PointerButton.Left),
            ReleaseClose = PointerTree.Up(WindowTree.OverClose, PointerButton.Left),
            PressBar = PointerTree.Down(WindowTree.OverBar, PointerButton.Left),
            MoveInside = PointerTree.Move(WindowTree.MoveTo),
            MovePast = PointerTree.Move(PastTheCorner),
            ReleasePast = PointerTree.Up(PastTheCorner, PointerButton.Left),
        };

        // The two report delegates run inside the measured body. The test builds them here, before the measure.
        scene.Top.Moved = _ => scene.MovedCalls++;
        scene.Top.CloseRequested = _ => scene.CloseCalls++;
        return scene;
    }

    /// <summary>The measured body of the first test. It uses no lambda, no boxing, no string, and no Assert.</summary>
    private static void RunFrames(Scene scene, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            scene.Context.Update(0.016f);
            scene.Context.Draw(scene.Renderer);
        }
    }

    /// <summary>The measured body of the second test. It uses no lambda, no boxing, no string, and no Assert.</summary>
    private static void InputStep(Scene scene)
    {
        UiContext context = scene.Context;

        // Each step starts from the same place in the large viewport, so the press hits the bar in each step.
        scene.Top.Position = WindowTree.StartPosition;
        context.ViewportSize = LargeViewport;
        context.Update(0.016f);

        // The close click: the press hits the button, and the release calls the report delegate.
        context.PushEvent(in scene.PressClose);
        context.PushEvent(in scene.ReleaseClose);

        context.PushEvent(in scene.PressBar);
        context.PushEvent(in scene.MoveInside);
        context.PushEvent(in scene.MovePast);
        context.PushEvent(in scene.ReleasePast);
        scene.LastWalks = context.DrainEvents();

        context.ViewportSize = SmallViewport;
        context.Update(0.016f);
        context.Draw(scene.Renderer);
    }

    private static void RunInputSteps(Scene scene, int steps)
    {
        for (int i = 0; i < steps; i++)
        {
            InputStep(scene);
        }
    }

    /// <summary><c>Update</c> and <c>Draw</c> on a tree of windows allocate nothing after warm-up.</summary>
    [Fact]
    public void UpdateAndDrawAllocateNothingWithWindows()
    {
        Scene scene = BuildScene();
        RunFrames(scene, WarmUpRounds);

        AllocationGate.ReleaseAllocationContext();
        long before = GC.GetAllocatedBytesForCurrentThread();
        RunFrames(scene, Iterations);
        long after = GC.GetAllocatedBytesForCurrentThread();

        Assert.Equal(0L, after - before);
    }

    /// <summary>
    /// A drag and a clamp allocate nothing after warm-up: a press on the bar, a move inside, a move past the edge, a
    /// release, the drain, two viewport sizes, <c>Update</c>, and <c>Draw</c>.
    /// </summary>
    [Fact]
    public void TheDragAndTheClampAllocateNothing()
    {
        Scene scene = BuildScene();
        RunInputSteps(scene, WarmUpRounds);

        AllocationGate.ReleaseAllocationContext();
        long before = GC.GetAllocatedBytesForCurrentThread();
        RunInputSteps(scene, Iterations);
        long after = GC.GetAllocatedBytesForCurrentThread();

        Assert.Equal(0L, after - before);
    }

    /// <summary>
    /// The measured body does real work. One step drags the top window to the corner (752, 576) of the range of the
    /// large viewport. The small viewport then shows it at (352, 276). The other windows do not move. The draw shows the
    /// fill of each window.
    /// </summary>
    [Fact]
    public void TheMeasuredBodyDoesRealWork()
    {
        Scene scene = BuildScene();
        Assert.Same(scene.Top.TitleBar, scene.Context.HitTest(WindowTree.OverBar));

        // Two steps, so the second one proves that a step starts from the same state.
        RunInputSteps(scene, 2);

        Assert.True(scene.LastWalks > 0);
        Assert.Equal(new float2(752f, 576f), scene.Top.Position);
        Assert.Equal(new float2(352f, 276f), scene.Top.AppliedPosition());
        Assert.Equal(new float4(352f, 276f, 300f, 200f), scene.Top.Layout.Rect);
        Assert.Equal(WindowTree.StartPosition, scene.Windows[0].Position);
        Assert.Equal(new float4(100f, 100f, 300f, 200f), scene.Windows[0].Layout.Rect);

        // Each step gives two Moved calls (the inside move and the clamped move) and one close report.
        Assert.Equal(2 * 2, scene.MovedCalls);
        Assert.Equal(2, scene.CloseCalls);

        int fills = 0;
        foreach (DrawCall call in scene.Renderer.Calls)
        {
            fills += call.Kind == DrawCallKind.Rect && call.Color.Equals(WindowFill) ? 1 : 0;
        }

        Assert.Equal(WindowCount, fills);
    }
}
