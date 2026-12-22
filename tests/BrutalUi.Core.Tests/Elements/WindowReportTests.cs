using System;
using System.Text;
using Brutal.Localization;
using Brutal.Numerics;
using Xunit;

namespace BrutalUi.Core.Tests;

/// <summary>
/// Tests of the reports of <see cref="WindowChrome"/>: <see cref="WindowChrome.Moved"/> runs once for each changed
/// position of a drag, and <see cref="WindowChrome.CloseRequested"/> runs for a close click or key. The class also
/// covers the disabled drag rule, the <see cref="WindowChrome.Closable"/> property, and the title forms.
/// </summary>
/// <remarks>
/// <para>
/// The scene is <see cref="WindowTree"/>: a viewport of 800 x 600, a window of 300 x 200 at (100, 100), a bar of
/// 300 x 24, and a close button of 24 x 24 at the end of the bar. The range of the clamp is x -228 to 752 and y 0 to
/// 576. A test pushes events through <see cref="UiContext.PushEvent(in PointerEvent)"/> and reads the tree after
/// <see cref="UiContext.Update(float)"/>. The tests intern one class, <c>window-close</c>, which the
/// <see cref="WindowChrome"/> constructor interns too.
/// </para>
/// <para>
/// No test uses the static <c>LStrings</c> class. Each test makes its own <see cref="LString"/>, so parallel tests
/// share no state. A test passes a string local to <c>SetTitle</c>, because <c>BRUTALCORE0011</c> rejects a string
/// literal at the <c>string?</c> overload.
/// </para>
/// </remarks>
public sealed class WindowReportTests
{
    /// <summary>
    /// A press on the bar and two moves give one <see cref="WindowChrome.Moved"/> call for each changed position,
    /// with the window as the sender. A third move to the same pointer place changes nothing and calls nothing.
    /// </summary>
    [Fact]
    public void ADragCallsMovedOnceForEveryChangedPosition()
    {
        WindowTree tree = new();
        tree.Settle();

        int calls = 0;
        WindowChrome? sender = null;
        tree.Window.Moved = w =>
        {
            calls++;
            sender = w;
        };

        // The press moves nothing and calls nothing.
        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Left));
        tree.Context.Update(0f);
        Assert.Equal(0, calls);
        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);

        // The first move drags to (130, 130): one call with the window as the sender.
        tree.Context.PushEvent(PointerTree.Move(WindowTree.MoveTo));
        tree.Context.Update(0f);
        Assert.Equal(1, calls);
        Assert.Same(tree.Window, sender);
        Assert.Equal(new float2(130f, 130f), tree.Window.Position);

        // The second move drags to (160, 160): one more call.
        tree.Context.PushEvent(PointerTree.Move(new float2(210f, 170f)));
        tree.Context.Update(0f);
        Assert.Equal(2, calls);
        Assert.Equal(new float2(160f, 160f), tree.Window.Position);

        // A move to the same pointer place changes nothing and calls nothing.
        tree.Context.PushEvent(PointerTree.Move(new float2(210f, 170f)));
        tree.Context.Update(0f);
        Assert.Equal(2, calls);
        Assert.Equal(new float2(160f, 160f), tree.Window.Position);
    }

    /// <summary>
    /// A set of <see cref="WindowChrome.Position"/> and a clamp by a shrink call no
    /// <see cref="WindowChrome.Moved"/>.
    /// </summary>
    [Fact]
    public void ASetAndAClampCallMovedNothing()
    {
        WindowTree tree = CreateViewportFollowing(default);
        tree.Settle();

        int calls = 0;
        tree.Window.Moved = _ => calls++;

        tree.Window.Position = new float2(700f, 500f);
        tree.Settle();
        Assert.Equal(0, calls);
        Assert.Equal(new float4(700f, 500f, 300f, 200f), tree.Window.Layout.Rect);

        // The shrink clamps the shown place to (352, 276) and keeps the set position.
        tree.Context.ViewportSize = new float2(400f, 300f);
        tree.Settle();
        Assert.Equal(new float2(700f, 500f), tree.Window.Position);
        Assert.Equal(new float4(352f, 276f, 300f, 200f), tree.Window.Layout.Rect);
        Assert.Equal(0, calls);
    }

    /// <summary>
    /// After a viewport clamp, the first drag move stores the shown place and calls
    /// <see cref="WindowChrome.Moved"/>, even when the shown window stands still. The next clamped move changes
    /// nothing and calls nothing.
    /// </summary>
    [Fact]
    public void TheFirstDragMoveAfterAClampCallsMovedAndStoresTheShownPlace()
    {
        WindowTree tree = CreateViewportFollowing(new WindowChrome.CreateInfo { Position = new float2(700f, 500f) });
        tree.Settle();
        tree.Context.ViewportSize = new float2(400f, 300f);
        tree.Settle();
        Assert.Equal(new float4(352f, 276f, 300f, 200f), tree.Window.Layout.Rect);

        int calls = 0;
        tree.Window.Moved = _ => calls++;

        // A press at the shown bar, at (372, 286), and a move past the edge. The drag stores (352, 276).
        tree.Context.PushEvent(PointerTree.Down(new float2(372f, 286f), PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(392f, 306f)));
        tree.Context.Update(0f);

        Assert.Equal(new float2(352f, 276f), tree.Window.Position);
        Assert.Equal(new float4(352f, 276f, 300f, 200f), tree.Window.Layout.Rect);
        Assert.Equal(1, calls);

        // The pointer walks further, and the window stays on the end: no call.
        tree.Context.PushEvent(PointerTree.Move(new float2(393f, 307f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(352f, 276f), tree.Window.Position);
        Assert.Equal(1, calls);
    }

    /// <summary>
    /// A press and a release on the close button call <see cref="WindowChrome.CloseRequested"/> one time, with the
    /// window as the sender. The window stays in the tree, and the move drags nothing because the button is the hit.
    /// </summary>
    [Fact]
    public void ACloseClickCallsCloseRequestedOnceAndKeepsTheWindow()
    {
        WindowTree tree = new();
        tree.Settle();

        int calls = 0;
        WindowChrome? sender = null;
        tree.Window.CloseRequested = w =>
        {
            calls++;
            sender = w;
        };

        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverClose, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Up(WindowTree.OverClose, PointerButton.Left));
        tree.Context.Update(0f);

        Assert.Equal(1, calls);
        Assert.Same(tree.Window, sender);
        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);

        // The window never closes itself: it stays in the tree, and the drag still works.
        Assert.Same(tree.Root, tree.Window.Parent);
        Assert.Same(tree.Window, tree.Root!.Children[0]);
        Assert.Same(tree.Window.TitleBar, tree.Context.HitTest(WindowTree.OverBar));
    }

    /// <summary>
    /// An Enter key down on the focused close button calls <see cref="WindowChrome.CloseRequested"/> one time. The
    /// window stays in the tree.
    /// </summary>
    [Fact]
    public void ACloseKeyCallsCloseRequestedOnceAndKeepsTheWindow()
    {
        WindowTree tree = new();
        tree.Settle();
        Assert.True(tree.Context.SetFocus(tree.Window.CloseButton));

        int calls = 0;
        tree.Window.CloseRequested = _ => calls++;

        tree.Context.PushEvent(PointerTree.Key(UiEventType.KeyDown, WidgetInput.EnterKey, UiModifiers.None));
        tree.Context.Update(0f);

        Assert.Equal(1, calls);
        Assert.Same(tree.Root, tree.Window.Parent);
        Assert.Same(tree.Window, tree.Root!.Children[0]);
    }

    /// <summary>
    /// A close button with the inline <c>display: none</c> has a rect of 0, reports nothing, and gives the full bar
    /// as the drag area. The <see cref="WindowChrome.Closable"/> getter reads that inline value.
    /// </summary>
    [Fact]
    public void AHiddenCloseButtonReportsNothingAndTheFullBarDrags()
    {
        WindowTree tree = new();
        tree.Settle();
        tree.Window.CloseButton.Inline.Display = Display.None;
        tree.Settle();

        Assert.Equal(new float4(), tree.Window.CloseButton.Layout.Rect);
        Assert.False(tree.Window.Closable);

        int closes = 0;
        tree.Window.CloseRequested = _ => closes++;
        int moved = 0;
        tree.Window.Moved = _ => moved++;

        // A press and a release at the old button place hit the bar, so no close reports come.
        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverClose, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Up(WindowTree.OverClose, PointerButton.Left));
        tree.Context.Update(0f);
        Assert.Equal(0, closes);
        Assert.Equal(0, moved);
        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);

        // The bar under the old button place drags the window: (388, 112) minus (100, 100) plus the start.
        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverClose, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(418f, 142f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(130f, 130f), tree.Window.Position);
        Assert.Equal(1, moved);
        Assert.Equal(0, closes);
    }

    /// <summary>
    /// A <see cref="PseudoStates.Disabled"/> window and a <see cref="PseudoStates.Disabled"/> bar start no drag. The
    /// close button of a disabled window stays enabled and still reports.
    /// </summary>
    /// <param name="disableWindow"><see langword="true"/> to disable the window, <see langword="false"/> to disable the bar.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADisabledWindowAndADisabledBarStartNoDrag(bool disableWindow)
    {
        WindowTree tree = new();
        tree.Settle();

        Element disabled = disableWindow ? tree.Window : tree.Window.TitleBar;
        disabled.States |= PseudoStates.Disabled;

        int moved = 0;
        tree.Window.Moved = _ => moved++;

        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(WindowTree.MoveTo));
        tree.Context.Update(0f);

        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);
        Assert.Equal(0, moved);

        // End the gesture, so the next press is a fresh left press and not a chord.
        tree.Context.PushEvent(PointerTree.Up(WindowTree.MoveTo, PointerButton.Left));
        tree.Context.Update(0f);

        // A disabled window does not disable its close button, so the click still reports.
        int closes = 0;
        tree.Window.CloseRequested = _ => closes++;
        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverClose, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Up(WindowTree.OverClose, PointerButton.Left));
        tree.Context.Update(0f);
        Assert.Equal(1, closes);
    }

    /// <summary>
    /// A disable of the window inside a drag ends the drag at once. A re-enable inside the same gesture sets a fresh
    /// anchor on the next move, so the drag never resumes from a stale anchor.
    /// </summary>
    [Fact]
    public void ADisableDuringADragEndsTheDragAndAReEnableSetsAFreshAnchor()
    {
        WindowTree tree = new();
        tree.Settle();

        int moved = 0;
        tree.Window.Moved = _ => moved++;

        // The drag runs: (150, 110) presses, (180, 140) moves to the position (130, 130).
        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(WindowTree.MoveTo));
        tree.Context.Update(0f);
        Assert.Equal(new float2(130f, 130f), tree.Window.Position);
        Assert.Equal(1, moved);

        // The disable during the drag: the move over the bar reaches the bar and ends the drag.
        tree.Window.States |= PseudoStates.Disabled;
        tree.Context.PushEvent(PointerTree.Move(new float2(190f, 150f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(130f, 130f), tree.Window.Position);
        Assert.Equal(1, moved);

        // The re-enable: the next move only sets a fresh anchor, at (70, 30) from the shown place (130, 130).
        tree.Window.States &= ~PseudoStates.Disabled;
        tree.Context.PushEvent(PointerTree.Move(new float2(200f, 160f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(130f, 130f), tree.Window.Position);
        Assert.Equal(1, moved);

        // The move after that drags from the fresh anchor: (210, 170) minus (70, 30) gives (140, 140).
        tree.Context.PushEvent(PointerTree.Move(new float2(210f, 170f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(140f, 140f), tree.Window.Position);
        Assert.Equal(2, moved);
    }

    /// <summary>
    /// A disable of the window or of the bar inside a drag ends the drag, even when the next move is off the bar.
    /// A re-enable inside the same gesture sets a fresh anchor on the next move, so the window never jumps to the
    /// pointer from a stale anchor (CR-1, Decision 29).
    /// </summary>
    /// <param name="disableWindow"><see langword="true"/> to disable the window, <see langword="false"/> to disable the bar.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADisableOffTheBarDuringADragEndsTheDragAndAReEnableSetsAFreshAnchor(bool disableWindow)
    {
        WindowTree tree = new();
        tree.Settle();

        int moved = 0;
        tree.Window.Moved = _ => moved++;

        // The drag runs: (150, 110) presses, (180, 140) moves to the position (130, 130). The anchor is (50, 10).
        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(WindowTree.MoveTo));
        tree.Context.Update(0f);
        Assert.Equal(new float2(130f, 130f), tree.Window.Position);
        Assert.Equal(1, moved);

        // The disable during the drag, and the next move off the bar: the bar captures nothing, and no move reaches
        // it. The capture query must still clear the anchor.
        Element disabled = disableWindow ? tree.Window : tree.Window.TitleBar;
        disabled.States |= PseudoStates.Disabled;
        tree.Context.PushEvent(PointerTree.Move(WindowTree.OverNothing));
        tree.Context.Update(0f);
        Assert.Equal(new float2(130f, 130f), tree.Window.Position);
        Assert.Equal(1, moved);

        // The re-enable: the next move only sets a fresh anchor, at (471, 370) from the shown place (130, 130).
        // Without the clear, the stale anchor (50, 10) would drag the window to (551, 490).
        disabled.States &= ~PseudoStates.Disabled;
        tree.Context.PushEvent(PointerTree.Move(new float2(601f, 500f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(130f, 130f), tree.Window.Position);
        Assert.Equal(1, moved);

        // The move after that drags from the fresh anchor: (611, 510) minus (471, 370) gives (140, 140).
        tree.Context.PushEvent(PointerTree.Move(new float2(611f, 510f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(140f, 140f), tree.Window.Position);
        Assert.Equal(2, moved);
    }

    /// <summary>
    /// A <see cref="Display.None"/> on the window inside a drag ends the drag, even when the next move is off the
    /// bar. A show inside the same gesture sets a fresh anchor on the next move, so the window never jumps to the
    /// pointer from a stale anchor (CR-1, Decision 29).
    /// </summary>
    [Fact]
    public void AHideOffTheBarDuringADragEndsTheDragAndAShowSetsAFreshAnchor()
    {
        WindowTree tree = new();
        tree.Settle();

        int moved = 0;
        tree.Window.Moved = _ => moved++;

        // The drag runs to the position (130, 130). The anchor is (50, 10).
        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverBar, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(WindowTree.MoveTo));
        tree.Context.Update(0f);
        Assert.Equal(new float2(130f, 130f), tree.Window.Position);
        Assert.Equal(1, moved);

        // The hide during the drag, and the next move off the bar. The capture query reads the shown state after
        // the last update, so the test settles between the style change and the move.
        tree.Window.Inline.Display = Display.None;
        tree.Settle();
        tree.Context.PushEvent(PointerTree.Move(WindowTree.OverNothing));
        tree.Context.Update(0f);
        Assert.Equal(new float2(130f, 130f), tree.Window.Position);
        Assert.Equal(1, moved);

        // The show: the next move only sets a fresh anchor, at (471, 370) from the shown place (130, 130). Without
        // the clear, the stale anchor (50, 10) would drag the window to (551, 490).
        tree.Window.Inline.Display = Display.Flex;
        tree.Settle();
        tree.Context.PushEvent(PointerTree.Move(new float2(601f, 500f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(130f, 130f), tree.Window.Position);
        Assert.Equal(1, moved);

        // The move after that drags from the fresh anchor: (611, 510) minus (471, 370) gives (140, 140).
        tree.Context.PushEvent(PointerTree.Move(new float2(611f, 510f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(140f, 140f), tree.Window.Position);
        Assert.Equal(2, moved);
    }

    /// <summary>
    /// The three <c>SetTitle</c> forms write the title, and a set clears <see cref="WindowChrome.LocalizedTitle"/>.
    /// <see cref="UiContext.RefreshLocalizedText"/> reaches the title label (Decision 17).
    /// </summary>
    [Fact]
    public void TheThreeTitleFormsWorkAndARefreshReachesTheTitle()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Window.SetTitle("Span"u8);
        Assert.Equal("Span", Encoding.UTF8.GetString(tree.Window.Title));
        Assert.Null(tree.Window.LocalizedTitle);

        string text = "Text";
        tree.Window.SetTitle(text);
        Assert.Equal("Text", Encoding.UTF8.GetString(tree.Window.Title));
        Assert.Null(tree.Window.LocalizedTitle);

        LString title = new("window-report-tests.title", "First");
        tree.Window.SetTitle(title);
        Assert.Same(title, tree.Window.LocalizedTitle);
        tree.Settle();
        Assert.Equal("First", Encoding.UTF8.GetString(tree.Window.Title));

        title.Localize("Second");
        tree.Context.RefreshLocalizedText();
        tree.Settle();
        Assert.Equal("Second", Encoding.UTF8.GetString(tree.Window.Title));

        // A null string clears the title and the localizable title.
        tree.Window.SetTitle((string?)null);
        Assert.True(tree.Window.Title.IsEmpty);
        Assert.Null(tree.Window.LocalizedTitle);
    }

    /// <summary>
    /// <see cref="WindowChrome.Closable"/> defaults to <see langword="true"/>. A set to <see langword="false"/>
    /// writes <see cref="Display.None"/> into the inline display of the button, so the rect goes to 0, no close
    /// reports come, and the full bar drags.
    /// </summary>
    [Fact]
    public void ClosableFalseHidesTheButtonAndTheFullBarDrags()
    {
        WindowTree tree = new();
        tree.Settle();
        Assert.True(tree.Window.Closable);
        Assert.Equal(new float4(376f, 100f, 24f, 24f), PointerTree.ViewportRect(tree.Window.CloseButton));

        tree.Window.Closable = false;
        Assert.False(tree.Window.Closable);
        Assert.Equal(Display.None, tree.Window.CloseButton.Inline.Display);
        tree.Settle();
        Assert.Equal(new float4(), tree.Window.CloseButton.Layout.Rect);

        int closes = 0;
        tree.Window.CloseRequested = _ => closes++;
        int moved = 0;
        tree.Window.Moved = _ => moved++;

        // A press and a release at the old button place report nothing, because the button is not the hit.
        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverClose, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Up(WindowTree.OverClose, PointerButton.Left));
        tree.Context.Update(0f);
        Assert.Equal(0, closes);
        Assert.Equal(0, moved);

        // The full bar drags, also under the old button place.
        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverClose, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(418f, 142f)));
        tree.Context.Update(0f);
        Assert.Equal(new float2(130f, 130f), tree.Window.Position);
        Assert.Equal(1, moved);
        Assert.Equal(0, closes);
    }

    /// <summary>
    /// A set back to <see langword="true"/> restores <see cref="Display.Flex"/>, and a close click reports again.
    /// </summary>
    [Fact]
    public void ClosableTrueAgainReArmsTheCloseButton()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Window.Closable = false;
        tree.Settle();
        tree.Window.Closable = true;
        tree.Settle();

        Assert.True(tree.Window.Closable);
        Assert.Equal(Display.Flex, tree.Window.CloseButton.Inline.Display);
        Assert.Equal(new float4(376f, 100f, 24f, 24f), PointerTree.ViewportRect(tree.Window.CloseButton));

        int closes = 0;
        tree.Window.CloseRequested = _ => closes++;
        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverClose, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Up(WindowTree.OverClose, PointerButton.Left));
        tree.Context.Update(0f);
        Assert.Equal(1, closes);
    }

    /// <summary>
    /// A sheet rule that hides the button does not change <see cref="WindowChrome.Closable"/>: the property reads
    /// the inline value only. A set to <see langword="true"/> clears that value, so the rule keeps its hold, and a set
    /// to <see langword="false"/> writes it again (CR-2, Decision 30).
    /// </summary>
    [Fact]
    public void ASheetRuleThatHidesTheButtonChangesNothingOfClosable()
    {
        WindowTree tree = new();
        StyleSheet sheet = new StyleSheet.Builder()
            .Add(
                Selector.For(new CompoundSelector { Class = ClassName.Intern("window-close") }),
                new StyleProperties { Display = Display.None })
            .Build();
        tree.Context.AddSheet(sheet);
        tree.Settle();

        // The computed rect is 0, but the inline display and the property stand.
        Assert.Equal(new float4(), tree.Window.CloseButton.Layout.Rect);
        Assert.True(tree.Window.Closable);
        Assert.Equal(Display.Flex, tree.Window.CloseButton.Inline.Display);
        Assert.False(tree.Window.CloseButton.Inline.IsSet(StyleProperty.Display));

        // A set to true writes no inline value, so the button stays hidden: the rule keeps its hold.
        tree.Window.Closable = true;
        tree.Settle();
        Assert.Equal(new float4(), tree.Window.CloseButton.Layout.Rect);
        Assert.True(tree.Window.Closable);
        Assert.False(tree.Window.CloseButton.Inline.IsSet(StyleProperty.Display));

        // A set to false writes the inline value, and the button stays hidden.
        tree.Window.Closable = false;
        tree.Settle();
        Assert.Equal(new float4(), tree.Window.CloseButton.Layout.Rect);
        Assert.False(tree.Window.Closable);
        Assert.True(tree.Window.CloseButton.Inline.IsSet(StyleProperty.Display));

        // A set back to true clears the inline value again, so the rule holds, and the property stays true.
        tree.Window.Closable = true;
        tree.Settle();
        Assert.Equal(new float4(), tree.Window.CloseButton.Layout.Rect);
        Assert.True(tree.Window.Closable);
        Assert.False(tree.Window.CloseButton.Inline.IsSet(StyleProperty.Display));
    }

    /// <summary>
    /// A set of <see cref="WindowChrome.Closable"/> to <see langword="false"/> stops every close report at once. The
    /// input pass runs before the style pass and the layout pass of the same update, so the hit test and the focus
    /// check still see the shown button: the close handler tests the property instead (CR-3, Decision 30).
    /// </summary>
    [Fact]
    public void ACloseInputBeforeTheNextUpdateReportsNothing()
    {
        WindowTree tree = new();
        tree.Settle();
        Assert.True(tree.Context.SetFocus(tree.Window.CloseButton));

        int closes = 0;
        tree.Window.CloseRequested = _ => closes++;
        int moved = 0;
        tree.Window.Moved = _ => moved++;

        // No update runs between the set and the input, so the button still holds its old style and its old rect.
        tree.Window.Closable = false;
        tree.Context.PushEvent(PointerTree.Down(WindowTree.OverClose, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Up(WindowTree.OverClose, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Key(UiEventType.KeyDown, WidgetInput.EnterKey, UiModifiers.None));
        tree.Context.Update(0f);

        Assert.Equal(0, closes);
        Assert.Equal(0, moved);
        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);
    }

    /// <summary>
    /// Creates the scene with an auto-size root, so the root follows the viewport and a viewport change moves the
    /// clamp of the window, as in <c>WindowClampTests</c>.
    /// </summary>
    /// <param name="info">The create-info of the window.</param>
    /// <returns>The scene, before its first update.</returns>
    private static WindowTree CreateViewportFollowing(in WindowChrome.CreateInfo info)
    {
        WindowTree tree = new(info);
        tree.Root!.Inline.Width = Length.Auto;
        tree.Root.Inline.Height = Length.Auto;
        return tree;
    }
}
