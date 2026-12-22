using System;
using Brutal.Numerics;
using BrutalUi.Core;
using BrutalUi.Core.Tests;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The twenty-sixth allocation gate: the window cycle on the shared <see cref="WindowScene"/> allocates 0 bytes after
/// warm-up. One step closes and opens a window, toggles a window two times, invokes the toggle command of a third
/// window two times, raises a window by a press, swaps the layout by a mode change and back, raises two more windows,
/// and draws. A third test reads the tree and the report count, and proves that the measured body does real work.
/// </summary>
/// <remarks>
/// <para>
/// The scene is a <see cref="WindowScene"/> built with the knob of the fixture: window <c>b</c> holds the mode list
/// <c>play</c>, and <c>a</c> and <c>c</c> hold no list. The start state is the mode <c>play</c> with all three
/// windows open, in the stack and the layer order <c>a</c>, <c>b</c>, <c>c</c>. One counting handler sits on
/// <see cref="WindowManager.OpenChanged"/>, added once before the measure. The step ends in the start order, so
/// every step does the same work.
/// </para>
/// <para>
/// The rule of the measured body, as in <c>ModeDiffAllocationTests</c>: it holds no lambda, no string literal, no
/// boxed value, no new array, and no <c>Assert</c>. Each window name, the two mode names, the command name, and the
/// three press points stand in static fields, so each one builds one time. The body sums the child count of the
/// layer after each update, so a step that does nothing cannot keep the fixed sum.
/// </para>
/// <para>
/// Reports per step: 6. The close and the open of <c>a</c> give 2, the two toggles of <c>b</c> give 2, and the two
/// command invokes of <c>c</c> give 2. A raise gives no report, and the hide and the show of the mode step give no
/// report. Each press point sits on the title bar of its window at the fixture rects, outside the other windows.
/// </para>
/// </remarks>
public sealed class WindowManagerAllocationTests
{
    /// <summary>The count of measured steps in the 0-byte test.</summary>
    private const int Iterations = 100;

    /// <summary>The count of steps that warm up the tree, the lists, the event ring, and the JIT before a measure.</summary>
    private const int WarmUpRounds = 2;

    /// <summary>The work of one step: the five layer child counts after an update, 3, 3, 2, 3, and 3.</summary>
    private const int StepWork = 14;

    /// <summary>The name of window <c>a</c>. The field builds it one time, so the step holds no literal.</summary>
    private static readonly byte[] s_nameA = "a"u8.ToArray();

    /// <summary>The name of window <c>b</c>.</summary>
    private static readonly byte[] s_nameB = "b"u8.ToArray();

    /// <summary>The name of window <c>c</c>.</summary>
    private static readonly byte[] s_nameC = "c"u8.ToArray();

    /// <summary>The name of the mode <c>play</c>.</summary>
    private static readonly byte[] s_modePlay = "play"u8.ToArray();

    /// <summary>The name of the mode <c>map</c>.</summary>
    private static readonly byte[] s_modeMap = "map"u8.ToArray();

    /// <summary>The name of the toggle command of window <c>c</c>. The field builds it one time, never in the step.</summary>
    private static readonly byte[] s_toggleC = "window.toggle.c"u8.ToArray();

    /// <summary>A point on the title bar of <c>a</c>, outside <c>b</c>.</summary>
    private static readonly float2 s_barA = new(200f, 60f);

    /// <summary>A point on the title bar of <c>b</c>, outside <c>a</c> and <c>c</c>.</summary>
    private static readonly float2 s_barB = new(300f, 110f);

    /// <summary>A point on the title bar of <c>c</c>, outside <c>b</c>.</summary>
    private static readonly float2 s_barC = new(400f, 160f);

    /// <summary>The counting handler of <see cref="WindowManager.OpenChanged"/>. The scene adds it one time.</summary>
    private sealed class Reporter
    {
        /// <summary>The count of reports.</summary>
        public int Calls;

        /// <summary>Adds one to the count. The handler reads no name, so each report allocates nothing.</summary>
        /// <param name="windows">The manager that reports.</param>
        /// <param name="name">The UTF-8 name of the window. The handler reads nothing from it.</param>
        /// <param name="isOpen"><see langword="true"/> for an open, <see langword="false"/> for a close.</param>
        public void Handle(WindowManager windows, ReadOnlySpan<byte> name, bool isOpen)
        {
            Calls++;
        }
    }

    /// <summary>The scene of the gate: the fixture, the counter, the renderer, the layer, the chromes, and the step reads.</summary>
    private sealed class Scene
    {
        /// <summary>The shared fixture scene, built with window <c>b</c> in the list <c>play</c>.</summary>
        public WindowScene Fixture = null!;

        /// <summary>The counting report handler.</summary>
        public Reporter Reports = null!;

        /// <summary>The renderer of the draw call.</summary>
        public RecordingRenderer Renderer = null!;

        /// <summary>The window layer: the one parent of the shown chromes.</summary>
        public Element Layer = null!;

        /// <summary>The chrome of window <c>a</c>.</summary>
        public WindowChrome ChromeA = null!;

        /// <summary>The chrome of window <c>b</c>.</summary>
        public WindowChrome ChromeB = null!;

        /// <summary>The chrome of window <c>c</c>.</summary>
        public WindowChrome ChromeC = null!;

        /// <summary>The layer order after the press on <c>a</c>: one digit per child, <c>a</c> is 1, <c>b</c> is 2, <c>c</c> is 3.</summary>
        public int OrderA;

        /// <summary>The layer order after the two last presses.</summary>
        public int OrderEnd;

        /// <summary>The count of shown windows in <c>map</c>.</summary>
        public int ShownMap;

        /// <summary>The count of shown windows in <c>play</c>.</summary>
        public int ShownPlay;

        /// <summary><see langword="true"/> when the mode <c>map</c> shows window <c>b</c>.</summary>
        public bool BInMap;

        /// <summary><see langword="true"/> when the mode <c>play</c> shows window <c>b</c>.</summary>
        public bool BInPlay;
    }

    /// <summary>
    /// Builds the scene: the fixture with the listed window <c>b</c>, the counting handler, the mode <c>play</c>, and
    /// the three open windows in the order <c>a</c>, <c>b</c>, <c>c</c>. The build reads the layer and the chromes
    /// after one settle, then runs one step, so each list, the event ring, the diff, and the JIT are warm.
    /// </summary>
    /// <returns>The scene, ready for warm-up and a measure.</returns>
    private static Scene BuildScene()
    {
        Scene scene = new()
        {
            Fixture = new WindowScene(bInPlay: true),
            Reports = new Reporter(),
            Renderer = new RecordingRenderer(),
        };
        scene.Fixture.Windows.OpenChanged += scene.Reports.Handle;
        scene.Fixture.Ui.SetMode(s_modePlay);
        scene.Fixture.Windows.Open(s_nameA);
        scene.Fixture.Windows.Open(s_nameB);
        scene.Fixture.Windows.Open(s_nameC);
        scene.Fixture.Settle();
        scene.ChromeA = scene.Fixture.Windows.GetChrome(s_nameA);
        scene.ChromeB = scene.Fixture.Windows.GetChrome(s_nameB);
        scene.ChromeC = scene.Fixture.Windows.GetChrome(s_nameC);
        scene.Layer = scene.ChromeA.Parent
            ?? throw new InvalidOperationException("The window a is not in the layer.");
        Step(scene);
        return scene;
    }

    /// <summary>
    /// The measured body of the gate: close and open of <c>a</c>, two toggles of <c>b</c>, two invokes of the toggle
    /// command of <c>c</c>, one update, one press and release on the bar of <c>a</c> and one update, the swap to
    /// <c>map</c> and one update, the return to <c>play</c> and one update, one press and release on the bar of
    /// <c>b</c> and then on the bar of <c>c</c> with one update, and one draw. After each update the body adds the
    /// child count of the layer: 3, 3, 2, 3, and 3. The step records the layer order after the first press and after
    /// the last two presses, and the shown counts and the state of <c>b</c> in each mode. The step ends in the start
    /// order. The body holds no lambda, no string literal, no boxed value, no new array, and no <c>Assert</c>.
    /// </summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The count of the work that the step did: 14 for one full step.</returns>
    private static int Step(Scene scene)
    {
        scene.Fixture.Windows.Close(s_nameA);
        scene.Fixture.Windows.Open(s_nameA);
        scene.Fixture.Windows.Toggle(s_nameB);
        scene.Fixture.Windows.Toggle(s_nameB);
        scene.Fixture.Commands.Invoke(s_toggleC);
        scene.Fixture.Commands.Invoke(s_toggleC);

        int sum = 0;
        scene.Fixture.Settle();
        sum += scene.Layer.Children.Count;

        scene.Fixture.Push(UiEventType.PointerDown, s_barA);
        scene.Fixture.Push(UiEventType.PointerUp, s_barA);
        scene.Fixture.Settle();
        scene.OrderA = LayerCode(scene);
        sum += scene.Layer.Children.Count;

        scene.Fixture.Ui.SetMode(s_modeMap);
        scene.Fixture.Settle();
        scene.ShownMap = scene.Layer.Children.Count;
        scene.BInMap = scene.Fixture.Windows.IsShown(s_nameB);
        sum += scene.ShownMap;

        scene.Fixture.Ui.SetMode(s_modePlay);
        scene.Fixture.Settle();
        scene.ShownPlay = scene.Layer.Children.Count;
        scene.BInPlay = scene.Fixture.Windows.IsShown(s_nameB);
        sum += scene.ShownPlay;

        scene.Fixture.Push(UiEventType.PointerDown, s_barB);
        scene.Fixture.Push(UiEventType.PointerUp, s_barB);
        scene.Fixture.Push(UiEventType.PointerDown, s_barC);
        scene.Fixture.Push(UiEventType.PointerUp, s_barC);
        scene.Fixture.Settle();
        scene.OrderEnd = LayerCode(scene);
        sum += scene.Layer.Children.Count;

        scene.Fixture.Context.Draw(scene.Renderer);
        return sum;
    }

    /// <summary>Codes the order of the layer children: one digit per child, window <c>a</c> is 1, <c>b</c> is 2, <c>c</c> is 3.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The code, the front window last. The layer holds three or two children, so the code is 123, 231, 312, or a two-digit value.</returns>
    private static int LayerCode(Scene scene)
    {
        int code = 0;
        ElementList children = scene.Layer.Children;
        for (int i = 0; i < children.Count; i++)
        {
            Element child = children[i];
            int digit = ReferenceEquals(child, scene.ChromeC) ? 3 : ReferenceEquals(child, scene.ChromeB) ? 2 : 1;
            code = code * 10 + digit;
        }

        return code;
    }

    /// <summary>Runs the step a number of times and adds the results.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="count">The count of runs.</param>
    /// <returns>The sum of the counts.</returns>
    private static int RunSteps(Scene scene, int count)
    {
        int sum = 0;
        for (int i = 0; i < count; i++)
        {
            sum += Step(scene);
        }

        return sum;
    }

    /// <summary>
    /// The 0-byte rule of the window cycle: the close and the open, the two toggles, the two command invokes, the
    /// three raises, the mode step with the layout swap, the stale-state clears, and the draw allocate 0 bytes after
    /// warm-up. The sum of the layer child counts is fixed, so an empty body cannot pass.
    /// </summary>
    [Fact]
    public void TheWindowCycleAllocatesNothingAfterWarmUp()
    {
        Scene scene = BuildScene();

        int warm = RunSteps(scene, WarmUpRounds);

        AllocationGate.ReleaseAllocationContext();
        long before = GC.GetAllocatedBytesForCurrentThread();
        int sum = RunSteps(scene, Iterations);
        long after = GC.GetAllocatedBytesForCurrentThread();

        Assert.Equal(0L, after - before);

        // The body does real work: each step adds the five layer child counts 3, 3, 2, 3, and 3.
        Assert.Equal(WarmUpRounds * StepWork, warm);
        Assert.Equal(Iterations * StepWork, sum);
    }

    /// <summary>
    /// The real-work check: one step gives 6 reports, ends in the start order, raises <c>a</c> to the front at the
    /// first press, hides <c>b</c> alone in <c>map</c>, and shows all three windows again in <c>play</c>. The last two
    /// presses leave the order <c>a</c>, <c>b</c>, <c>c</c>: without the raise of <c>b</c> the code would read 213.
    /// Each content panel factory stands at one call over the whole scene, so the keep rule holds. An empty step body
    /// cannot satisfy this test.
    /// </summary>
    [Fact]
    public void TheMeasuredBodyDoesRealWork()
    {
        Scene scene = BuildScene();

        // The three opens of the build and the six reports of its one step.
        Assert.Equal(9, scene.Reports.Calls);

        int step = Step(scene);

        Assert.Equal(StepWork, step);
        Assert.Equal(15, scene.Reports.Calls);
        Assert.Equal(231, scene.OrderA);
        Assert.Equal(123, scene.OrderEnd);
        Assert.Equal(2, scene.ShownMap);
        Assert.False(scene.BInMap);
        Assert.Equal(3, scene.ShownPlay);
        Assert.True(scene.BInPlay);
        Assert.Equal("abc", scene.Fixture.LayerNames());
        Assert.Equal(1, scene.Fixture.A.Calls);
        Assert.Equal(1, scene.Fixture.B.Calls);
        Assert.Equal(1, scene.Fixture.C.Calls);
    }
}
