using System;
using System.Text;
using Brutal.Numerics;
using BrutalUi.Core;
using BrutalUi.Core.Tests;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The twenty-seventh allocation gate: the state cycle on the shared <see cref="WindowScene"/> allocates 0 bytes
/// after warm-up. One step sets a position and a size, checks the changed flag, writes the text, resets one
/// window, resets all windows, writes again, and runs one update and one draw. The sum of one step is 317: the
/// changed flags of the set and the reset give 1 and 1, the first write gives 160 bytes, and the second write
/// gives 155 bytes. A second test reads both texts and the counts, and proves that the measured body does real
/// work.
/// </summary>
/// <remarks>
/// <para>
/// The start state is the mode <c>play</c> with all three windows open. The step ends with <see cref="WindowManager.ResetAllPlacements"/>
/// and a write, so every step does the same work and starts the next step at the defaults with a fresh compare
/// state. The rule of the measured body, as in <see cref="WindowManagerAllocationTests"/>: it holds no lambda, no
/// string literal, no boxed value, no new array, and no <c>Assert</c>. Each window name, the mode name, the two
/// set values, and the two 512-byte buffers stand in fields, so each one builds one time. The step copies the
/// first text into a standing array, so <see cref="TheMeasuredBodyDoesRealWork"/> reads the two texts of one step.
/// </para>
/// <para>
/// The byte counts: the first text names <c>a</c> at (80.5, 90.25) with its size, <c>b</c> at its default, and
/// <c>c</c> with the size (250, 200): 10 + 52 + 49 + 49 = 160 bytes. The second text holds the three default
/// places and sizes: 10 + 47 + 49 + 49 = 155 bytes. Each line carries its size fields, because each fixture
/// window is resizable and holds its inline pixel size from <see cref="WindowDefinition"/>.
/// </para>
/// </remarks>
public sealed class WindowStateAllocationTests
{
    /// <summary>The count of measured steps in the 0-byte test.</summary>
    private const int Iterations = 100;

    /// <summary>The count of steps that warm up the tree, the buffers, the number format, and the JIT before a measure.</summary>
    private const int WarmUpRounds = 2;

    /// <summary>The work of one step: the byte counts 160 and 155, plus the two changed flags of the sets and the reset.</summary>
    private const int StepWork = 317;

    /// <summary>The first text of one step, after the two sets.</summary>
    private const string TextAfterSets =
        "version=1\n" +
        "window=a;x=80.5;y=90.25;width=200;height=150;open=1\n" +
        "window=b;x=150;y=100;width=200;height=150;open=1\n" +
        "window=c;x=250;y=150;width=250;height=200;open=1\n";

    /// <summary>The second text of one step, after the two resets.</summary>
    private const string TextAfterResets =
        "version=1\n" +
        "window=a;x=50;y=50;width=200;height=150;open=1\n" +
        "window=b;x=150;y=100;width=200;height=150;open=1\n" +
        "window=c;x=250;y=150;width=200;height=150;open=1\n";

    /// <summary>The name of window <c>a</c>. The field builds it one time, so the step holds no literal.</summary>
    private static readonly byte[] s_nameA = "a"u8.ToArray();

    /// <summary>The name of window <c>b</c>.</summary>
    private static readonly byte[] s_nameB = "b"u8.ToArray();

    /// <summary>The name of window <c>c</c>.</summary>
    private static readonly byte[] s_nameC = "c"u8.ToArray();

    /// <summary>The name of the mode <c>play</c>.</summary>
    private static readonly byte[] s_modePlay = "play"u8.ToArray();

    /// <summary>The position the step writes into window <c>a</c>.</summary>
    private static readonly float2 s_placeA = new(80.5f, 90.25f);

    /// <summary>The size the step writes into window <c>c</c>.</summary>
    private static readonly float2 s_sizeC = new(250f, 200f);

    /// <summary>The scene of the gate: the fixture, the renderer, the two chromes, the two buffers, and the step reads.</summary>
    private sealed class Scene
    {
        /// <summary>The shared fixture scene, with all three windows open in the mode <c>play</c>.</summary>
        public WindowScene Fixture = null!;

        /// <summary>The renderer of the draw call.</summary>
        public RecordingRenderer Renderer = null!;

        /// <summary>The chrome of window <c>a</c>.</summary>
        public WindowChrome ChromeA = null!;

        /// <summary>The chrome of window <c>c</c>.</summary>
        public WindowChrome ChromeC = null!;

        /// <summary>The buffer the two writes use. It stands in a field, so the step allocates nothing.</summary>
        public readonly byte[] Buffer = new byte[512];

        /// <summary>The standing copy of the first text of the last step, so the real-work test can read it.</summary>
        public readonly byte[] FirstText = new byte[512];

        /// <summary>The byte count of the first write of the last step.</summary>
        public int FirstCount;

        /// <summary>The byte count of the second write of the last step.</summary>
        public int SecondCount;

        /// <summary>The changed flag after the two sets of the last step.</summary>
        public bool CheckAfterSets;

        /// <summary>The changed flag after the first write of the last step.</summary>
        public bool CheckAfterWrite;

        /// <summary>The changed flag after the single reset of the last step.</summary>
        public bool CheckAfterReset;
    }

    /// <summary>
    /// Builds the scene: the mode <c>play</c> and the three open windows <c>a</c>, <c>b</c>, and <c>c</c>. The build
    /// reads the two chromes after one settle, then runs one step, so the buffers, the number format, the resets,
    /// and the JIT are warm.
    /// </summary>
    /// <returns>The scene, ready for warm-up and a measure.</returns>
    private static Scene BuildScene()
    {
        Scene scene = new()
        {
            Fixture = new WindowScene(),
            Renderer = new RecordingRenderer(),
        };
        scene.Fixture.Ui.SetMode(s_modePlay);
        scene.Fixture.Windows.Open(s_nameA);
        scene.Fixture.Windows.Open(s_nameB);
        scene.Fixture.Windows.Open(s_nameC);
        scene.Fixture.Settle();
        scene.ChromeA = scene.Fixture.Windows.GetChrome(s_nameA);
        scene.ChromeC = scene.Fixture.Windows.GetChrome(s_nameC);
        Step(scene);
        return scene;
    }

    /// <summary>
    /// The measured body of the gate: set <c>a</c> to (80.5, 90.25) and <c>c</c> to the size (250, 200) and add 1
    /// when <see cref="WindowManager.HasStateChanged"/> is <see langword="true"/>; write and add the byte count
    /// 160, then read the flag again, which is <see langword="false"/>; call <see cref="WindowManager.ResetPlacement(ReadOnlySpan{byte})"/>
    /// for <c>a</c> and add 1 when the flag is <see langword="true"/>; call <see cref="WindowManager.ResetAllPlacements"/>,
    /// write, add the byte count 155, and run one update and one draw. The body holds no lambda, no string
    /// literal, no boxed value, no new array, and no <c>Assert</c>.
    /// </summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The count of the work that the step did: 317 for one full step.</returns>
    private static int Step(Scene scene)
    {
        scene.ChromeA.Position = s_placeA;
        scene.ChromeC.Size = s_sizeC;

        int sum = 0;
        scene.CheckAfterSets = scene.Fixture.Windows.HasStateChanged;
        if (scene.CheckAfterSets)
        {
            sum++;
        }

        scene.FirstCount = scene.Fixture.Windows.WriteState(scene.Buffer);
        Buffer.BlockCopy(scene.Buffer, 0, scene.FirstText, 0, scene.FirstCount);
        sum += scene.FirstCount;
        scene.CheckAfterWrite = scene.Fixture.Windows.HasStateChanged;
        if (scene.CheckAfterWrite)
        {
            sum++;
        }

        scene.Fixture.Windows.ResetPlacement(s_nameA);
        scene.CheckAfterReset = scene.Fixture.Windows.HasStateChanged;
        if (scene.CheckAfterReset)
        {
            sum++;
        }

        scene.Fixture.Windows.ResetAllPlacements();
        scene.SecondCount = scene.Fixture.Windows.WriteState(scene.Buffer);
        sum += scene.SecondCount;

        scene.Fixture.Settle();
        scene.Fixture.Context.Draw(scene.Renderer);
        return sum;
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
    /// The 0-byte rule of the state cycle: the two sets, the two changed checks, the two writes, the single reset,
    /// the full reset, the update, and the draw allocate 0 bytes after warm-up. The sum of the byte counts and the
    /// flags is fixed at 317 per step, so an empty body cannot pass.
    /// </summary>
    [Fact]
    public void TheStateCycleAllocatesNothingAfterWarmUp()
    {
        Scene scene = BuildScene();

        int warm = RunSteps(scene, WarmUpRounds);

        AllocationGate.ReleaseAllocationContext();
        long before = GC.GetAllocatedBytesForCurrentThread();
        int sum = RunSteps(scene, Iterations);
        long after = GC.GetAllocatedBytesForCurrentThread();

        Assert.Equal(0L, after - before);

        // The body does real work: each step adds 1 + 160 + 0 + 1 + 155.
        Assert.Equal(WarmUpRounds * StepWork, warm);
        Assert.Equal(Iterations * StepWork, sum);
    }

    /// <summary>
    /// The real-work check: one step gives the two byte counts 160 and 155, the two texts of the brief, and the
    /// three changed flags <see langword="true"/>, <see langword="false"/>, <see langword="true"/>. After the step,
    /// window <c>a</c> stands at its default place and size. An empty step body cannot satisfy this test.
    /// </summary>
    [Fact]
    public void TheMeasuredBodyDoesRealWork()
    {
        Scene scene = BuildScene();

        int step = Step(scene);

        Assert.Equal(StepWork, step);
        Assert.Equal(160, scene.FirstCount);
        Assert.Equal(155, scene.SecondCount);
        Assert.True(scene.CheckAfterSets);
        Assert.False(scene.CheckAfterWrite);
        Assert.True(scene.CheckAfterReset);
        Assert.Equal(TextAfterSets, Encoding.UTF8.GetString(scene.FirstText, 0, scene.FirstCount));
        Assert.Equal(TextAfterResets, Encoding.UTF8.GetString(scene.Buffer, 0, scene.SecondCount));
        Assert.Equal(new float2(50f, 50f), scene.ChromeA.Position);
        Assert.Equal(new float2(200f, 150f), scene.ChromeC.Size);
    }
}
