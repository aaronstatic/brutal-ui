using System;
using Brutal.Numerics;
using BrutalUi.Core;
using BrutalUi.Core.Tests;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The twenty-eighth allocation gate: the stacked modal window cycle on the shared <see cref="WindowScene"/> allocates
/// 0 bytes after warm-up. One step focuses the panel button, opens the modal <c>m</c>, opens the modal <c>n</c>, moves
/// the focus two Tabs and clicks the blocker, swaps the mode to <c>map</c> and back, raises <c>m</c>, closes <c>n</c>,
/// closes <c>m</c>, and draws. A second test reads the saved-focus moves and the reports, and proves that the measured
/// body does real work.
/// </summary>
/// <remarks>
/// <para>
/// The scene is a <see cref="WindowScene"/> in the mode <c>play</c> with <c>a</c> open, the modal <c>m</c> at
/// (300, 200) with no mode list, and the modal <c>n</c> at (350, 250) with the list <c>play</c>. One counting handler
/// sits on <see cref="WindowManager.OpenChanged"/>, added once before the measure. The step ends in the start state,
/// so every step does the same work.
/// </para>
/// <para>
/// The layer child counts after the seven updates are 3, 4, 4, 3, 4, 3, and 1, so the sum of one step is 22. The
/// counts carry the blocker: <c>a, blocker, m</c>, then <c>a, m, blocker, n</c>. In <c>map</c> the mode step hides
/// <c>n</c>, and a raise of <c>m</c> over <c>n</c> and the close of <c>n</c> share one update.
/// </para>
/// <para>
/// The rule of the measured body, as in <code>WindowManagerAllocationTests</code>: it holds no lambda, no string
/// literal, no boxed value, no new array, and no <c>Assert</c>. The window names, the mode names, the mode list of
/// <c>n</c>, the click point, and the Tab code stand in static fields. The body sums the child count of the layer
/// after each update, so a step that does nothing cannot keep the fixed sum.
/// </para>
/// <para>
/// Reports per step: 4. The two opens and the two closes report; the raises, the Tab keys, the blocker click, and the
/// mode steps report nothing. The body records the focus owner after the Tab keys (<c>n</c>'s close button), the
/// <see cref="WindowManager.HasModal"/> value in <c>map</c> and at the end, and it ends with the panel button in
/// focus, so the saved-focus moves of the two dialogs run under the counter.
/// </para>
/// </remarks>
public sealed class ModalWindowAllocationTests
{
    /// <summary>The count of measured steps in the 0-byte test.</summary>
    private const int Iterations = 100;

    /// <summary>The count of steps that warm up the tree, the lists, the event ring, and the JIT before a measure.</summary>
    private const int WarmUpRounds = 2;

    /// <summary>The work of one step: the seven layer child counts after an update, 3, 4, 4, 3, 4, 3, and 1.</summary>
    private const int StepWork = 22;

    /// <summary>The GLFW key code of the Tab key.</summary>
    private const int TabKey = 258;

    /// <summary>The name of window <c>a</c>. The field builds it one time, so the step holds no literal.</summary>
    private static readonly byte[] s_nameA = "a"u8.ToArray();

    /// <summary>The name of the modal window <c>m</c>.</summary>
    private static readonly byte[] s_nameM = "m"u8.ToArray();

    /// <summary>The name of the modal window <c>n</c>.</summary>
    private static readonly byte[] s_nameN = "n"u8.ToArray();

    /// <summary>The name of the mode <c>play</c>.</summary>
    private static readonly byte[] s_modePlay = "play"u8.ToArray();

    /// <summary>The name of the mode <c>map</c>.</summary>
    private static readonly byte[] s_modeMap = "map"u8.ToArray();

    /// <summary>The mode list of <c>n</c>. The field builds it one time, at register.</summary>
    private static readonly WindowMode[] s_listPlay = [new WindowMode("play"u8)];

    /// <summary>A point with no window: the blocker covers it while a modal window shows.</summary>
    private static readonly float2 s_emptyPoint = new(600f, 500f);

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
        /// <summary>The shared fixture scene, in the mode <c>play</c> with <c>a</c> open.</summary>
        public WindowScene Fixture = null!;

        /// <summary>The counting report handler.</summary>
        public Reporter Reports = null!;

        /// <summary>The renderer of the draw call.</summary>
        public RecordingRenderer Renderer = null!;

        /// <summary>The content factory of the modal window <c>m</c>.</summary>
        public ContentFactory FactoryM = null!;

        /// <summary>The content factory of the modal window <c>n</c>.</summary>
        public ContentFactory FactoryN = null!;

        /// <summary>The window layer: the one parent of the shown chromes.</summary>
        public Element Layer = null!;

        /// <summary>The chrome of the modal window <c>n</c>.</summary>
        public WindowChrome ChromeN = null!;

        /// <summary>The focus owner after the two Tab keys and the blocker click of one step.</summary>
        public Element? OwnerAfterTabs;

        /// <summary><see langword="true"/> when the modal <c>m</c> blocks while the mode <c>map</c> hides <c>n</c>.</summary>
        public bool HasModalMap;

        /// <summary><see langword="true"/> when a modal window blocks at the end of one step.</summary>
        public bool HasModalEnd;
    }

    /// <summary>
    /// Builds the scene: the fixture, the mode <c>play</c>, the open window <c>a</c>, and the modal windows <c>m</c>
    /// and <c>n</c>. The build reads the layer and the chromes, then runs one step, so the factories, each list, the
    /// event ring, the mode diff, and the JIT are warm.
    /// </summary>
    /// <returns>The scene, ready for warm-up and a measure.</returns>
    private static Scene BuildScene()
    {
        Scene scene = new()
        {
            Fixture = new WindowScene(),
            Reports = new Reporter(),
            Renderer = new RecordingRenderer(),
        };
        scene.Fixture.Windows.OpenChanged += scene.Reports.Handle;
        scene.Fixture.Ui.SetMode(s_modePlay);
        scene.Fixture.Windows.Open(s_nameA);
        scene.Fixture.Settle();
        scene.FactoryM = scene.Fixture.AddModal(s_nameM, "m.panel"u8, new float2(300f, 200f));
        scene.FactoryN = scene.Fixture.AddModal(s_nameN, "n.panel"u8, new float2(350f, 250f), s_listPlay);
        scene.ChromeN = scene.Fixture.Windows.GetChrome(s_nameN);
        scene.Layer = scene.Fixture.Windows.GetChrome(s_nameA).Parent
            ?? throw new InvalidOperationException("The window a is not in the layer.");
        Step(scene);
        return scene;
    }

    /// <summary>
    /// The measured body of the gate: <c>SetFocus(PlayButton)</c>, open <c>m</c> and update, open <c>n</c> and
    /// update, two Tab keys and a click at (600, 500) and update, the swap to <c>map</c> and update, the return to
    /// <c>play</c> and update, a raise of <c>m</c>, a close of <c>n</c> and update, a close of <c>m</c>, an update,
    /// and a draw. After each update the body adds the child count of the layer: 3, 4, 4, 3, 4, 3, and 1. The step
    /// records the owner after the Tab keys and <see cref="WindowManager.HasModal"/> in <c>map</c> and at the end.
    /// The step ends in the start state. The body holds no lambda, no string literal, no boxed value, no new array,
    /// and no <c>Assert</c>.
    /// </summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The count of the work that the step did: 22 for one full step.</returns>
    private static int Step(Scene scene)
    {
        UiContext context = scene.Fixture.Context;
        context.SetFocus(scene.Fixture.PlayButton);

        scene.Fixture.Windows.Open(s_nameM);
        scene.Fixture.Settle();
        int sum = scene.Layer.Children.Count;

        scene.Fixture.Windows.Open(s_nameN);
        scene.Fixture.Settle();
        sum += scene.Layer.Children.Count;

        PushTab(scene);
        PushTab(scene);
        scene.Fixture.Push(UiEventType.PointerDown, s_emptyPoint);
        scene.Fixture.Push(UiEventType.PointerUp, s_emptyPoint);
        scene.Fixture.Settle();
        scene.OwnerAfterTabs = context.FocusedElement;
        sum += scene.Layer.Children.Count;

        scene.Fixture.Ui.SetMode(s_modeMap);
        scene.Fixture.Settle();
        scene.HasModalMap = scene.Fixture.Windows.HasModal;
        sum += scene.Layer.Children.Count;

        scene.Fixture.Ui.SetMode(s_modePlay);
        scene.Fixture.Settle();
        sum += scene.Layer.Children.Count;

        scene.Fixture.Windows.Open(s_nameM);
        scene.Fixture.Windows.Close(s_nameN);
        scene.Fixture.Settle();
        sum += scene.Layer.Children.Count;

        scene.Fixture.Windows.Close(s_nameM);
        scene.Fixture.Settle();
        scene.HasModalEnd = scene.Fixture.Windows.HasModal;
        sum += scene.Layer.Children.Count;

        context.Draw(scene.Renderer);
        return sum;
    }

    /// <summary>Pushes one Tab down and up with no target and runs no update.</summary>
    /// <param name="scene">The scene.</param>
    private static void PushTab(Scene scene)
    {
        KeyEvent down = new()
        {
            Header = new UiEventHeader(UiEventType.KeyDown, 0d, null),
            Key = TabKey,
            Modifiers = UiModifiers.None,
        };
        scene.Fixture.Context.PushEvent(in down);
        KeyEvent up = new()
        {
            Header = new UiEventHeader(UiEventType.KeyUp, 0d, null),
            Key = TabKey,
            Modifiers = UiModifiers.None,
        };
        scene.Fixture.Context.PushEvent(in up);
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
    /// The 0-byte rule of the stacked modal cycle: the two opens, the two saved-focus returns, the Tab moves, the
    /// blocker click, the mode hide and return of <c>n</c>, the raise, the two closes, and the draw allocate 0 bytes
    /// after warm-up. The sum of the layer child counts is fixed, so an empty body cannot pass.
    /// </summary>
    [Fact]
    public void TheModalWindowCycleAllocatesNothingAfterWarmUp()
    {
        Scene scene = BuildScene();

        int warm = RunSteps(scene, WarmUpRounds);

        AllocationGate.ReleaseAllocationContext();
        long before = GC.GetAllocatedBytesForCurrentThread();
        int sum = RunSteps(scene, Iterations);
        long after = GC.GetAllocatedBytesForCurrentThread();

        Assert.Equal(0L, after - before);

        // The body does real work: each step adds the seven layer child counts 3, 4, 4, 3, 4, 3, and 1.
        Assert.Equal(WarmUpRounds * StepWork, warm);
        Assert.Equal(Iterations * StepWork, sum);
    }

    /// <summary>
    /// The real-work check: one step gives 4 reports, ends in the start state, and leaves the panel button in focus.
    /// The two Tab keys move <c>n</c> to its close button, and the click on the blocker keeps it there. The mode
    /// <c>map</c> hides <c>n</c> while <c>m</c> still blocks. Each content panel factory stands at one call over the
    /// whole scene, so the keep rule holds. An empty step body cannot satisfy this test.
    /// </summary>
    [Fact]
    public void TheMeasuredBodyDoesRealWork()
    {
        Scene scene = BuildScene();

        // The open of a in the build and the four reports of its one step.
        Assert.Equal(5, scene.Reports.Calls);

        int step = Step(scene);

        Assert.Equal(StepWork, step);
        Assert.Equal(9, scene.Reports.Calls);
        Assert.Same(scene.ChromeN.CloseButton, scene.OwnerAfterTabs);
        Assert.True(scene.HasModalMap);
        Assert.False(scene.HasModalEnd);
        Assert.Same(scene.Fixture.PlayButton, scene.Fixture.Context.FocusedElement);
        Assert.Equal(1, scene.Fixture.A.Calls);
        Assert.Equal(1, scene.FactoryM.Calls);
        Assert.Equal(1, scene.FactoryN.Calls);
    }
}
