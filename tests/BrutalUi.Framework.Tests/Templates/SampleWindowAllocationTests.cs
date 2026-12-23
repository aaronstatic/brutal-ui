using System;
using Brutal.Numerics;
using BrutalUi.Core;
using BrutalUi.Core.Tests;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The twenty-ninth allocation gate: the window step on the shared sample scene allocates 0 bytes after warm-up.
/// One step starts in <c>hello.main</c> with <c>hello.size</c> and <c>hello.notes</c> open. The step toggles
/// <c>hello.size</c> closed and open, drags the title bar by 16 pixels, drags the right edge by 32 pixels, clicks
/// in <c>hello.notes</c>, opens the modal <c>hello.dialog</c>, clicks <c>Add</c> under the blocker, closes the
/// dialog, and draws. A second test reads public state and proves that the measured body does real work.
/// </summary>
/// <remarks>
/// <para>
/// The gate loads the real <c>HelloDefinitions.xml</c>, <c>HelloState.xml</c>, and <c>HelloScreen.css</c> through
/// <see cref="SampleMarkupAllocationTests.BuildScene"/>, so both sample gates share one loader. <c>HelloWindow.cs</c>
/// needs GLFW, so the scene twins stand in for the four window content factories. The dialog twin holds a label and
/// a row with two buttons, so the dialog gets a focus owner. The scene opens no window; this gate opens
/// <c>hello.size</c> and <c>hello.notes</c> in its build, so the counts of the twenty-third gate stay.
/// </para>
/// <para>
/// Each row runs one update, and the body adds the child count of the window layer after it. The counts are 1, 2,
/// 2, 2, 2, 4, 4, and 2, so the sum of one step is 19. The counts carry the blocker: after the dialog opens, the
/// layer holds <c>size, notes, blocker, dialog</c>. The sign of the two moves follows the round parity, so the
/// window walks between two places and two sizes and the step ends in the start shape. Row 7 reads the hover of
/// the blocker before its pushes and after its update, so a lost click fails the real-work test.
/// </para>
/// <para>
/// The gate follows <see cref="ModalWindowAllocationTests"/>: 2 warm-up rounds,
/// <see cref="AllocationGate.ReleaseAllocationContext"/>, 100 measured steps, 0 bytes, and the exact sum. The rule
/// of the measured body: it holds no lambda, no string, no new array, and no <c>Assert</c>. The window names, the
/// move distances, and the point fractions stand in static fields.
/// </para>
/// <para>
/// <c>ShowSize</c> stays out of this headless gate, because its sample file needs <c>GlfwKey</c> (Decision 7). The
/// smoke run measures it.
/// </para>
/// </remarks>
public sealed class SampleWindowAllocationTests
{
    /// <summary>The count of measured steps in the 0-byte test.</summary>
    private const int Iterations = 100;

    /// <summary>The count of steps that warm up the trees, the event ring, and the JIT before a measure.</summary>
    private const int WarmUpRounds = 2;

    /// <summary>The work of one step: the eight layer child counts 1, 2, 2, 2, 2, 4, 4, and 2.</summary>
    private const int StepWork = 19;

    /// <summary>The length of one frame, in seconds.</summary>
    private const float FrameTime = 0.016f;

    /// <summary>The move distance of the title bar drag, in pixels.</summary>
    private const float DragDistance = 16f;

    /// <summary>The move distance of the right-edge drag, in pixels.</summary>
    private const float ResizeDistance = 32f;

    /// <summary>The inset of the right-edge press point from the right border, in pixels.</summary>
    private const float EdgeInset = 2f;

    /// <summary>The fraction of the height of the right-edge press point.</summary>
    private const float EdgeHeightFraction = 0.25f;

    /// <summary>The fraction of the width of the <c>hello.notes</c> click point.</summary>
    private const float NotesWidthFraction = 0.75f;

    /// <summary>The fraction of the height of the <c>hello.notes</c> click point.</summary>
    private const float NotesHeightFraction = 0.75f;

    /// <summary>The name of the size window. The field builds it one time, so the step holds no literal.</summary>
    private static readonly byte[] s_nameSize = "hello.size"u8.ToArray();

    /// <summary>The name of the notes window.</summary>
    private static readonly byte[] s_nameNotes = "hello.notes"u8.ToArray();

    /// <summary>The name of the modal dialog window.</summary>
    private static readonly byte[] s_nameDialog = "hello.dialog"u8.ToArray();

    /// <summary>The scene of the gate: the shared scene, its window reads, and the step reads.</summary>
    private sealed class Gate
    {
        /// <summary>The shared sample scene, with <c>hello.size</c> and <c>hello.notes</c> open.</summary>
        public SampleMarkupAllocationTests.Scene Scene = null!;

        /// <summary>The window layer: the one parent of the shown chromes.</summary>
        public Element Layer = null!;

        /// <summary>The element of <c>hello.size</c>.</summary>
        public WindowChrome SizeChrome = null!;

        /// <summary>The element of <c>hello.notes</c>.</summary>
        public WindowChrome NotesChrome = null!;

        /// <summary>The step counter. The body sets the move sign by its parity.</summary>
        public int Round;

        /// <summary>The sign of the two moves of the last step: 1 or -1.</summary>
        public int Sign;

        /// <summary>The count of <c>hello.add</c> calls before row 7 of one step.</summary>
        public int AddsBefore;

        /// <summary>The count of <c>hello.add</c> calls after the update of row 8.</summary>
        public int AddsAfter;

        /// <summary>The place of <c>hello.size</c> before the title bar drag of row 3.</summary>
        public float2 PlaceBefore;

        /// <summary>The place of <c>hello.size</c> after the update of row 3.</summary>
        public float2 PlaceAfter;

        /// <summary>The size of <c>hello.size</c> before the edge drag of row 4.</summary>
        public float2 SizeBefore;

        /// <summary>The size of <c>hello.size</c> after the update of row 4.</summary>
        public float2 SizeAfter;

        /// <summary>The index of <c>hello.notes</c> minus the index of <c>hello.size</c> after the update of row 5.</summary>
        public int StackGapNotes;

        /// <summary><see langword="true"/> when a modal window blocks after the update of row 6.</summary>
        public bool HasModalDialog;

        /// <summary><see langword="true"/> when a modal window blocks after the update of row 8.</summary>
        public bool HasModalEnd;

        /// <summary><see langword="true"/> when the blocker holds <see cref="PseudoStates.Hover"/> before the pushes of row 7.</summary>
        public bool HoverBefore;

        /// <summary><see langword="true"/> when the blocker holds <see cref="PseudoStates.Hover"/> after the update of row 7.</summary>
        public bool HoverAfter;
    }

    /// <summary>
    /// Builds the gate scene: the shared sample scene, the two open windows, and the reads of the layer and the
    /// chromes. The build runs one step, so each factory, the event ring, the drag handlers, and the JIT are warm.
    /// </summary>
    /// <returns>The gate scene, ready for warm-up and a measure.</returns>
    private static Gate BuildGate()
    {
        Gate gate = new() { Scene = SampleMarkupAllocationTests.BuildScene() };
        WindowManager windows = gate.Scene.Windows;
        windows.Open(s_nameSize);
        windows.Open(s_nameNotes);
        gate.SizeChrome = windows.GetChrome(s_nameSize);
        gate.NotesChrome = windows.GetChrome(s_nameNotes);
        gate.Layer = gate.SizeChrome.Parent
            ?? throw new InvalidOperationException("The size window is not in the layer.");
        Step(gate);
        return gate;
    }

    /// <summary>
    /// The measured body of the gate: toggle <c>hello.size</c> closed and update, toggle it open and update, drag
    /// the title bar by 16 pixels and update, drag the right edge by 32 pixels and update, click in
    /// <c>hello.notes</c> and update, toggle <c>hello.dialog</c> open and update, read the hover of the blocker,
    /// click <c>Add</c>, update, and read the hover again, toggle <c>hello.dialog</c> closed, update, and draw.
    /// After each update the body adds the child count of the
    /// layer: 1, 2, 2, 2, 2, 4, 4, and 2. The sign comes from the round parity. The step ends in the start shape.
    /// The body holds no lambda, no string, no new array, and no <c>Assert</c>.
    /// </summary>
    /// <param name="gate">The gate scene.</param>
    /// <returns>The count of the work that the step did: 19 for one full step.</returns>
    private static int Step(Gate gate)
    {
        SampleMarkupAllocationTests.Scene scene = gate.Scene;
        UiContext context = scene.Context;
        WindowManager windows = scene.Windows;

        gate.AddsBefore = scene.Count.Adds;
        gate.Round++;
        gate.Sign = (gate.Round & 1) == 1 ? 1 : -1;
        float sign = gate.Sign;

        // Row 1: toggle hello.size closed. The layer holds notes.
        windows.Toggle(s_nameSize);
        context.Update(FrameTime);
        int sum = gate.Layer.Children.Count;

        // Row 2: toggle hello.size open. The layer holds notes, size.
        windows.Toggle(s_nameSize);
        context.Update(FrameTime);
        sum += gate.Layer.Children.Count;

        // Row 3: a press, a move, and a release on the title bar move the window by 16 pixels on each axis.
        gate.PlaceBefore = gate.SizeChrome.Position;
        float2 bar = ThousandWidgetTree.ViewportCenter(gate.SizeChrome.TitleBar);
        PushDrag(context, bar, new float2(bar.X + DragDistance * sign, bar.Y + DragDistance * sign));
        context.Update(FrameTime);
        gate.PlaceAfter = gate.SizeChrome.Position;
        sum += gate.Layer.Children.Count;

        // Row 4: a drag of the right edge by 32 pixels. The press sits 2 pixels inside the border at a quarter of
        // the height, so it hits the right edge grip only.
        gate.SizeBefore = gate.SizeChrome.Size;
        float4 rect = gate.SizeChrome.Layout.Rect;
        float2 press = new(rect.X + rect.Z - EdgeInset, rect.Y + rect.W * EdgeHeightFraction);
        PushDrag(context, press, new float2(press.X + ResizeDistance * sign, press.Y));
        context.Update(FrameTime);
        gate.SizeAfter = gate.SizeChrome.Size;
        sum += gate.Layer.Children.Count;

        // Row 5: one click in hello.notes at 75 percent of its width and height. The press raises it.
        float4 notes = gate.NotesChrome.Layout.Rect;
        PushClick(context, new float2(notes.X + notes.Z * NotesWidthFraction, notes.Y + notes.W * NotesHeightFraction));
        context.Update(FrameTime);
        gate.StackGapNotes = gate.Layer.Children.IndexOf(gate.NotesChrome) - gate.Layer.Children.IndexOf(gate.SizeChrome);
        sum += gate.Layer.Children.Count;

        // Row 6: toggle hello.dialog open. The layer holds size, notes, the blocker, and the dialog.
        windows.Toggle(s_nameDialog);
        context.Update(FrameTime);
        gate.HasModalDialog = windows.HasModal;
        sum += gate.Layer.Children.Count;

        // Row 7: one click on Add. The blocker is the element right below the dialog. The hover reads prove that the
        // click arrived: the blocker took it, so the command does not run.
        Element blocker = gate.Layer.Children[gate.Layer.Children.Count - 2];
        gate.HoverBefore = (blocker.States & PseudoStates.Hover) != 0;
        context.PushEvent(in scene.Press);
        context.PushEvent(in scene.Release);
        context.Update(FrameTime);
        sum += gate.Layer.Children.Count;
        gate.HoverAfter = (blocker.States & PseudoStates.Hover) != 0;

        // Row 8: toggle hello.dialog closed, then draw. The layer holds size and notes again.
        windows.Toggle(s_nameDialog);
        context.Update(FrameTime);
        gate.HasModalEnd = windows.HasModal;
        gate.AddsAfter = scene.Count.Adds;
        sum += gate.Layer.Children.Count;

        context.Draw(scene.Renderer);
        return sum;
    }

    /// <summary>Runs the step a number of times and adds the results.</summary>
    /// <param name="gate">The gate scene.</param>
    /// <param name="count">The count of runs.</param>
    /// <returns>The sum of the counts.</returns>
    private static int RunSteps(Gate gate, int count)
    {
        int sum = 0;
        for (int i = 0; i < count; i++)
        {
            sum += Step(gate);
        }

        return sum;
    }

    /// <summary>Pushes a left press at one point, a left move to a second point, and a left release there.</summary>
    /// <remarks>The events are structs, so the method allocates nothing.</remarks>
    /// <param name="context">The context that gets the events.</param>
    /// <param name="start">The press point, in viewport pixels.</param>
    /// <param name="end">The move point and the release point, in viewport pixels.</param>
    private static void PushDrag(UiContext context, float2 start, float2 end)
    {
        PointerEvent down = Pointer(UiEventType.PointerDown, start);
        context.PushEvent(in down);
        PointerEvent move = Pointer(UiEventType.PointerMove, end);
        context.PushEvent(in move);
        PointerEvent up = Pointer(UiEventType.PointerUp, end);
        context.PushEvent(in up);
    }

    /// <summary>Pushes a left press and a left release at one point.</summary>
    /// <remarks>The events are structs, so the method allocates nothing.</remarks>
    /// <param name="context">The context that gets the events.</param>
    /// <param name="at">The click point, in viewport pixels.</param>
    private static void PushClick(UiContext context, float2 at)
    {
        PointerEvent down = Pointer(UiEventType.PointerDown, at);
        context.PushEvent(in down);
        PointerEvent up = Pointer(UiEventType.PointerUp, at);
        context.PushEvent(in up);
    }

    /// <summary>Creates a left-button pointer event with no target.</summary>
    /// <param name="type">The pointer event type.</param>
    /// <param name="position">The position in viewport pixels.</param>
    /// <returns>The event.</returns>
    private static PointerEvent Pointer(UiEventType type, float2 position)
    {
        return new PointerEvent
        {
            Header = new UiEventHeader(type, 0d, null),
            Position = position,
            Button = PointerButton.Left,
            Modifiers = UiModifiers.None,
        };
    }

    /// <summary>
    /// The 0-byte rule of the window step: the two toggles of <c>hello.size</c>, the title bar drag, the edge drag,
    /// the raise of <c>hello.notes</c>, the open of the modal <c>hello.dialog</c>, the blocked click on <c>Add</c>,
    /// the close of the dialog, and the draw allocate 0 bytes after warm-up. The sum of the layer child counts is
    /// fixed, so a step that does nothing cannot keep it.
    /// </summary>
    [Fact]
    public void TheWindowStepsAllocateNothingAfterWarmUp()
    {
        Gate gate = BuildGate();

        int warm = RunSteps(gate, WarmUpRounds);

        AllocationGate.ReleaseAllocationContext();
        long before = GC.GetAllocatedBytesForCurrentThread();
        int sum = RunSteps(gate, Iterations);
        long after = GC.GetAllocatedBytesForCurrentThread();

        Assert.Equal(0L, after - before);

        // The body does real work: each step adds the eight layer child counts 1, 2, 2, 2, 2, 4, 4, and 2.
        Assert.Equal(WarmUpRounds * StepWork, warm);
        Assert.Equal(Iterations * StepWork, sum);
    }

    /// <summary>
    /// The real-work check: one step moves the place by the signed 16 pixels, changes the width by the signed 32
    /// pixels, and holds the height. The notes click puts <c>hello.notes</c> in front of <c>hello.size</c>. The
    /// dialog blocks after row 6 and stops blocking after row 8. The blocker holds no hover before the <c>Add</c>
    /// click of row 7 and holds hover after the update, so the click arrived. The blocker took the click, so the
    /// count does not change. An empty step body cannot satisfy this test.
    /// </summary>
    [Fact]
    public void TheMeasuredBodyDoesRealWork()
    {
        Gate gate = BuildGate();

        int step = Step(gate);

        Assert.Equal(StepWork, step);

        // Row 3: the title bar drag moved the window by 16 pixels on each axis.
        Assert.Equal(gate.PlaceBefore.X + DragDistance * gate.Sign, gate.PlaceAfter.X);
        Assert.Equal(gate.PlaceBefore.Y + DragDistance * gate.Sign, gate.PlaceAfter.Y);

        // Row 4: the edge drag changed the width by 32 pixels and held the height.
        Assert.Equal(gate.SizeBefore.X + ResizeDistance * gate.Sign, gate.SizeAfter.X);
        Assert.Equal(gate.SizeBefore.Y, gate.SizeAfter.Y);

        // Row 5: the click put hello.notes in front of hello.size.
        Assert.Equal(1, gate.StackGapNotes);

        // Rows 6 and 8: the dialog blocks after its open and stops blocking after its close.
        Assert.True(gate.HasModalDialog);
        Assert.False(gate.HasModalEnd);

        // Row 7: the click arrived, because the blocker took the hover. The blocker took the Add click, so the
        // count did not change.
        Assert.False(gate.HoverBefore);
        Assert.True(gate.HoverAfter);
        Assert.Equal(gate.AddsBefore, gate.AddsAfter);
        Assert.Equal(0, gate.Scene.Count.Adds);
    }
}
