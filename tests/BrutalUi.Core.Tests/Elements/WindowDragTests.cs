using Brutal.Numerics;
using Xunit;

namespace BrutalUi.Core.Tests;

/// <summary>
/// Tests of the drag of <see cref="WindowChrome"/>: a left press on the title bar and a move move the window with the
/// pointer, and the capture keeps the drag outside the bar. Only a left press with no chord starts a drag.
/// </summary>
/// <remarks>
/// The scene is <see cref="WindowTree"/>: the window is 300 x 200 at (100, 100), the bar is 300 x 24, the close
/// button is 24 x 24 at x 376, and the content area fills the rest. The tests intern no class.
/// </remarks>
public sealed class WindowDragTests
{
    /// <summary>
    /// A left press at <see cref="WindowTree.OverBar"/> moves nothing. A move to <see cref="WindowTree.MoveTo"/>
    /// gives the position (130, 130): the start plus the pointer distance. The layout then shows the window there.
    /// </summary>
    [Fact]
    public void ADragMovesTheWindowWithThePointer()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Left));
        tree.Context.Update(0f);
        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);

        tree.Context.PushEvent(PointerTree.Move(WindowTree.MoveTo));
        tree.Context.Update(0f);

        Assert.Equal(new float2(130f, 130f), tree.Window.Position);
        Assert.Equal(new float4(130f, 130f, 300f, 200f), PointerTree.ViewportRect(tree.Window));
    }

    /// <summary>
    /// A press at <see cref="WindowTree.OverBar"/> and a move to <see cref="WindowTree.OverNothing"/> give the
    /// position (550, 490). The capture keeps the drag on the bar, and the hit of the move is nothing.
    /// </summary>
    [Fact]
    public void ADragPastTheBarKeepsMovingTheWindow()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(WindowTree.OverNothing));
        tree.Context.Update(0f);

        Assert.Equal(new float2(550f, 490f), tree.Window.Position);
    }

    /// <summary>
    /// A press and a move to (170, 130) give the position (120, 120). After the release, a move to (170, 160) changes
    /// nothing, because the capture has ended.
    /// </summary>
    [Fact]
    public void AMoveAfterTheReleaseMovesNothing()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(170f, 130f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(120f, 120f), tree.Window.Position);

        tree.Context.PushEvent(PointerTree.Up(new float2(170f, 130f), PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(170f, 160f)));
        tree.Context.Update(0f);

        Assert.Equal(new float2(120f, 120f), tree.Window.Position);
    }

    /// <summary>
    /// A left press at <see cref="WindowTree.OverClose"/> makes the button the press target, so no drag starts. A
    /// move to (418, 142) changes nothing. The button holds <see cref="PseudoStates.Active"/>.
    /// </summary>
    [Fact]
    public void APressOnTheCloseButtonMovesNothing()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverClose, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(418f, 142f)));
        tree.Context.Update(0f);

        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);
        Assert.NotEqual(PseudoStates.None, tree.Window.CloseButton.States & PseudoStates.Active);
    }

    /// <summary>
    /// A left press at <see cref="WindowTree.OverContent"/> makes the content area the press target, so no drag
    /// starts. A move to (280, 230) changes nothing, because the press does not reach the bar.
    /// </summary>
    [Fact]
    public void APressOnTheContentMovesNothing()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverContent, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(280f, 230f)));
        tree.Context.Update(0f);

        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);
    }

    /// <summary>
    /// A right press at <see cref="WindowTree.OverBar"/> and a move give no drag. A left press that follows a right
    /// press on the bar is a chord with no press target, so it and a move give no drag either.
    /// </summary>
    [Fact]
    public void ARightPressAndAChordMoveNothing()
    {
        WindowTree right = new();
        right.Settle();

        right.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Right));
        right.Context.PushEvent(PointerTree.Move(WindowTree.MoveTo));
        right.Context.Update(0f);

        Assert.Equal(WindowTree.StartPosition, right.Window.Position);

        // The chord: the left press follows a right press on the bar, so it has no press target.
        WindowTree chord = new();
        chord.Settle();

        chord.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Right));
        chord.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Left));
        chord.Context.PushEvent(PointerTree.Move(WindowTree.MoveTo));
        chord.Context.Update(0f);

        Assert.Equal(WindowTree.StartPosition, chord.Window.Position);
    }

    /// <summary>
    /// A left press at <see cref="WindowTree.OverBar"/> stops its bubble walk at the bar: the capture handlers of the
    /// root and of the window run, and the bubble handlers of both get nothing. The press moves nothing.
    /// </summary>
    [Fact]
    public void APressOnTheBarStopsTheBubbleWalk()
    {
        WindowTree tree = new();
        tree.Settle();

        int rootCaptureDowns = 0;
        int rootBubbleDowns = 0;
        int windowCaptureDowns = 0;
        int windowBubbleDowns = 0;
        tree.Root!.OnPointerDownCapture += (ref PointerEvent e) => rootCaptureDowns++;
        tree.Root.OnPointerDown += (ref PointerEvent e) => rootBubbleDowns++;
        tree.Window.OnPointerDownCapture += (ref PointerEvent e) => windowCaptureDowns++;
        tree.Window.OnPointerDown += (ref PointerEvent e) => windowBubbleDowns++;

        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Left));
        tree.Context.Update(0f);

        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);
        Assert.Equal(1, rootCaptureDowns);
        Assert.Equal(1, windowCaptureDowns);
        Assert.Equal(0, windowBubbleDowns);
        Assert.Equal(0, rootBubbleDowns);
    }

    /// <summary>
    /// The capture slot of the window gets a press on the bar and a press on the close button, because the capture
    /// walk runs before the bar stops the press. The press on the button starts no drag.
    /// </summary>
    [Fact]
    public void TheWindowCaptureSlotGetsTheBarPressAndTheClosePress()
    {
        WindowTree tree = new();
        tree.Settle();

        int captureDowns = 0;
        tree.Window.OnPointerDownCapture += (ref PointerEvent e) => captureDowns++;

        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Left));
        tree.Context.Update(0f);
        tree.Context.PushEvent(PointerTree.Up(WindowTree.OverBar, PointerButton.Left));
        tree.Context.Update(0f);

        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverClose, PointerButton.Left));
        tree.Context.Update(0f);

        Assert.Equal(2, captureDowns);
        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);
    }

    /// <summary>
    /// The window of a context that has it as a root shows at its position: the root pass adds the offsets. A press
    /// at <see cref="WindowTree.OverBar"/> and a move to <see cref="WindowTree.MoveTo"/> move it to (130, 130), as
    /// in <see cref="ADragMovesTheWindowWithThePointer"/>.
    /// </summary>
    [Fact]
    public void ADragWorksForAWindowThatIsARoot()
    {
        WindowTree tree = new(windowIsRoot: true);
        tree.Settle();
        Assert.Null(tree.Root);
        Assert.Equal(new float4(100f, 100f, 300f, 200f), PointerTree.ViewportRect(tree.Window));

        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(WindowTree.MoveTo));
        tree.Context.Update(0f);

        Assert.Equal(new float2(130f, 130f), tree.Window.Position);
        Assert.Equal(new float4(130f, 130f, 300f, 200f), PointerTree.ViewportRect(tree.Window));
    }
}
