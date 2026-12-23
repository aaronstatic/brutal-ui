using System;
using System.Collections.Generic;
using System.Text;
using Brutal.Numerics;
using BrutalUi.Core;
using BrutalUi.Core.Tests;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The tests of a modal window in <see cref="WindowManager"/>: the stack order, the blocker, the block of a press,
/// the size and the paint of the blocker, <see cref="WindowManager.HasModal"/>, and the toggle command.
/// </summary>
/// <remarks>
/// <para>
/// Most tests start from <see cref="ModalScene"/>, which opens <c>a</c> and <c>b</c> in the mode <c>play</c>,
/// registers the modal window <c>m</c> at (300, 200), opens it, and runs one update. The content of <c>m</c> holds two
/// buttons of 60 by 20.
/// </para>
/// <para>
/// The blocker has no name, so <see cref="WindowScene.LayerNames"/> leaves it out of the text. The helpers read the
/// child of the layer that carries the class <c>window-blocker</c>. A test that adds a root above the layer keeps its
/// own reference to the layer, because the layer stops being the last root.
/// </para>
/// </remarks>
public sealed class ModalWindowTests
{
    /// <summary>The class of the blocker element.</summary>
    private static readonly ClassId s_blocker = ClassName.Intern("window-blocker");

    /// <summary>The fill that the sheet rule gives to the blocker: black with an alpha of 153.</summary>
    private static readonly Rgba8 BlockerFill = new(0, 0, 0, 153);

    /// <summary>The box of the layer: the whole viewport of the scene.</summary>
    private static readonly float4 Full = new(0f, 0f, 800f, 600f);

    [Fact]
    public void AModalWindowShowsAboveTheOtherWindowsWithTheBlockerBelowIt()
    {
        WindowScene scene = ModalScene();
        Element layer = Layer(scene);

        Assert.Equal("abm", scene.LayerNames());
        Assert.Equal(4, layer.Children.Count);
        Assert.Same(scene.Windows.GetChrome("a"u8), layer.Children[0]);
        Assert.Same(scene.Windows.GetChrome("b"u8), layer.Children[1]);
        Assert.Same(Blocker(scene), layer.Children[2]);
        Assert.Same(scene.Windows.GetChrome("m"u8), layer.Children[3]);
        Assert.True(scene.Windows.HasModal);
    }

    [Fact]
    public void AWindowThatOpensAfterAModalShowsGoesBelowTheBlocker()
    {
        WindowScene scene = ModalScene();

        scene.Windows.Open("c"u8);
        scene.Settle();

        Assert.Equal("abcm", scene.LayerNames());
        Assert.Equal(3, BlockerIndex(scene));
        Assert.Same(scene.Windows.GetChrome("c"u8), Layer(scene).Children[2]);
        Assert.True(scene.Windows.HasModal);
    }

    [Fact]
    public void AWindowThatIsRaisedAfterAModalShowsGoesBelowTheBlocker()
    {
        WindowScene scene = ModalScene();

        // A press cannot raise a window, because the blocker takes it. An open of an open window is the raise.
        scene.Windows.Open("a"u8);
        scene.Settle();

        Assert.Equal("bam", scene.LayerNames());
        Assert.Equal(2, BlockerIndex(scene));
        Assert.Same(scene.Windows.GetChrome("b"u8), Layer(scene).Children[0]);
    }

    [Fact]
    public void TheBlockerLeavesTheLayerWhenTheModalWindowCloses()
    {
        WindowScene scene = ModalScene();

        scene.Windows.Close("m"u8);
        scene.Settle();

        Assert.Equal("ab", scene.LayerNames());
        Assert.Equal(2, Layer(scene).Children.Count);
        Assert.Equal(-1, BlockerIndex(scene));
        Assert.False(scene.Windows.HasModal);
    }

    [Theory]
    [InlineData("panel")]
    [InlineData("window")]
    [InlineData("empty")]
    public void APressWhileAModalShowsRaisesNothingClicksNothingAndReachesNoSlot(string spot)
    {
        WindowScene scene = ModalScene();
        int clicks = 0;
        int presses = 0;
        int unhandled = 0;
        scene.PlayButton.Clicked = _ => clicks++;
        scene.A.Last!.OnPointerDown = (ref PointerEvent _) => presses++;
        scene.Context.OnUnhandledInput = (_, _, _, _) => unhandled++;

        scene.Click(Spot(spot));

        Assert.Equal(0, clicks);
        Assert.Equal(0, presses);
        Assert.Equal(0, unhandled);
        Assert.Equal("abm", scene.LayerNames());
        Assert.True(scene.Windows.IsShown("m"u8));
    }

    [Fact]
    public void AMoveWhileAModalShowsSetsNoHoverOnThePanelButton()
    {
        WindowScene scene = ModalScene();

        scene.Push(UiEventType.PointerMove, WindowScene.OverPanelButton);
        scene.Settle();

        Assert.Equal(PseudoStates.None, scene.PlayButton.States & PseudoStates.Hover);
        Assert.NotEqual(PseudoStates.None, Blocker(scene).States & PseudoStates.Hover);
    }

    [Theory]
    [InlineData("panel")]
    [InlineData("window")]
    [InlineData("empty")]
    public void APressWorksAgainAfterTheModalWindowCloses(string spot)
    {
        WindowScene scene = ModalScene();
        scene.Windows.Close("m"u8);
        scene.Settle();
        int clicks = 0;
        int presses = 0;
        int unhandled = 0;
        scene.PlayButton.Clicked = _ => clicks++;
        scene.A.Last!.OnPointerDown = (ref PointerEvent _) => presses++;
        scene.Context.OnUnhandledInput = (_, _, _, _) => unhandled++;

        scene.Click(Spot(spot));

        Assert.Equal(spot == "panel" ? 1 : 0, clicks);
        Assert.Equal(spot == "window" ? 1 : 0, presses);
        Assert.Equal(spot == "empty" ? 1 : 0, unhandled);
        Assert.Equal(spot == "window" ? "ba" : "ab", scene.LayerNames());
    }

    [Fact]
    public void WithNoSheetTheBlockerCoversTheLayerAndPaintsNothing()
    {
        WindowScene scene = ModalScene();
        Element blocker = Blocker(scene);

        Assert.Equal(Full, blocker.Layout.Rect);

        RecordingRenderer renderer = new();
        scene.Context.Draw(renderer);
        int paints = 0;
        foreach (DrawCall call in renderer.Calls)
        {
            if (call.Kind is not (DrawCallKind.Rect or DrawCallKind.Image or DrawCallKind.Text))
            {
                continue;
            }

            paints++;
            if (call.Kind is not DrawCallKind.Text)
            {
                Assert.NotEqual(Full, call.Rect);
            }
        }

        Assert.True(paints > 0, "The draw recorded no paint call.");
    }

    [Fact]
    public void ASheetRuleGivesTheFillAndCannotShrinkOrRemoveTheBlocker()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        scene.AddModal("m"u8, "m.panel"u8, new float2(300f, 200f));
        StyleSheet sheet = new StyleSheet.Builder()
            .Add(
                Selector.ForClass(s_blocker),
                new StyleProperties
                {
                    BackgroundColor = BlockerFill,
                    Width = 10f,
                    MaxWidth = 10f,
                    MaxHeight = 10f,
                    Margin = LengthEdges.All(5f),
                    Display = Display.None,
                })
            .Build();
        scene.Context.AddSheet(sheet);

        scene.Windows.Open("m"u8);
        scene.Settle();

        Element blocker = Blocker(scene);
        Assert.Equal(Display.Flex, blocker.Style.Display);
        Assert.Equal(Full, blocker.Layout.Rect);
        Assert.Equal(BlockerFill, blocker.Style.BackgroundColor);

        RecordingRenderer renderer = new();
        scene.Context.Draw(renderer);
        int fills = 0;
        foreach (DrawCall call in renderer.Calls)
        {
            if (call.Kind == DrawCallKind.Rect && call.Color.Equals(BlockerFill))
            {
                fills++;
                Assert.Equal(Full, call.Rect);
            }
        }

        Assert.Equal(1, fills);

        int clicks = 0;
        scene.PlayButton.Clicked = _ => clicks++;
        scene.Click(WindowScene.OverPanelButton);
        Assert.Equal(0, clicks);
    }

    [Fact]
    public void AGameRootAboveTheLayerStillGetsAClick()
    {
        WindowScene scene = ModalScene();
        Element layer = Layer(scene);
        Button game = new(new Button.CreateInfo { Text = "Game" });
        game.Inline.Width = 100;
        game.Inline.Height = 30;
        Element root = new() { IsPickable = false };
        root.Inline.Width = 800;
        root.Inline.Height = 600;
        root.Children.Add(game);
        scene.Context.AddRoot(root);
        int clicks = 0;
        game.Clicked = _ => clicks++;
        scene.Settle();

        scene.Click(PointIn(game));

        Assert.Equal(1, clicks);
        Assert.Same(layer, scene.Windows.GetChrome("m"u8).Parent);
        Assert.Equal(4, layer.Children.Count);
        Assert.Equal(2, IndexOfBlocker(layer));
    }

    [Fact]
    public void HasModalFollowsTheOpenTheCloseAndTheReport()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        scene.AddModal("m"u8, "m.panel"u8, new float2(300f, 200f));
        List<(string Name, bool IsOpen, bool HasModal)> log = [];
        scene.Windows.OpenChanged += (windows, name, isOpen) =>
        {
            log.Add((Encoding.UTF8.GetString(name), isOpen, windows.HasModal));
        };

        Assert.False(scene.Windows.HasModal);

        scene.Windows.Open("m"u8);
        bool afterOpen = scene.Windows.HasModal;
        scene.Settle();
        scene.Windows.Close("m"u8);
        bool afterClose = scene.Windows.HasModal;
        scene.Settle();

        Assert.True(afterOpen);
        Assert.False(afterClose);
        Assert.Equal(2, log.Count);
        Assert.Equal(("m", true, true), log[0]);
        Assert.Equal(("m", false, false), log[1]);
        Assert.Equal(-1, BlockerIndex(scene));
    }

    [Fact]
    public void AModalWindowThatTheModeHidesShowsNoBlockerAndBlocksNothing()
    {
        WindowScene scene = new();
        scene.Ui.SetMode("menu"u8);
        scene.AddModal("m"u8, "m.panel"u8, new float2(300f, 200f), [new WindowMode("play"u8)]);
        scene.Windows.Open("m"u8);
        scene.Windows.Open("a"u8);
        scene.Settle();

        Assert.True(scene.Windows.IsOpen("m"u8));
        Assert.False(scene.Windows.IsShown("m"u8));
        Assert.False(scene.Windows.HasModal);
        Assert.Equal(-1, BlockerIndex(scene));
        Assert.Equal("a", scene.LayerNames());
        int presses = 0;
        scene.A.Last!.OnPointerDown = (ref PointerEvent _) => presses++;
        scene.Click(WindowScene.OverContentOfA);
        Assert.Equal(1, presses);

        scene.Ui.SetMode("play"u8);
        scene.Settle();

        Assert.True(scene.Windows.HasModal);
        Assert.Equal(1, BlockerIndex(scene));
        presses = 0;
        scene.Click(WindowScene.OverContentOfA);
        Assert.Equal(0, presses);
    }

    [Fact]
    public void TheToggleCommandOpensAndClosesTheModalWindow()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        ContentFactory m = scene.AddModal("m"u8, "m.panel"u8, new float2(300f, 200f));

        Assert.True(scene.Commands.Invoke("window.toggle.m"u8));
        scene.Settle();
        Assert.True(scene.Windows.IsOpen("m"u8));
        Assert.True(scene.Windows.HasModal);
        Assert.Equal("abm", scene.LayerNames());
        Assert.Equal(2, BlockerIndex(scene));
        Assert.Equal(1, m.Calls);

        scene.Commands.Invoke("window.toggle.m"u8);
        scene.Settle();
        Assert.False(scene.Windows.IsOpen("m"u8));
        Assert.False(scene.Windows.HasModal);
        Assert.Equal("ab", scene.LayerNames());
        Assert.Equal(-1, BlockerIndex(scene));
    }

    /// <summary>Opens <c>a</c> and <c>b</c>, registers the modal window <c>m</c> at (300, 200), opens it, and settles.</summary>
    /// <returns>The scene with the modal window shown.</returns>
    private static WindowScene ModalScene()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        scene.AddModal("m"u8, "m.panel"u8, new float2(300f, 200f));
        scene.Windows.Open("m"u8);
        scene.Settle();
        return scene;
    }

    /// <summary>Gives the window layer, the last root of the context.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The layer.</returns>
    private static Element Layer(WindowScene scene)
    {
        ReadOnlySpan<Element> roots = scene.Context.Roots;
        return roots[roots.Length - 1];
    }

    /// <summary>Gives the index of the blocker in the layer of the scene, or -1 when the layer holds none.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The child index.</returns>
    private static int BlockerIndex(WindowScene scene) => IndexOfBlocker(Layer(scene));

    /// <summary>Gives the index of the blocker among the children of an element, or -1 when it holds none.</summary>
    /// <param name="layer">The element to read.</param>
    /// <returns>The child index.</returns>
    private static int IndexOfBlocker(Element layer)
    {
        for (int i = 0; i < layer.Children.Count; i++)
        {
            if (layer.Children[i].Classes.Contains(s_blocker))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Gives the blocker element of the layer.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The element.</returns>
    /// <exception cref="InvalidOperationException">The layer holds no blocker.</exception>
    private static Element Blocker(WindowScene scene)
    {
        int index = BlockerIndex(scene);
        if (index < 0)
        {
            throw new InvalidOperationException("The layer holds no blocker.");
        }

        return Layer(scene).Children[index];
    }

    /// <summary>Gives a point of the scene for a named spot.</summary>
    /// <param name="spot">One of <c>panel</c>, <c>window</c>, or <c>empty</c>.</param>
    /// <returns>The viewport point. The <c>window</c> point sits in the content of <c>a</c>.</returns>
    /// <exception cref="ArgumentException">The name is none of the three spots.</exception>
    private static float2 Spot(string spot)
    {
        return spot switch
        {
            "panel" => WindowScene.OverPanelButton,
            "window" => WindowScene.OverContentOfA,
            "empty" => WindowScene.OverNothing,
            _ => throw new ArgumentException("Unknown spot.", nameof(spot)),
        };
    }

    /// <summary>Gives a viewport point inside an element, away from its start edges.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The point. <see cref="LayoutNode.Rect"/> is local to the parent, so the walk adds each offset.</returns>
    private static float2 PointIn(Element element)
    {
        float4 rect = element.Layout.Rect;
        float2 at = new(rect.X + rect.Z * 0.6f, rect.Y + rect.W * 0.75f);
        for (Element? parent = element.Parent; parent is not null; parent = parent.Parent)
        {
            float4 local = parent.Layout.Rect;
            at += new float2(local.X, local.Y);
        }

        return at;
    }
}
