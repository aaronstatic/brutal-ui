using System;
using Brutal.GlfwApi;
using Brutal.Numerics;
using BrutalUi.Core;
using BrutalUi.Core.Tests;
using Xunit;
using GlfwApi = Brutal.GlfwApi.Glfw;

namespace BrutalUi.Glfw.Tests;

/// <summary>
/// The cursor part of the adapter: the shape map, the fallback chain, <see cref="GlfwUiInput.ApplyCursor"/>, and the
/// dispose rule. The class runs in the collection of <see cref="GlfwUiInputAllocationTests"/>, so its GLFW start
/// and stop never overlap another GLFW test.
/// </summary>
/// <remarks>
/// <para>
/// The tests with no window use the internal test seam of the adapter. The seam tracks the applied shape and makes
/// no GLFW call. The scene is a root of 800 x 600 with one <see cref="MarkedElement"/> child of 100 x 100 at (0, 0).
/// The child reports one shape from <see cref="UiContext.CursorShape"/>, so a hover and a leave drive the adapter
/// with no window part.
/// </para>
/// <para>
/// The test with a hidden window follows <see cref="GlfwUiInputAllocationTests.TheRealHandlersAllocateNothing"/>. It
/// applies each shape once, which counts as warm-up (Decision 10), then measures one full round of the shapes at 0
/// bytes. It skips with the reason when <c>Glfw.Init</c> or the window creation fails. Under <c>xvfb-run -a</c> the
/// two diagonal shapes are missing, so the run there exercises the fallback chain to <see cref="GlfwStandardCursor.ResizeAll"/>.
/// </para>
/// </remarks>
[Collection(GlfwUiInputAllocationTests.CollectionName)]
public sealed class GlfwUiInputCursorTests
{
    private const int Changes = 100;

    private static readonly float2 OverMark = new(50f, 50f);
    private static readonly float2 LeavePosition = new(float.NaN, float.NaN);

    /// <summary>
    /// An element that reports a settable cursor shape. It stands for a resize grip in the adapter tests, because the
    /// adapter needs a context that holds an element with a non-default shape.
    /// </summary>
    private sealed class MarkedElement : Element
    {
        /// <summary>The shape that the element reports.</summary>
        internal UiCursorShape Shape;

        internal override UiCursorShape CursorShape => Shape;
    }

    /// <summary>The context, the marked child, and the adapter of one test.</summary>
    private sealed class Scene
    {
        public required UiContext Context { get; init; }

        public required MarkedElement Mark { get; init; }

        public required GlfwUiInput Input { get; init; }
    }

    /// <summary>Builds the seam scene: a root of 800 x 600 with one marked child at (0, 0), and no window.</summary>
    private static Scene BuildScene()
    {
        UiContext context = new(new UiContext.CreateInfo { Measurer = new RecordingRenderer() })
        {
            ViewportSize = new float2(800f, 600f),
        };

        Element root = new() { Name = "root" };
        root.Inline.Width = 800f;
        root.Inline.Height = 600f;
        root.IsPickable = false;

        MarkedElement mark = new() { Name = "mark" };
        mark.Inline.Width = 100f;
        mark.Inline.Height = 100f;
        root.Children.Add(mark);
        context.AddRoot(root);

        // Lay the tree out once, so the first hover hits the marked child. Before the first layout each rect is 0
        // and no event hits an element.
        context.Update(0f);

        return new Scene { Context = context, Mark = mark, Input = new GlfwUiInput(context) };
    }

    /// <summary>Moves the pointer onto the marked child, so the hit holds the shape source.</summary>
    private static void Hover(Scene scene)
    {
        scene.Context.PushEvent(PointerTree.Move(OverMark));
        scene.Context.Update(0f);
    }

    /// <summary>Moves the pointer off the tree with a NaN position, so the hit clears.</summary>
    private static void Leave(Scene scene)
    {
        scene.Context.PushEvent(PointerTree.Move(LeavePosition));
        scene.Context.Update(0f);
    }

    /// <summary>
    /// The four resize shapes map to the four GLFW standard shapes, and the default maps to the arrow.
    /// </summary>
    [Fact]
    public void TheMapCoversTheFourShapes()
    {
        Assert.Equal(GlfwStandardCursor.ResizeEw, GlfwUiInput.StandardCursor(UiCursorShape.ResizeEw));
        Assert.Equal(GlfwStandardCursor.ResizeNs, GlfwUiInput.StandardCursor(UiCursorShape.ResizeNs));
        Assert.Equal(GlfwStandardCursor.ResizeNwse, GlfwUiInput.StandardCursor(UiCursorShape.ResizeNwse));
        Assert.Equal(GlfwStandardCursor.ResizeNesw, GlfwUiInput.StandardCursor(UiCursorShape.ResizeNesw));
        Assert.Equal(GlfwStandardCursor.Arrow, GlfwUiInput.StandardCursor(UiCursorShape.Default));
    }

    /// <summary>
    /// The fallback chain gives <see cref="GlfwStandardCursor.ResizeAll"/> for each shape except
    /// <see cref="GlfwStandardCursor.ResizeAll"/>, and ends there (A8).
    /// </summary>
    [Fact]
    public void TheFallbackChainEndsAtResizeAll()
    {
        GlfwStandardCursor[] before =
        [
            GlfwStandardCursor.ResizeEw,
            GlfwStandardCursor.ResizeNs,
            GlfwStandardCursor.ResizeNwse,
            GlfwStandardCursor.ResizeNesw,
            GlfwStandardCursor.Arrow,
        ];

        foreach (GlfwStandardCursor missing in before)
        {
            Assert.True(GlfwUiInput.TryGetFallback(missing, out GlfwStandardCursor next));
            Assert.Equal(GlfwStandardCursor.ResizeAll, next);
        }

        Assert.False(GlfwUiInput.TryGetFallback(GlfwStandardCursor.ResizeAll, out _));
    }

    /// <summary>
    /// With no window: a hover applies the shape, a second call keeps it, and a leave applies the default again. The
    /// seam makes no GLFW call and creates no cursor.
    /// </summary>
    [Fact]
    public void TheAppliedShapeFollowsHoverAndLeave()
    {
        Scene scene = BuildScene();
        Assert.Equal(UiCursorShape.Default, scene.Input.AppliedCursorShape);

        Hover(scene);
        scene.Mark.Shape = UiCursorShape.ResizeNwse;
        scene.Input.ApplyCursor();
        Assert.Equal(UiCursorShape.ResizeNwse, scene.Input.AppliedCursorShape);

        scene.Input.ApplyCursor();
        Assert.Equal(UiCursorShape.ResizeNwse, scene.Input.AppliedCursorShape);

        Leave(scene);
        scene.Input.ApplyCursor();
        Assert.Equal(UiCursorShape.Default, scene.Input.AppliedCursorShape);
    }

    /// <summary>
    /// After <see cref="GlfwUiInput.Dispose"/> the adapter changes nothing: a new shape on the context does not move
    /// the applied shape.
    /// </summary>
    [Fact]
    public void DisposeStopsTheCursorTracking()
    {
        Scene scene = BuildScene();
        Hover(scene);
        scene.Mark.Shape = UiCursorShape.ResizeEw;
        scene.Input.ApplyCursor();
        Assert.Equal(UiCursorShape.ResizeEw, scene.Input.AppliedCursorShape);

        scene.Input.Dispose();

        scene.Mark.Shape = UiCursorShape.ResizeNs;
        scene.Input.ApplyCursor();
        Assert.Equal(UiCursorShape.ResizeEw, scene.Input.AppliedCursorShape);
    }

    /// <summary>
    /// With no window: 100 hover and leave changes through <see cref="GlfwUiInput.ApplyCursor"/> allocate 0 bytes
    /// after warm-up.
    /// </summary>
    [Fact]
    public void TheCursorChangesAllocateNothing()
    {
        Scene scene = BuildScene();
        scene.Mark.Shape = UiCursorShape.ResizeNesw;

        // Warm up the hover path and the ring, then measure the changes.
        for (int i = 0; i < 2; i++)
        {
            Toggle(scene, 10);
        }

        AllocationGate.ReleaseAllocationContext();
        long before = GC.GetAllocatedBytesForCurrentThread();
        Toggle(scene, Changes);
        long after = GC.GetAllocatedBytesForCurrentThread();

        Assert.Equal(0L, after - before);
        Assert.Equal(UiCursorShape.Default, scene.Input.AppliedCursorShape);
    }

    /// <summary>
    /// The measured body: each step hovers, applies, leaves, and applies again. The applied shape follows the hover,
    /// so the body does real work.
    /// </summary>
    /// <param name="scene">The scene.</param>
    /// <param name="count">The number of steps.</param>
    private static void Toggle(Scene scene, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Hover(scene);
            scene.Input.ApplyCursor();
            Leave(scene);
            scene.Input.ApplyCursor();
        }
    }

    /// <summary>
    /// With a hidden window: applying each shape and the default throws nothing, and a second round of the five
    /// shapes allocates 0 bytes after the warm-up round. The test disposes the adapter before the window. It skips
    /// with the reason when the machine has no display. Under <c>xvfb-run -a</c> the diagonal shapes are missing, so
    /// this test runs the fallback.
    /// </summary>
    [Fact]
    public void TheRealWindowAppliesTheShapesAtZeroBytes()
    {
        UiContext context = new(new UiContext.CreateInfo { Measurer = new RecordingRenderer() })
        {
            ViewportSize = new float2(800f, 600f),
        };

        GlfwWindow? window = null;
        GlfwUiInput? input = null;
        MarkedElement? mark = null;
        try
        {
            if (!GlfwApi.Init())
            {
                GlfwErrorCode code = GlfwApi.GetError(out string? description);
                Assert.Skip($"GLFW init failed: {code} ({description}). The machine has no display.");
            }

            GlfwApi.DefaultWindowHints();
            GlfwApi.WindowHint(GlfwWindowHint.ClientApi, GlfwApi.Constants.GLFW_NO_API);
            GlfwApi.WindowHint(GlfwWindowHint.Visible, GlfwApi.Constants.GLFW_FALSE);
            try
            {
                window = GlfwApi.CreateWindow(new GlfwWindow.CreateInfo
                {
                    Title = "GlfwUiInputCursorTests",
                    Size = new int2(320, 240),
                });
            }
            catch (InvalidOperationException exception)
            {
                Assert.Skip($"GLFW could not create a hidden window: {exception.Message}");
            }

            Element root = new() { Name = "root" };
            root.Inline.Width = 800f;
            root.Inline.Height = 600f;
            root.IsPickable = false;

            mark = new MarkedElement { Name = "mark" };
            mark.Inline.Width = 100f;
            mark.Inline.Height = 100f;
            root.Children.Add(mark);
            context.AddRoot(root);

            input = new GlfwUiInput(new GlfwUiInput.CreateInfo { Window = window, Context = context });

            context.Update(0f);
            context.PushEvent(PointerTree.Move(OverMark));
            context.Update(0f);

            // The warm-up round: the first request of each shape creates its cursor (Decision 10). A missing shape
            // throws nothing and falls back.
            ApplyShapes(mark, input);

            // The measured round: each slot already holds its cursor, and each change calls SetCursor only.
            mark.Shape = UiCursorShape.Default;
            input.ApplyCursor();
            AllocationGate.ReleaseAllocationContext();
            long before = GC.GetAllocatedBytesForCurrentThread();
            ApplyShapes(mark, input);
            long after = GC.GetAllocatedBytesForCurrentThread();

            Assert.Equal(0L, after - before);
            Assert.Equal(UiCursorShape.ResizeNesw, input.AppliedCursorShape);
        }
        finally
        {
            input?.Dispose();
            window?.Dispose();
            GlfwApi.Terminate();
        }
    }

    /// <summary>
    /// Applies the default and the four resize shapes in order, with one <see cref="GlfwUiInput.ApplyCursor"/> call
    /// per shape. The body holds no Assert, because the measured round calls it.
    /// </summary>
    private static void ApplyShapes(MarkedElement mark, GlfwUiInput input)
    {
        mark.Shape = UiCursorShape.Default;
        input.ApplyCursor();
        mark.Shape = UiCursorShape.ResizeEw;
        input.ApplyCursor();
        mark.Shape = UiCursorShape.ResizeNs;
        input.ApplyCursor();
        mark.Shape = UiCursorShape.ResizeNwse;
        input.ApplyCursor();
        mark.Shape = UiCursorShape.ResizeNesw;
        input.ApplyCursor();
    }
}
