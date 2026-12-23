using System;
using Brutal.Numerics;
using BrutalUi.Core;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The tests of the keyboard focus and the routing gate of a modal window in <see cref="WindowManager"/>: the first
/// focus, the trap, the return of the focus, and the input that the game gets.
/// </summary>
/// <remarks>
/// <para>
/// Each test starts from <see cref="NewScene"/>: the mode <c>play</c> with the windows <c>a</c> and <c>b</c> open, and the
/// closed modal window <c>m</c> at (300, 200). The content of <c>m</c> holds the buttons
/// <see cref="ContentFactory.First"/> and <see cref="ContentFactory.Second"/>.
/// </para>
/// <para>
/// The events have no target, so the hit test, the click focus, the key route, and the stale rules of the context take
/// part. GLFW codes: W 87, Enter 257, Tab 258, F4 293.
/// </para>
/// </remarks>
public sealed class ModalFocusTests
{
    /// <summary>The GLFW key code of the W key.</summary>
    private const int WKey = 87;

    /// <summary>The GLFW key code of the main Enter key.</summary>
    private const int EnterKey = 257;

    /// <summary>The GLFW key code of the Tab key.</summary>
    private const int TabKey = 258;

    /// <summary>The GLFW key code of the F4 key.</summary>
    private const int F4Key = 293;

    /// <summary>The class of the sheet rule that hides an element.</summary>
    private static readonly ClassId s_gone = ClassName.Intern("modal-focus-gone");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheOpenGivesTheFocusToTheFirstElementOfTheContent(bool closable)
    {
        WindowScene scene = NewScene(out ContentFactory m, closable);

        scene.Windows.Open("m"u8);

        Assert.NotNull(m.First);
        Assert.Same(m.First, scene.Context.FocusedElement);

        scene.Settle();
        scene.Settle();

        Assert.Same(m.First, scene.Context.FocusedElement);
        Assert.NotEqual(PseudoStates.None, m.First.States & PseudoStates.Focus);
    }

    [Fact]
    public void WithNoFocusableContentTheCloseButtonGetsTheFocus()
    {
        WindowScene scene = NewScene(out ContentFactory m);
        m.ModalContent = false;

        scene.Windows.Open("m"u8);
        scene.Settle();
        scene.Settle();

        Assert.Same(scene.Windows.GetChrome("m"u8).CloseButton, scene.Context.FocusedElement);
    }

    [Fact]
    public void WithNoFocusableElementNoElementHoldsTheFocusAndTheTrapStands()
    {
        WindowScene scene = NewScene(out ContentFactory m, closable: false);
        m.ModalContent = false;
        Assert.True(scene.Context.SetFocus(scene.PlayButton));

        scene.Windows.Open("m"u8);
        scene.Settle();
        scene.Settle();

        Assert.Null(scene.Context.FocusedElement);

        PressKey(scene, TabKey);
        scene.Settle();

        Assert.Null(scene.Context.FocusedElement);
        Assert.False(scene.Context.SetFocus(scene.PlayButton));

        scene.Windows.Close("m"u8);

        Assert.Same(scene.PlayButton, scene.Context.FocusedElement);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhenASheetHidesTheFirstElementAShownElementOfTheWindowGetsTheFocus(bool closable)
    {
        WindowScene scene = NewScene(out ContentFactory m, closable);
        scene.Context.AddSheet(new StyleSheet.Builder()
            .Add(Selector.ForClass(s_gone), new StyleProperties { Display = Display.None })
            .Build());

        // The factory runs in the open, so the class joins between the open and the first style pass.
        scene.Windows.Open("m"u8);
        m.First!.Classes.Add(s_gone);
        scene.Settle();
        scene.Settle();

        // The close button comes before the content in the tree. A window with no close button gives the second button.
        Element expected = closable ? scene.Windows.GetChrome("m"u8).CloseButton : m.Second!;
        Assert.Same(expected, scene.Context.FocusedElement);
    }

    [Fact]
    public void EnterRightAfterTheOpenClicksTheFirstElementAndDoesNotCloseTheWindow()
    {
        WindowScene scene = NewScene(out ContentFactory m);
        scene.Windows.Open("m"u8);
        int clicks = 0;
        m.First!.Clicked = _ => clicks++;

        PressKey(scene, EnterKey);
        scene.Settle();

        Assert.Equal(1, clicks);
        Assert.True(scene.Windows.IsShown("m"u8));
        Assert.Same(m.First, scene.Context.FocusedElement);
    }

    [Fact]
    public void TabAndShiftTabStayInTheWindow()
    {
        WindowScene scene = OpenScene(out ContentFactory m);
        Button close = scene.Windows.GetChrome("m"u8).CloseButton;
        Element?[] forward = [m.Second, close, m.First, m.Second];
        Element?[] backward = [m.First, close, m.Second, m.First];

        foreach (Element? expected in forward)
        {
            PressKey(scene, TabKey);
            scene.Settle();
            Assert.Same(expected, scene.Context.FocusedElement);
        }

        foreach (Element? expected in backward)
        {
            PressKey(scene, TabKey, UiModifiers.Shift);
            scene.Settle();
            Assert.Same(expected, scene.Context.FocusedElement);
        }
    }

    [Fact]
    public void SetFocusOutsideTheWindowGivesFalseAndKeepsTheFocus()
    {
        WindowScene scene = OpenScene(out ContentFactory m);

        Assert.False(scene.Context.SetFocus(scene.PlayButton));
        Assert.Same(m.First, scene.Context.FocusedElement);

        Assert.True(scene.Context.SetFocus(m.Second!));
        Assert.Same(m.Second, scene.Context.FocusedElement);
    }

    [Theory]
    [InlineData("panel")]
    [InlineData("window")]
    [InlineData("empty")]
    public void APressOnTheBlockerKeepsTheFocus(string spot)
    {
        WindowScene scene = OpenScene(out ContentFactory m);
        Assert.True(scene.Context.SetFocus(m.Second!));

        scene.Click(spot switch
        {
            "panel" => WindowScene.OverPanelButton,
            "window" => WindowScene.OverContentOfA,
            _ => WindowScene.OverNothing,
        });
        scene.Settle();

        Assert.Same(m.Second, scene.Context.FocusedElement);
    }

    [Fact]
    public void TheCloseGivesTheFocusBack()
    {
        WindowScene scene = NewScene(out ContentFactory m);
        Assert.True(scene.Context.SetFocus(scene.PlayButton));
        scene.Windows.Open("m"u8);
        Assert.Equal(PseudoStates.None, scene.PlayButton.States & PseudoStates.Focus);
        scene.Settle();
        Element? inReport = null;
        scene.Windows.OpenChanged += (windows, _, _) => inReport = windows.Ui.Context.FocusedElement;

        scene.Windows.Close("m"u8);

        Assert.Same(scene.PlayButton, scene.Context.FocusedElement);
        Assert.Same(scene.PlayButton, inReport);
        Assert.Null(scene.Context.InputScope);

        scene.Settle();

        Assert.Same(scene.PlayButton, scene.Context.FocusedElement);
        Assert.NotEqual(PseudoStates.None, scene.PlayButton.States & PseudoStates.Focus);
        Assert.Equal(PseudoStates.None, m.First!.States & PseudoStates.Focus);
    }

    [Fact]
    public void AClickOnTheCloseButtonGivesTheFocusBack()
    {
        WindowScene scene = NewScene(out _);
        Assert.True(scene.Context.SetFocus(scene.PlayButton));
        scene.Windows.Open("m"u8);
        scene.Settle();

        scene.Click(PointIn(scene.Windows.GetChrome("m"u8).CloseButton));

        Assert.False(scene.Windows.IsOpen("m"u8));
        Assert.Same(scene.PlayButton, scene.Context.FocusedElement);
    }

    [Theory]
    [InlineData("disabled")]
    [InlineData("removed")]
    [InlineData("never")]
    public void TheCloseGivesNoFocusWhenTheOldElementCannotTakeIt(string reason)
    {
        WindowScene scene = NewScene(out ContentFactory m);
        if (reason != "never")
        {
            Assert.True(scene.Context.SetFocus(scene.PlayButton));
        }

        scene.Windows.Open("m"u8);
        scene.Settle();
        if (reason == "disabled")
        {
            scene.PlayButton.States |= PseudoStates.Disabled;
        }
        else if (reason == "removed")
        {
            scene.PlayButton.Parent!.Children.Remove(scene.PlayButton);
        }

        scene.Windows.Close("m"u8);

        Assert.Null(scene.Context.FocusedElement);
        Assert.Equal(PseudoStates.None, m.First!.States & PseudoStates.Focus);

        scene.Settle();

        Assert.Null(scene.Context.FocusedElement);
    }

    [Fact]
    public void AnOpenByAClickLeavesNoActiveBitAndTheNextClickWorks()
    {
        WindowScene scene = NewScene(out ContentFactory m);
        int clicks = 0;
        scene.PlayButton.Clicked = _ =>
        {
            clicks++;
            scene.Windows.Open("m"u8);
        };

        scene.Click(WindowScene.OverPanelButton);

        Assert.Equal(1, clicks);
        Assert.Same(m.First, scene.Context.FocusedElement);
        Assert.Equal(PseudoStates.None, scene.PlayButton.States & (PseudoStates.Active | PseudoStates.Hover));

        scene.Windows.Close("m"u8);
        scene.Settle();

        // The press gave the focus to the button before the click opened the window.
        Assert.Same(scene.PlayButton, scene.Context.FocusedElement);

        scene.Click(WindowScene.OverPanelButton);

        Assert.Equal(2, clicks);
        Assert.True(scene.Windows.IsShown("m"u8));
        Assert.Same(m.First, scene.Context.FocusedElement);
    }

    [Fact]
    public void AnOpenByAnUnhandledKeyGivesTheNextKeyToTheWindow()
    {
        WindowScene scene = NewScene(out ContentFactory m);
        int clicks = 0;
        scene.Context.OnUnhandledInput = (type, code, _, _) =>
        {
            if (type == UiEventType.KeyDown && code == F4Key)
            {
                scene.Windows.Open("m"u8);
                m.First!.Clicked = _ => clicks++;
            }
        };

        // Both keys go through one drain, so the second key finds the new owner.
        PressKey(scene, F4Key);
        PressKey(scene, EnterKey);
        scene.Settle();

        Assert.Same(m.First, scene.Context.FocusedElement);
        Assert.Equal(1, clicks);
        Assert.True(scene.Windows.IsShown("m"u8));
    }

    [Fact]
    public void AnOpenEndsASliderDragInAPanel()
    {
        WindowScene scene = NewScene(out ContentFactory m);
        Slider slider = new(new Slider.CreateInfo { Maximum = 100f });
        slider.Inline.Width = 200;
        slider.Inline.Height = 30;
        scene.PlayButton.Parent!.Children.Add(slider);
        scene.Settle();
        int changes = 0;
        slider.ValueChanged = _ => changes++;
        float2 at = PointIn(slider);
        scene.Push(UiEventType.PointerDown, at);
        scene.Settle();
        scene.Push(UiEventType.PointerMove, at + new float2(20f, 0f));
        scene.Settle();
        Assert.Equal(2, changes);
        float value = slider.Value;

        scene.Windows.Open("m"u8);
        scene.Push(UiEventType.PointerMove, at - new float2(40f, 0f));
        scene.Settle();
        scene.Push(UiEventType.PointerMove, at - new float2(60f, 0f));
        scene.Push(UiEventType.PointerUp, at - new float2(60f, 0f));
        scene.Settle();

        Assert.Equal(2, changes);
        Assert.Equal(value, slider.Value);
        Assert.Equal(PseudoStates.None, slider.States & PseudoStates.Active);
        Assert.Same(m.First, scene.Context.FocusedElement);

        scene.Windows.Close("m"u8);

        // The press of the drag gave the focus to the slider.
        Assert.Same(slider, scene.Context.FocusedElement);
    }

    [Fact]
    public void SetFocusInOpenChangedWins()
    {
        WindowScene scene = NewScene(out ContentFactory m);
        Element? before = null;
        bool taken = false;
        scene.Windows.OpenChanged += (windows, _, isOpen) =>
        {
            if (isOpen)
            {
                before = windows.Ui.Context.FocusedElement;
                taken = windows.Ui.Context.SetFocus(m.Second!);
            }
        };

        scene.Windows.Open("m"u8);
        scene.Settle();
        scene.Settle();

        Assert.True(taken);
        Assert.Same(m.First, before);
        Assert.Same(m.Second, scene.Context.FocusedElement);
    }

    [Fact]
    public void AWindowThatIsNotModalTakesNoFocusFromTheModalWindow()
    {
        WindowScene scene = NewScene(out ContentFactory m);
        scene.C.ModalContent = true;
        scene.Windows.Open("m"u8);
        scene.Settle();
        Assert.True(scene.Context.SetFocus(m.Second!));

        scene.Windows.Open("c"u8);
        scene.Settle();

        Assert.Same(m.Second, scene.Context.FocusedElement);
        Assert.False(scene.Context.SetFocus(scene.C.First!));

        scene.Windows.Close("c"u8);
        scene.Settle();

        Assert.Same(m.Second, scene.Context.FocusedElement);
    }

    [Fact]
    public void AWindowThatIsNotModalKeepsTheFocusAtItsOpen()
    {
        WindowScene scene = NewScene(out _);
        scene.C.ModalContent = true;
        Assert.True(scene.Context.SetFocus(scene.PlayButton));

        scene.Windows.Open("c"u8);
        scene.Settle();

        Assert.Same(scene.PlayButton, scene.Context.FocusedElement);
        Assert.Null(scene.Context.InputScope);
    }

    [Fact]
    public void AnOpenOfTheShownModalWindowKeepsTheFocus()
    {
        WindowScene scene = OpenScene(out ContentFactory m);
        Assert.True(scene.Context.SetFocus(m.Second!));

        scene.Windows.Open("m"u8);
        scene.Settle();

        Assert.Same(m.Second, scene.Context.FocusedElement);
    }

    [Fact]
    public void ASecondOpenStartsAtTheFirstElementAgain()
    {
        WindowScene scene = OpenScene(out ContentFactory m);
        Assert.True(scene.Context.SetFocus(m.Second!));
        scene.Windows.Close("m"u8);
        scene.Settle();

        scene.Windows.Open("m"u8);
        scene.Settle();

        Assert.Same(m.First, scene.Context.FocusedElement);
    }

    [Fact]
    public void TheGateAndTheGameInputAreClosedWhileTheWindowShows()
    {
        WindowScene scene = NewScene(out _);
        Assert.False(scene.Context.RoutingGate.PointerOverUi);
        Assert.False(scene.Context.RoutingGate.KeyboardFocusInUi);

        scene.Windows.Open("m"u8);

        // The gate holds at once, with no update and no pointer event.
        Assert.True(scene.Context.RoutingGate.PointerOverUi);
        Assert.True(scene.Context.RoutingGate.KeyboardFocusInUi);

        scene.Settle();
        scene.Push(UiEventType.PointerDown, WindowScene.OverNothing);
        PressKey(scene, WKey);
        scene.Settle();

        Assert.False(scene.Context.GameInput.Keys.IsDown(WKey));
        Assert.False(scene.Context.GameInput.Keys.WasPressed(WKey));
        Assert.False(scene.Context.GameInput.Buttons.IsDown(PointerButton.Left));
        Assert.False(scene.Context.GameInput.Buttons.WasPressed(PointerButton.Left));

        ReleaseKey(scene, WKey);
        scene.Push(UiEventType.PointerUp, WindowScene.OverNothing);
        scene.Settle();
        scene.Windows.Close("m"u8);
        scene.Settle();

        Assert.False(scene.Context.RoutingGate.PointerOverUi);
        Assert.False(scene.Context.RoutingGate.KeyboardFocusInUi);

        scene.Push(UiEventType.PointerDown, WindowScene.OverNothing);
        PressKey(scene, WKey);
        scene.Settle();

        Assert.True(scene.Context.GameInput.Keys.WasPressed(WKey));
        Assert.True(scene.Context.GameInput.Buttons.WasPressed(PointerButton.Left));
    }

    [Fact]
    public void AMappedKeyStillRunsItsCommand()
    {
        WindowScene scene = NewScene(out ContentFactory m);
        int runs = 0;
        scene.Commands.Register("game.count"u8, _ => runs++, null);
        UiActionMap map = new(new UiActionMap.CreateInfo { Commands = scene.Commands });
        map.AddAction("count"u8, "game.count"u8);
        map.BindKey("count"u8, WKey);
        map.AddAction("dialog"u8, "window.toggle.m"u8);
        map.BindKey("dialog"u8, F4Key);
        map.Activate(scene.Context);

        PressKey(scene, F4Key);
        scene.Settle();
        ReleaseKey(scene, F4Key);
        scene.Settle();

        Assert.True(scene.Windows.HasModal);
        Assert.Same(m.First, scene.Context.FocusedElement);

        PressKey(scene, WKey);
        scene.Settle();
        ReleaseKey(scene, WKey);
        scene.Settle();

        Assert.Equal(1, runs);
        Assert.True(scene.Windows.HasModal);

        PressKey(scene, F4Key);
        scene.Settle();

        Assert.False(scene.Windows.HasModal);
        Assert.Null(scene.Context.FocusedElement);
    }

    /// <summary>Applies the mode <c>play</c>, opens <c>a</c> and <c>b</c>, and registers the closed modal window <c>m</c>.</summary>
    /// <param name="m">The content factory of <c>m</c>.</param>
    /// <param name="closable"><see langword="false"/> hides the close button of <c>m</c>.</param>
    /// <returns>The scene.</returns>
    private static WindowScene NewScene(out ContentFactory m, bool closable = true)
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        m = scene.AddModal("m"u8, "m.panel"u8, new float2(300f, 200f), closable: closable);
        return scene;
    }

    /// <summary>Creates the scene of <see cref="NewScene"/>, opens <c>m</c>, and runs one update.</summary>
    /// <param name="m">The content factory of <c>m</c>.</param>
    /// <returns>The scene with the modal window shown.</returns>
    private static WindowScene OpenScene(out ContentFactory m)
    {
        WindowScene scene = NewScene(out m);
        scene.Windows.Open("m"u8);
        scene.Settle();
        return scene;
    }

    /// <summary>Pushes one key down with no target and runs no update.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="key">The GLFW key code.</param>
    /// <param name="modifiers">The modifiers.</param>
    private static void PressKey(WindowScene scene, int key, UiModifiers modifiers = UiModifiers.None)
    {
        PushKey(scene, UiEventType.KeyDown, key, modifiers);
    }

    /// <summary>Pushes one key up with no target and runs no update.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="key">The GLFW key code.</param>
    private static void ReleaseKey(WindowScene scene, int key)
    {
        PushKey(scene, UiEventType.KeyUp, key, UiModifiers.None);
    }

    /// <summary>Pushes one key event with no target.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="type">The type of the event.</param>
    /// <param name="key">The GLFW key code.</param>
    /// <param name="modifiers">The modifiers.</param>
    private static void PushKey(WindowScene scene, UiEventType type, int key, UiModifiers modifiers)
    {
        KeyEvent e = new()
        {
            Header = new UiEventHeader(type, 0d, null),
            Key = key,
            Modifiers = modifiers,
        };
        scene.Context.PushEvent(in e);
    }

    /// <summary>Gives the viewport point at the center of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The point. <see cref="LayoutNode.Rect"/> is local to the parent, so the walk adds each offset.</returns>
    private static float2 PointIn(Element element)
    {
        float4 rect = element.Layout.Rect;
        float2 at = new(rect.X + rect.Z * 0.5f, rect.Y + rect.W * 0.5f);
        for (Element? parent = element.Parent; parent is not null; parent = parent.Parent)
        {
            float4 local = parent.Layout.Rect;
            at += new float2(local.X, local.Y);
        }

        return at;
    }
}
