using System;
using Brutal.Numerics;
using Xunit;

namespace BrutalUi.Core.Tests;

/// <summary>
/// Tests of <see cref="UiContext.InputScope"/>: the focus stays in the scope, the setter ends each state outside it,
/// and the routing gate holds the pointer and the keyboard for the UI.
/// </summary>
/// <remarks>
/// <para>
/// The focus tests use <see cref="PointerTree"/> with <see cref="PointerTree.Right"/> as the scope. The scope holds
/// <see cref="PointerTree.Inner"/> and a second child from <see cref="AddSecond"/>, so the Tab order in the scope is
/// Inner, then the second child.
/// </para>
/// <para>
/// The class table is global and xUnit runs test classes in parallel. Each test gives the tree a unique name prefix.
/// </para>
/// </remarks>
public sealed class InputScopeTests
{
    private const int Iterations = 100;
    private const int WarmUpRounds = 2;
    private const int LetterA = 65;

    /// <summary>A point inside <see cref="PointerTree.Left"/>.</summary>
    private static readonly float2 OverLeft = new(50f, 50f);

    /// <summary>A point inside <see cref="PointerTree.Right"/> and outside its children.</summary>
    private static readonly float2 OverRight = new(195f, 95f);

    /// <summary>A point inside <see cref="PointerTree.Inner"/>.</summary>
    private static readonly float2 OverInner = new(125f, 25f);

    /// <summary>A point inside the viewport and outside each root.</summary>
    private static readonly float2 OverNothing = new(700f, 500f);

    private static string Prefix(string test) => nameof(InputScopeTests) + "." + test;

    /// <summary>
    /// Builds a settled tree. Left, Inner, and the second child of Right accept the focus. Right and the root do not.
    /// </summary>
    private static PointerTree BuildTree(string test, out Element second)
    {
        PointerTree tree = new(Prefix(test));
        tree.Left.IsFocusable = true;
        tree.Inner.IsFocusable = true;
        second = AddSecond(tree);
        tree.Settle();
        return tree;
    }

    /// <summary>Adds a focusable child of 20 x 20 after Inner in Right.</summary>
    private static Element AddSecond(PointerTree tree)
    {
        Element second = new() { Name = "second", IsFocusable = true };
        second.Inline.Width = 20;
        second.Inline.Height = 20;
        tree.Right.Children.Add(second);
        return second;
    }

    /// <summary>Adds a focusable root of 40 x 40 at (0, 0), above the tree.</summary>
    private static Element AddRootAbove(PointerTree tree)
    {
        Element above = new() { Name = "above", IsFocusable = true };
        above.Inline.Width = 40;
        above.Inline.Height = 40;
        tree.Context.AddRoot(above);
        return above;
    }

    private static bool Has(Element element, PseudoStates state) => (element.States & state) != 0;

    private static void Tab(UiContext context, bool shift)
    {
        context.PushEvent(PointerTree.Tab(shift));
        context.Update(0f);
    }

    private static void Click(UiContext context, float2 position)
    {
        context.PushEvent(PointerTree.Down(position, PointerButton.Left));
        context.PushEvent(PointerTree.Up(position, PointerButton.Left));
        context.Update(0f);
    }

    // The Tab walk.

    /// <summary>Tab goes from the last element of the scope to its first element and never to Left.</summary>
    [Fact]
    public void TabWrapsInTheScope()
    {
        PointerTree tree = BuildTree(nameof(TabWrapsInTheScope), out Element second);
        tree.Context.InputScope = tree.Right;
        Assert.Same(tree.Right, tree.Context.InputScope);

        Tab(tree.Context, shift: false);
        Assert.Same(tree.Inner, tree.Context.FocusedElement);
        Tab(tree.Context, shift: false);
        Assert.Same(second, tree.Context.FocusedElement);
        Tab(tree.Context, shift: false);
        Assert.Same(tree.Inner, tree.Context.FocusedElement);
    }

    /// <summary>Shift+Tab with no owner starts at the last element of the scope, and it wraps in the scope.</summary>
    [Fact]
    public void ShiftTabWrapsInTheScope()
    {
        PointerTree tree = BuildTree(nameof(ShiftTabWrapsInTheScope), out Element second);
        tree.Context.InputScope = tree.Right;

        Tab(tree.Context, shift: true);
        Assert.Same(second, tree.Context.FocusedElement);
        Tab(tree.Context, shift: true);
        Assert.Same(tree.Inner, tree.Context.FocusedElement);
        Tab(tree.Context, shift: true);
        Assert.Same(second, tree.Context.FocusedElement);
    }

    /// <summary>A focusable scope takes the focus itself. It comes first, because a parent comes before its children.</summary>
    [Fact]
    public void AFocusableScopeIsACandidate()
    {
        PointerTree tree = BuildTree(nameof(AFocusableScopeIsACandidate), out Element second);
        tree.Right.IsFocusable = true;
        tree.Context.InputScope = tree.Right;

        tree.Context.FocusNext();
        Assert.Same(tree.Right, tree.Context.FocusedElement);
        tree.Context.FocusPrevious();
        Assert.Same(second, tree.Context.FocusedElement);
        Assert.True(tree.Context.SetFocus(tree.Right));
    }

    /// <summary>A scope with no element that accepts the focus clears the owner, for Tab and for Shift+Tab.</summary>
    [Fact]
    public void ATabWithNoCandidateClearsTheOwner()
    {
        PointerTree tree = BuildTree(nameof(ATabWithNoCandidateClearsTheOwner), out Element second);
        tree.Context.InputScope = tree.Right;
        Assert.True(tree.Context.SetFocus(tree.Inner));
        tree.Inner.IsFocusable = false;
        second.IsFocusable = false;

        tree.Context.FocusNext();
        Assert.Null(tree.Context.FocusedElement);
        Assert.False(Has(tree.Inner, PseudoStates.Focus));
        tree.Context.FocusPrevious();
        Assert.Null(tree.Context.FocusedElement);
    }

    /// <summary>A hidden ancestor of the scope hides the scope: no path gives the focus.</summary>
    /// <param name="byOpacity">True to hide the root by its opacity, false to hide it by its display.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AHiddenAncestorOfTheScopeGivesNoFocus(bool byOpacity)
    {
        PointerTree tree = BuildTree(nameof(AHiddenAncestorOfTheScopeGivesNoFocus) + byOpacity, out _);
        tree.Context.InputScope = tree.Right;
        Assert.True(tree.Context.SetFocus(tree.Inner));
        if (byOpacity)
        {
            tree.Root.Inline.Opacity = 0f;
        }
        else
        {
            tree.Root.Inline.Display = Display.None;
        }

        // The first update writes the style. The drain of the second update finds the hidden owner.
        tree.Settle();
        tree.Settle();
        Assert.Null(tree.Context.FocusedElement);

        tree.Context.FocusNext();
        Assert.Null(tree.Context.FocusedElement);
        tree.Context.FocusPrevious();
        Assert.Null(tree.Context.FocusedElement);
        Assert.False(tree.Context.SetFocus(tree.Inner));
    }

    // SetFocus.

    /// <summary>A call for an element outside the scope gives false and keeps the owner.</summary>
    [Fact]
    public void SetFocusOutsideTheScopeGivesFalseAndKeepsTheOwner()
    {
        PointerTree tree = BuildTree(nameof(SetFocusOutsideTheScopeGivesFalseAndKeepsTheOwner), out Element second);
        Element above = AddRootAbove(tree);
        tree.Root.IsFocusable = true;
        tree.Settle();
        tree.Context.InputScope = tree.Right;
        Assert.True(tree.Context.SetFocus(second));

        Assert.False(tree.Context.SetFocus(tree.Left));
        Assert.False(tree.Context.SetFocus(tree.Root));
        Assert.False(tree.Context.SetFocus(above));

        Assert.Same(second, tree.Context.FocusedElement);
        Assert.True(Has(second, PseudoStates.Focus));
        Assert.False(Has(tree.Left, PseudoStates.Focus));
    }

    // The press.

    /// <summary>A press outside the scope and a press over nothing keep the owner. The element still gets the press.</summary>
    [Fact]
    public void APressOutsideTheScopeKeepsTheOwner()
    {
        PointerTree tree = BuildTree(nameof(APressOutsideTheScopeKeepsTheOwner), out _);
        int leftDowns = 0;
        tree.Left.OnPointerDown = (ref PointerEvent e) => leftDowns++;
        tree.Context.InputScope = tree.Right;
        Assert.True(tree.Context.SetFocus(tree.Inner));

        tree.Context.PushEvent(PointerTree.Down(OverLeft, PointerButton.Left));
        tree.Settle();
        Assert.Equal(1, leftDowns);
        Assert.Same(tree.Left, tree.Context.ActiveElement);
        Assert.Same(tree.Inner, tree.Context.FocusedElement);

        tree.Context.PushEvent(PointerTree.Up(OverLeft, PointerButton.Left));
        Click(tree.Context, OverNothing);
        Assert.Same(tree.Inner, tree.Context.FocusedElement);
        Assert.True(Has(tree.Inner, PseudoStates.Focus));
    }

    /// <summary>An element of a root above gets the press and the click states, but not the focus (A2).</summary>
    [Fact]
    public void APressOnARootAboveReachesItAndKeepsTheOwner()
    {
        PointerTree tree = BuildTree(nameof(APressOnARootAboveReachesItAndKeepsTheOwner), out _);
        Element above = AddRootAbove(tree);
        int downs = 0;
        above.OnPointerDown = (ref PointerEvent e) => downs++;
        tree.Settle();
        tree.Context.InputScope = tree.Right;
        Assert.True(tree.Context.SetFocus(tree.Inner));

        tree.Context.PushEvent(PointerTree.Down(new float2(20f, 20f), PointerButton.Left));
        tree.Settle();

        Assert.Equal(1, downs);
        Assert.Equal(PseudoStates.Hover | PseudoStates.Active, above.States);
        Assert.Same(tree.Inner, tree.Context.FocusedElement);
    }

    /// <summary>A press in the scope moves the focus as it does with no scope.</summary>
    [Fact]
    public void APressInsideTheScopeMovesTheFocus()
    {
        PointerTree tree = BuildTree(nameof(APressInsideTheScopeMovesTheFocus), out Element second);
        tree.Context.InputScope = tree.Right;
        Assert.True(tree.Context.SetFocus(second));

        Click(tree.Context, OverInner);
        Assert.Same(tree.Inner, tree.Context.FocusedElement);

        // The scope itself is the last candidate of the climb.
        tree.Right.IsFocusable = true;
        Click(tree.Context, OverRight);
        Assert.Same(tree.Right, tree.Context.FocusedElement);
    }

    /// <summary>
    /// A press in the scope on a plain element clears the owner. A focusable ancestor above the scope gets no focus.
    /// </summary>
    /// <param name="focusableAncestor">True when the root, which is above the scope, accepts the focus.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APressInsideOnAPlainElementClearsTheOwner(bool focusableAncestor)
    {
        PointerTree tree = BuildTree(nameof(APressInsideOnAPlainElementClearsTheOwner) + focusableAncestor, out _);
        tree.Root.IsFocusable = focusableAncestor;
        tree.Context.InputScope = tree.Right;
        Assert.True(tree.Context.SetFocus(tree.Inner));

        tree.Context.PushEvent(PointerTree.Down(OverRight, PointerButton.Left));
        tree.Settle();

        Assert.Same(tree.Right, tree.Context.ActiveElement);
        Assert.Null(tree.Context.FocusedElement);
        Assert.False(Has(tree.Root, PseudoStates.Focus));
    }

    // The setter.

    /// <summary>The setter drops the owner, the hover, and the active state of an element outside the scope.</summary>
    [Fact]
    public void TheSetterDropsEachStateOutsideTheScope()
    {
        PointerTree tree = BuildTree(nameof(TheSetterDropsEachStateOutsideTheScope), out _);
        tree.Context.PushEvent(PointerTree.Down(OverLeft, PointerButton.Left));
        tree.Settle();
        Assert.Equal(PseudoStates.Hover | PseudoStates.Active | PseudoStates.Focus, tree.Left.States);

        tree.Context.InputScope = tree.Right;

        Assert.Equal(PseudoStates.None, tree.Left.States);
        Assert.Null(tree.Context.FocusedElement);
        Assert.Null(tree.Context.PointerHit);
        Assert.Null(tree.Context.ActiveElement);
    }

    /// <summary>The setter keeps the owner, the hover, and the active state of an element in the scope.</summary>
    [Fact]
    public void TheSetterKeepsEachStateInsideTheScope()
    {
        PointerTree tree = BuildTree(nameof(TheSetterKeepsEachStateInsideTheScope), out _);
        tree.Context.PushEvent(PointerTree.Down(OverInner, PointerButton.Left));
        tree.Settle();

        tree.Context.InputScope = tree.Right;
        Assert.Equal(PseudoStates.Hover | PseudoStates.Active | PseudoStates.Focus, tree.Inner.States);

        // The element of the scope itself counts as inside.
        tree.Context.InputScope = tree.Inner;
        Assert.Equal(PseudoStates.Hover | PseudoStates.Active | PseudoStates.Focus, tree.Inner.States);

        // A null value clears nothing.
        tree.Context.InputScope = null;
        Assert.Equal(PseudoStates.Hover | PseudoStates.Active | PseudoStates.Focus, tree.Inner.States);
        Assert.Same(tree.Inner, tree.Context.FocusedElement);
        Assert.Same(tree.Inner, tree.Context.PointerHit);
        Assert.Same(tree.Inner, tree.Context.ActiveElement);
    }

    /// <summary>
    /// A click handler sets the scope in the walk of the release. The button gets one click and keeps no active state,
    /// and its next click is normal.
    /// </summary>
    [Fact]
    public void ASetInAClickLeavesNoStuckState()
    {
        WidgetTree tree = new();
        tree.Settle();
        int clicks = 0;
        tree.Button.Clicked = _ =>
        {
            clicks++;
            tree.Context.InputScope = tree.Other;
        };

        Click(tree.Context, WidgetTree.OverButton);
        Assert.Equal(1, clicks);
        Assert.Equal(PseudoStates.None, tree.Button.States);
        Assert.Null(tree.Context.ActiveElement);

        // A release with no press gives no second click.
        tree.Context.PushEvent(PointerTree.Up(WidgetTree.OverButton, PointerButton.Left));
        tree.Settle();
        Assert.Equal(1, clicks);

        tree.Context.InputScope = null;
        Click(tree.Context, WidgetTree.OverButton);
        Assert.Equal(2, clicks);
        Assert.False(Has(tree.Button, PseudoStates.Active));
        Assert.Null(tree.Context.ActiveElement);
    }

    /// <summary>A press handler sets the scope. The release gives no click, and the next click is normal.</summary>
    [Fact]
    public void ASetInAPressGivesNoClick()
    {
        WidgetTree tree = new();
        tree.Settle();
        int clicks = 0;
        tree.Button.Clicked = _ => clicks++;
        tree.Button.OnPointerDown = (ref PointerEvent e) => tree.Context.InputScope = tree.Other;

        Click(tree.Context, WidgetTree.OverButton);
        Assert.Equal(0, clicks);
        Assert.False(Has(tree.Button, PseudoStates.Active));
        Assert.Null(tree.Context.ActiveElement);

        tree.Button.OnPointerDown = null;
        tree.Context.InputScope = null;
        Click(tree.Context, WidgetTree.OverButton);
        Assert.Equal(1, clicks);
    }

    /// <summary>A set during a slider drag ends the drag: a later move changes no value.</summary>
    [Fact]
    public void ASetDuringASliderDragEndsTheDrag()
    {
        SliderTree tree = new();
        tree.Settle();
        tree.Context.PushEvent(PointerTree.Down(SliderTree.At(20f), PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(SliderTree.At(40f)));
        tree.Settle();
        float value = tree.Slider.Value;
        Assert.Equal(40f, value, 0.01f);

        tree.Context.InputScope = tree.Other;
        Assert.False(Has(tree.Slider, PseudoStates.Active));

        // One move on the slider and one move off it, which the capture took before.
        tree.Context.PushEvent(PointerTree.Move(SliderTree.At(80f)));
        tree.Context.PushEvent(PointerTree.Move(SliderTree.PastRight));
        tree.Context.PushEvent(PointerTree.Up(SliderTree.At(60f), PointerButton.Left));
        tree.Settle();
        Assert.Equal(value, tree.Slider.Value);
        Assert.Null(tree.Context.ActiveElement);

        // A new drag works after the scope ends.
        tree.Context.InputScope = null;
        tree.Context.PushEvent(PointerTree.Down(SliderTree.At(10f), PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(SliderTree.At(70f)));
        tree.Settle();
        Assert.Equal(70f, tree.Slider.Value, 0.01f);
    }

    /// <summary>
    /// The button of the old press stays down after the set. A press of a second button in the scope is then a chord, so
    /// it gives no click. After both releases, a click in the scope works.
    /// </summary>
    [Fact]
    public void ASecondButtonAfterASetInAPressIsAChord()
    {
        WidgetTree tree = new();
        Button inside = new(new Button.CreateInfo()) { Name = "inside" };
        inside.Inline.Width = 100;
        inside.Inline.Height = 100;
        tree.Other.Children.Add(inside);
        tree.Settle();
        int clicks = 0;
        inside.Clicked = _ => clicks++;

        tree.Context.PushEvent(PointerTree.Down(WidgetTree.OverButton, PointerButton.Right));
        tree.Settle();
        tree.Context.InputScope = tree.Other;

        Click(tree.Context, WidgetTree.OverOther);
        Assert.Equal(0, clicks);

        tree.Context.PushEvent(PointerTree.Up(WidgetTree.OverOther, PointerButton.Right));
        tree.Settle();
        Assert.Null(tree.Context.ActiveElement);
        Assert.False(Has(inside, PseudoStates.Active));

        Click(tree.Context, WidgetTree.OverOther);
        Assert.Equal(1, clicks);
    }

    // The stale rule.

    /// <summary>A hidden owner passes the focus to the first shown element of the scope.</summary>
    [Fact]
    public void AHiddenOwnerPassesTheFocusToTheFirstShownElement()
    {
        PointerTree tree = BuildTree(nameof(AHiddenOwnerPassesTheFocusToTheFirstShownElement), out Element second);
        tree.Context.InputScope = tree.Right;
        Assert.True(tree.Context.SetFocus(tree.Inner));

        tree.Inner.Inline.Display = Display.None;
        tree.Settle();
        Assert.Same(tree.Inner, tree.Context.FocusedElement);
        tree.Settle();
        Assert.Same(second, tree.Context.FocusedElement);
        Assert.True(Has(second, PseudoStates.Focus));
        Assert.False(Has(tree.Inner, PseudoStates.Focus));

        // With no scope, a hidden owner clears.
        tree.Context.InputScope = null;
        second.Inline.Display = Display.None;
        tree.Settle();
        tree.Settle();
        Assert.Null(tree.Context.FocusedElement);
    }

    /// <summary>A disabled owner clears. The focus does not go to another element of the scope.</summary>
    [Fact]
    public void ADisabledOwnerClears()
    {
        PointerTree tree = BuildTree(nameof(ADisabledOwnerClears), out _);
        tree.Context.InputScope = tree.Right;
        Assert.True(tree.Context.SetFocus(tree.Inner));

        tree.Inner.States |= PseudoStates.Disabled;
        tree.Settle();

        Assert.Null(tree.Context.FocusedElement);
    }

    /// <summary>A removed owner clears. The focus does not go to another element of the scope.</summary>
    [Fact]
    public void ARemovedOwnerClears()
    {
        PointerTree tree = BuildTree(nameof(ARemovedOwnerClears), out _);
        tree.Context.InputScope = tree.Right;
        Assert.True(tree.Context.SetFocus(tree.Inner));

        tree.Right.Children.Remove(tree.Inner);
        tree.Settle();

        Assert.Null(tree.Context.FocusedElement);
        Assert.False(Has(tree.Inner, PseudoStates.Focus));
    }

    // The gate.

    /// <summary>
    /// The gate gives two true values at the set, with no pointer event and no owner. The next update empties the
    /// pointer and the keys of the game view and keeps the gamepad slot. The end of the scope opens the gate again.
    /// </summary>
    [Fact]
    public void TheGateHoldsThePointerAndTheKeyboard()
    {
        PointerTree tree = BuildTree(nameof(TheGateHoldsThePointerAndTheKeyboard), out _);
        tree.Context.InputScope = tree.Right;
        Assert.Null(tree.Context.PointerHit);
        Assert.Null(tree.Context.FocusedElement);
        Assert.True(tree.Context.RoutingGate.PointerOverUi);
        Assert.True(tree.Context.RoutingGate.KeyboardFocusInUi);

        tree.Context.SetGamepad(0, new UiGamepadState(UiGamepadButtons.A, [0.5f, 0f, 0f, 0f, 0f, 0f]));
        tree.Context.PushEvent(PointerTree.Down(OverNothing, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Key(UiEventType.KeyDown, LetterA, UiModifiers.None));
        tree.Settle();

        Assert.Equal(OverNothing, tree.Context.Input.Pointer.Position);
        Assert.True(tree.Context.Input.Buttons.IsDown(PointerButton.Left));
        Assert.True(tree.Context.Input.Keys.IsDown(LetterA));
        Assert.True(float.IsNaN(tree.Context.GameInput.Pointer.Position.X));
        Assert.False(tree.Context.GameInput.Buttons.IsDown(PointerButton.Left));
        Assert.False(tree.Context.GameInput.Buttons.WasPressed(PointerButton.Left));
        Assert.False(tree.Context.GameInput.Keys.IsDown(LetterA));
        Assert.False(tree.Context.GameInput.Keys.WasPressed(LetterA));
        Assert.True(tree.Context.GameInput.Gamepad(0).Connected);
        Assert.Equal(UiGamepadButtons.A, tree.Context.GameInput.Gamepad(0).Buttons);

        tree.Context.InputScope = null;
        Assert.False(tree.Context.RoutingGate.PointerOverUi);
        Assert.False(tree.Context.RoutingGate.KeyboardFocusInUi);
        tree.Settle();
        Assert.Equal(OverNothing, tree.Context.GameInput.Pointer.Position);
        Assert.True(tree.Context.GameInput.Keys.IsDown(LetterA));
    }

    // The active rule.

    /// <summary>A scope that is in no tree, or in the tree of another context, restricts nothing.</summary>
    /// <param name="otherContext">True when the scope is a root of another context.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AScopeOutsideTheTreeRestrictsNothing(bool otherContext)
    {
        PointerTree tree = BuildTree(nameof(AScopeOutsideTheTreeRestrictsNothing) + otherContext, out _);
        Element scope = new();
        if (otherContext)
        {
            new UiContext().AddRoot(scope);
        }

        Assert.True(tree.Context.SetFocus(tree.Left));
        tree.Context.InputScope = scope;

        Assert.Same(scope, tree.Context.InputScope);
        Assert.Same(tree.Left, tree.Context.FocusedElement);
        AssertNoRestriction(tree);
    }

    /// <summary>
    /// A scope that leaves the tree restricts nothing. When it comes back, it is active again, and the next drain clears
    /// the owner outside it.
    /// </summary>
    [Fact]
    public void AScopeThatLeavesRestrictsNothingUntilItComesBack()
    {
        PointerTree tree = BuildTree(nameof(AScopeThatLeavesRestrictsNothingUntilItComesBack), out _);
        tree.Context.InputScope = tree.Right;
        tree.Root.Children.Remove(tree.Right);
        AssertNoRestriction(tree);

        Assert.True(tree.Context.SetFocus(tree.Left));
        tree.Root.Children.Add(tree.Right);
        Assert.True(tree.Context.RoutingGate.KeyboardFocusInUi);
        tree.Settle();
        Assert.Null(tree.Context.FocusedElement);
        Assert.False(tree.Context.SetFocus(tree.Left));
        Assert.True(tree.Context.SetFocus(tree.Inner));
    }

    /// <summary>A null value ends the restriction, and the owner of the scope stays.</summary>
    [Fact]
    public void ANullScopeRestrictsNothing()
    {
        PointerTree tree = BuildTree(nameof(ANullScopeRestrictsNothing), out Element second);
        Assert.Null(tree.Context.InputScope);
        tree.Context.InputScope = tree.Right;
        Assert.True(tree.Context.SetFocus(second));

        tree.Context.InputScope = null;
        Assert.Same(second, tree.Context.FocusedElement);

        // The wrap after the last element goes to the first element of the roots again.
        tree.Context.FocusNext();
        Assert.Same(tree.Left, tree.Context.FocusedElement);
        AssertNoRestriction(tree);
    }

    /// <summary>Checks that SetFocus, Tab, a press, and the gate work on the full tree.</summary>
    private static void AssertNoRestriction(PointerTree tree)
    {
        UiContext context = tree.Context;
        context.ClearFocus();
        Assert.False(context.RoutingGate.PointerOverUi);
        Assert.False(context.RoutingGate.KeyboardFocusInUi);

        context.FocusNext();
        Assert.Same(tree.Left, context.FocusedElement);
        context.ClearFocus();
        Assert.True(context.SetFocus(tree.Left));

        Click(context, OverNothing);
        Assert.Null(context.FocusedElement);
        Click(context, OverLeft);
        Assert.Same(tree.Left, context.FocusedElement);
    }

    // The allocation gate.

    /// <summary>
    /// A step in a scope of 120 slots allocates 0 bytes after warm-up: the set, two Tab keys, a Shift+Tab, a press over
    /// nothing, the search methods, the gate, and the end of the scope.
    /// </summary>
    [Fact]
    public void ATabWalkInAScopeAllocatesNothingAfterWarmUp()
    {
        ThousandElementTree tree = ThousandElementTree.Build();
        UiContext context = tree.Context;
        context.Update(0f);
        Element grid = tree.GridSlot.Parent!;
        for (int i = 0; i < grid.Children.Count; i++)
        {
            grid.Children[i].IsFocusable = true;
        }

        // The step does real work: its end owner is the second slot, and the gate is closed in the scope.
        Assert.True(RunSteps(context, grid, WarmUpRounds));
        Assert.Same(grid.Children[1], context.FocusedElement);

        AllocationGate.ReleaseAllocationContext();
        long before = GC.GetAllocatedBytesForCurrentThread();
        bool gated = RunSteps(context, grid, Iterations);
        long after = GC.GetAllocatedBytesForCurrentThread();

        Assert.Equal(0L, after - before);
        Assert.True(gated);
        Assert.Same(grid.Children[1], context.FocusedElement);
    }

    /// <summary>The measured body. It uses no lambda, no boxing, no string, and no Assert.</summary>
    private static bool RunSteps(UiContext context, Element scope, int steps)
    {
        bool gated = true;
        for (int i = 0; i < steps; i++)
        {
            context.ClearFocus();
            context.InputScope = scope;

            // The Tab keys go to slot 0, slot 1, and back to slot 0. The press over nothing keeps slot 0.
            context.PushEvent(PointerTree.Tab(shift: false));
            context.PushEvent(PointerTree.Tab(shift: false));
            context.PushEvent(PointerTree.Tab(shift: true));
            context.PushEvent(PointerTree.Down(new float2(-10f, -10f), PointerButton.Left));
            context.PushEvent(PointerTree.Up(new float2(-10f, -10f), PointerButton.Left));
            context.Update(0.016f);

            // The wrap back to the last slot, and two steps forward to slot 1.
            context.FocusPrevious();
            context.FocusNext();
            context.FocusNext();

            UiRoutingGate gate = context.RoutingGate;
            gated &= gate.PointerOverUi && gate.KeyboardFocusInUi;
            context.InputScope = null;
        }

        return gated;
    }
}
