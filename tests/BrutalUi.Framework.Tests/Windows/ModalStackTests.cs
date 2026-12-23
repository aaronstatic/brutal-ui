using System;
using Brutal.Numerics;
using BrutalUi.Core;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The tests of stacked modal windows in <see cref="WindowManager"/>: the focus of each dialog, the place of the
/// blocker between two dialogs, and the rule that a mode hides a dialog and brings it back with its focus.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="TwoStacks"/> builds the mode <c>play</c> with <c>a</c> and <c>b</c> open, the modal <c>m</c> at
/// (300, 200), and the modal <c>n</c> at (350, 250), both shown, in the layer order <c>a, b, m, blocker, n</c>. The
/// focus sits on <c>n</c>'s first button, and <c>m</c> holds its second button as its saved focus. The base focus is
/// the button of the <c>play</c> panel.
/// </para>
/// <para>
/// The point (320, 240) sits in the content area of <c>m</c> and left of <c>n</c>. The blocker has no name, so
/// <see cref="WindowScene.LayerNames"/> leaves it out of the text. The helpers read the blocker through the class
/// <c>window-blocker</c>.
/// </para>
/// </remarks>
public sealed class ModalStackTests
{
    /// <summary>The class of the blocker element.</summary>
    private static readonly ClassId s_blocker = ClassName.Intern("window-blocker");

    /// <summary>Case 1 of the focus table: the close of the only modal window gives the base focus back and ends the scope.</summary>
    [Fact]
    public void TheCloseOfTheOnlyModalWindowGivesTheBaseFocusBack()
    {
        WindowScene scene = BaseScene();
        scene.AddModal("m"u8, "m.panel"u8, new float2(300f, 200f));
        Assert.True(scene.Context.SetFocus(scene.PlayButton));

        scene.Windows.Open("m"u8);
        scene.Settle();
        scene.Windows.Close("m"u8);

        Assert.Null(scene.Context.InputScope);
        Assert.Same(scene.PlayButton, scene.Context.FocusedElement);
        Assert.False(scene.Windows.HasModal);
        Assert.Equal(-1, BlockerIndex(scene));
    }

    /// <summary>Case 2 of the focus table: the close of the top of two moves the scope down and returns the saved focus.</summary>
    [Fact]
    public void TheCloseOfTheTopOfTwoReturnsTheSavedFocusToTheLowerOne()
    {
        WindowScene scene = TwoStacks(out ContentFactory m, out _);

        scene.Windows.Close("n"u8);

        Assert.True(scene.Windows.HasModal);
        Assert.Same(scene.Windows.GetChrome("m"u8), scene.Context.InputScope);
        Assert.Same(m.Second, scene.Context.FocusedElement);

        scene.Settle();

        Assert.Same(m.Second, scene.Context.FocusedElement);
    }

    /// <summary>
    /// Case 3 of the focus table: the close of the lower of two changes no focus, and the base focus stays for the
    /// close of the top.
    /// </summary>
    [Fact]
    public void TheCloseOfTheLowerOfTwoKeepsTheTopAndTheBaseFocus()
    {
        WindowScene scene = TwoStacks(out _, out ContentFactory n);
        Assert.True(scene.Context.SetFocus(n.Second!));

        scene.Windows.Close("m"u8);
        scene.Settle();

        Assert.True(scene.Windows.HasModal);
        Assert.False(scene.Windows.IsOpen("m"u8));
        Assert.Same(scene.Windows.GetChrome("n"u8), scene.Context.InputScope);
        Assert.Same(n.Second, scene.Context.FocusedElement);

        scene.Windows.Close("n"u8);

        Assert.Null(scene.Context.InputScope);
        Assert.Same(scene.PlayButton, scene.Context.FocusedElement);
    }

    /// <summary>Case 4 of the focus table: a raise of the lower dialog saves the focus of the top and takes its own back.</summary>
    [Fact]
    public void ARaiseOfTheLowerDialogSwapsTheSavedFocusOfTheTwoDialogs()
    {
        WindowScene scene = TwoStacks(out ContentFactory m, out ContentFactory n);
        Assert.True(scene.Context.SetFocus(n.Second!));

        scene.Windows.Open("m"u8);
        scene.Settle();

        Assert.Same(scene.Windows.GetChrome("m"u8), scene.Context.InputScope);
        Assert.Same(m.Second, scene.Context.FocusedElement);
        Assert.Equal("abnm", scene.LayerNames());
        Assert.Equal(3, BlockerIndex(scene));

        scene.Windows.Open("n"u8);
        scene.Settle();

        Assert.Same(scene.Windows.GetChrome("n"u8), scene.Context.InputScope);
        Assert.Same(n.Second, scene.Context.FocusedElement);
        Assert.Equal("abmn", scene.LayerNames());
    }

    /// <summary>Case 5 of the focus table: a mode hides the top like a close and returns it with its saved focus.</summary>
    [Fact]
    public void AModeHideAndReturnKeepsTheSavedFocus()
    {
        WindowScene scene = BaseScene();
        ContentFactory m = scene.AddModal("m"u8, "m.panel"u8, new float2(300f, 200f));
        ContentFactory n = scene.AddModal("n"u8, "n.panel"u8, new float2(350f, 250f), [new WindowMode("play"u8)]);
        Assert.True(scene.Context.SetFocus(scene.PlayButton));
        scene.Windows.Open("m"u8);
        scene.Settle();
        Assert.True(scene.Context.SetFocus(m.Second!));
        scene.Windows.Open("n"u8);
        scene.Settle();
        Assert.True(scene.Context.SetFocus(n.Second!));

        scene.Ui.SetMode("map"u8);
        scene.Settle();

        Assert.True(scene.Windows.IsOpen("n"u8));
        Assert.False(scene.Windows.IsShown("n"u8));
        Assert.True(scene.Windows.HasModal);
        Assert.Same(scene.Windows.GetChrome("m"u8), scene.Context.InputScope);
        Assert.Same(m.Second, scene.Context.FocusedElement);
        Assert.Equal("abm", scene.LayerNames());
        Assert.Equal(2, BlockerIndex(scene));

        scene.Ui.SetMode("play"u8);
        scene.Settle();

        Assert.True(scene.Windows.IsShown("n"u8));
        Assert.Same(scene.Windows.GetChrome("n"u8), scene.Context.InputScope);
        Assert.Same(n.Second, scene.Context.FocusedElement);
        Assert.Equal("abmn", scene.LayerNames());
        Assert.Equal(3, BlockerIndex(scene));
    }

    /// <summary>The blocker of two dialogs sits directly below the top and above the lower one.</summary>
    [Fact]
    public void TheBlockerSitsBelowTheTopAndAboveTheLowerDialog()
    {
        WindowScene scene = TwoStacks(out _, out _);
        Element layer = Layer(scene);

        Assert.Equal(5, layer.Children.Count);
        Assert.Equal(3, BlockerIndex(scene));
        Assert.Same(scene.Windows.GetChrome("m"u8), layer.Children[2]);
        Assert.Same(scene.Windows.GetChrome("n"u8), layer.Children[4]);
        Assert.Equal("abmn", scene.LayerNames());
    }

    /// <summary>A click on the lower dialog hits the blocker: no press, no raise, and no unhandled input.</summary>
    [Fact]
    public void AClickOnTheLowerDialogDoesNothing()
    {
        WindowScene scene = TwoStacks(out ContentFactory m, out ContentFactory n);
        int presses = 0;
        int unhandled = 0;
        m.Last!.OnPointerDown = (ref PointerEvent _) => presses++;
        scene.Context.OnUnhandledInput = (_, _, _, _) => unhandled++;

        scene.Click(new float2(320f, 240f));
        scene.Settle();

        Assert.Equal(0, presses);
        Assert.Equal(0, unhandled);
        Assert.Equal("abmn", scene.LayerNames());
        Assert.True(scene.Windows.IsShown("m"u8));
        Assert.Same(n.First, scene.Context.FocusedElement);
    }

    /// <summary>A close discards the saved focus, so the next open of the window starts at the first element again.</summary>
    [Fact]
    public void AWindowThatClosesAndOpensAgainStartsAtTheFirstElement()
    {
        WindowScene scene = TwoStacks(out ContentFactory m, out _);

        scene.Windows.Close("n"u8);
        Assert.Same(m.Second, scene.Context.FocusedElement);

        scene.Windows.Close("m"u8);
        Assert.Same(scene.PlayButton, scene.Context.FocusedElement);

        scene.Windows.Open("m"u8);
        scene.Settle();

        Assert.Same(scene.Windows.GetChrome("m"u8), scene.Context.InputScope);
        Assert.Same(m.First, scene.Context.FocusedElement);
    }

    /// <summary>A lower dialog that lost its focus before the next dialog opened gets no focus back (A7).</summary>
    [Fact]
    public void ALowerDialogWithNoFocusGetsNoneBack()
    {
        WindowScene scene = BaseScene();
        ContentFactory m = scene.AddModal("m"u8, "m.panel"u8, new float2(300f, 200f));
        ContentFactory n = scene.AddModal("n"u8, "n.panel"u8, new float2(350f, 250f));
        Assert.True(scene.Context.SetFocus(scene.PlayButton));
        scene.Windows.Open("m"u8);
        scene.Settle();
        Assert.True(scene.Context.SetFocus(m.Second!));
        m.Second!.Parent!.Children.Remove(m.Second!);
        scene.Settle();
        Assert.Null(scene.Context.FocusedElement);

        scene.Windows.Open("n"u8);
        scene.Settle();
        Assert.Same(n.First, scene.Context.FocusedElement);

        scene.Windows.Close("n"u8);
        scene.Settle();

        Assert.Same(scene.Windows.GetChrome("m"u8), scene.Context.InputScope);
        Assert.Null(scene.Context.FocusedElement);
        Assert.False(scene.Context.SetFocus(scene.PlayButton));
        Assert.True(scene.Context.SetFocus(m.First!));
        Assert.Same(m.First, scene.Context.FocusedElement);
    }

    /// <summary>The saved element of a lower dialog that left the tree gets no focus back (A7).</summary>
    [Fact]
    public void ALowerDialogWhoseSavedElementLeftTheTreeGetsNoneBack()
    {
        WindowScene scene = TwoStacks(out ContentFactory m, out _);

        m.Second!.Parent!.Children.Remove(m.Second!);
        scene.Windows.Close("n"u8);
        scene.Settle();

        Assert.True(scene.Windows.HasModal);
        Assert.Same(scene.Windows.GetChrome("m"u8), scene.Context.InputScope);
        Assert.Null(scene.Context.FocusedElement);
    }

    /// <summary>The mode rule: the change hides the dialog, the panel takes a click, and the return brings the focus back.</summary>
    [Fact]
    public void AModeChangeHidesTheDialogAndThePanelTakesAClick()
    {
        WindowScene scene = BaseScene();
        ContentFactory m = scene.AddModal("m"u8, "m.panel"u8, new float2(300f, 200f), [new WindowMode("play"u8)]);
        Assert.True(scene.Context.SetFocus(scene.PlayButton));
        scene.Windows.Open("m"u8);
        scene.Settle();
        Assert.True(scene.Context.SetFocus(m.Second!));

        scene.Ui.SetMode("map"u8);
        scene.Settle();

        Assert.False(scene.Windows.IsShown("m"u8));
        Assert.True(scene.Windows.IsOpen("m"u8));
        Assert.False(scene.Windows.HasModal);
        Assert.Null(scene.Context.InputScope);
        Assert.Equal(-1, BlockerIndex(scene));
        Assert.Equal(2, Layer(scene).Children.Count);

        Button mapButton = MapPanelButton(scene);
        int clicks = 0;
        mapButton.Clicked = _ => clicks++;
        scene.Click(WindowScene.OverPanelButton);

        Assert.Equal(1, clicks);
        Assert.Same(mapButton, scene.Context.FocusedElement);

        scene.Ui.SetMode("play"u8);
        scene.Settle();

        Assert.True(scene.Windows.HasModal);
        Assert.Same(scene.Windows.GetChrome("m"u8), scene.Context.InputScope);
        Assert.Same(m.Second, scene.Context.FocusedElement);
    }

    /// <summary>
    /// The documented limit of the focus rule: a mode hide of the last dialog ends the return of the base focus. The
    /// mode swap takes the panel out of the tree, so the later close finds no base element and gives no focus back.
    /// </summary>
    [Fact]
    public void AModeHideOfTheLastDialogEndsTheReturnOfTheBaseFocus()
    {
        WindowScene scene = BaseScene();
        ContentFactory m = scene.AddModal("m"u8, "m.panel"u8, new float2(300f, 200f), [new WindowMode("play"u8)]);
        Assert.True(scene.Context.SetFocus(scene.PlayButton));
        scene.Windows.Open("m"u8);
        scene.Settle();

        scene.Ui.SetMode("map"u8);
        scene.Settle();

        Assert.True(scene.Windows.IsOpen("m"u8));
        Assert.False(scene.Windows.IsShown("m"u8));
        Assert.False(scene.Windows.HasModal);
        Assert.Null(scene.Context.FocusedElement);

        scene.Ui.SetMode("play"u8);
        scene.Settle();

        Assert.True(scene.Windows.IsShown("m"u8));
        Assert.Same(m.First, scene.Context.FocusedElement);

        scene.Windows.Close("m"u8);
        scene.Settle();

        // Pin the limit: the close gives no focus back. The button is in the tree and shown, so it could take one.
        Assert.Null(scene.Context.FocusedElement);
        Assert.True(scene.Context.SetFocus(scene.PlayButton));
    }

    /// <summary>A modal open in a mode the window does not list blocks nothing, and its mode gives it the first focus.</summary>
    [Fact]
    public void AnOpenInAnUnlistedModeBlocksNothingUntilItsModeStarts()
    {
        WindowScene scene = BaseScene();
        scene.Ui.SetMode("map"u8);
        scene.Settle();
        ContentFactory n = scene.AddModal("n"u8, "n.panel"u8, new float2(350f, 250f), [new WindowMode("play"u8)]);
        int presses = 0;
        scene.A.Last!.OnPointerDown = (ref PointerEvent _) => presses++;

        scene.Windows.Open("n"u8);
        scene.Settle();

        Assert.True(scene.Windows.IsOpen("n"u8));
        Assert.False(scene.Windows.IsShown("n"u8));
        Assert.False(scene.Windows.HasModal);
        Assert.Null(scene.Context.InputScope);
        Assert.Equal(-1, BlockerIndex(scene));
        Assert.Null(scene.Context.FocusedElement);

        scene.Click(WindowScene.OverContentOfA);

        Assert.Equal(1, presses);

        scene.Ui.SetMode("play"u8);
        scene.Settle();

        Assert.True(scene.Windows.IsShown("n"u8));
        Assert.True(scene.Windows.HasModal);
        Assert.Same(scene.Windows.GetChrome("n"u8), scene.Context.InputScope);
        Assert.Same(n.First, scene.Context.FocusedElement);
        Assert.Equal(2, BlockerIndex(scene));
        presses = 0;
        scene.Click(WindowScene.OverContentOfA);
        Assert.Equal(0, presses);
    }

    /// <summary>Applies the mode <c>play</c> and opens <c>a</c> and <c>b</c>.</summary>
    /// <returns>The scene with the two plain windows shown.</returns>
    private static WindowScene BaseScene()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        return scene;
    }

    /// <summary>
    /// Builds <see cref="BaseScene"/>, registers the modals <c>m</c> and <c>n</c> with no mode list, opens <c>m</c>,
    /// moves the focus to <c>m</c>'s second button, opens <c>n</c>, and settles. The focus sits on <c>n</c>'s first
    /// button, and <c>m</c> holds its second button as the saved focus.
    /// </summary>
    /// <param name="m">The content factory of <c>m</c>.</param>
    /// <param name="n">The content factory of <c>n</c>.</param>
    /// <returns>The scene with the two modal windows shown.</returns>
    private static WindowScene TwoStacks(out ContentFactory m, out ContentFactory n)
    {
        WindowScene scene = BaseScene();
        m = scene.AddModal("m"u8, "m.panel"u8, new float2(300f, 200f));
        n = scene.AddModal("n"u8, "n.panel"u8, new float2(350f, 250f));
        Assert.True(scene.Context.SetFocus(scene.PlayButton));
        scene.Windows.Open("m"u8);
        scene.Settle();
        Assert.True(scene.Context.SetFocus(m.Second!));
        scene.Windows.Open("n"u8);
        scene.Settle();
        return scene;
    }

    /// <summary>Gives the window layer through the parent of the open window <c>a</c>.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The layer.</returns>
    /// <exception cref="InvalidOperationException">The window <c>a</c> is not in the layer.</exception>
    private static Element Layer(WindowScene scene)
    {
        return scene.Windows.GetChrome("a"u8).Parent
            ?? throw new InvalidOperationException("The window a is not in the layer.");
    }

    /// <summary>Gives the index of the blocker in the layer of the scene, or -1 when the layer holds none.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The child index.</returns>
    private static int BlockerIndex(WindowScene scene)
    {
        Element layer = Layer(scene);
        for (int i = 0; i < layer.Children.Count; i++)
        {
            if (layer.Children[i].Classes.Contains(s_blocker))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Gives the button of the panel of the mode <c>map</c>, which the layout <c>tall</c> shows.</summary>
    /// <param name="scene">The scene in the mode <c>map</c>, after one settle.</param>
    /// <returns>The button.</returns>
    /// <exception cref="InvalidOperationException">The layout holds no slot or the slot holds no panel.</exception>
    private static Button MapPanelButton(WindowScene scene)
    {
        SlotContainer slot = SlotContainer.Find(scene.TallRoot, "main"u8)
            ?? throw new InvalidOperationException("The tall layout holds no slot main.");
        if (slot.Children.Count == 0 || slot.Children[0].Children.Count == 0)
        {
            throw new InvalidOperationException("The slot main holds no panel button.");
        }

        return (Button)slot.Children[0].Children[0];
    }
}
