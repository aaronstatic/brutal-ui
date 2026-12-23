using System;
using System.Collections.Generic;
using Brutal.Numerics;
using Xunit;

namespace BrutalUi.Core.Tests;

/// <summary>
/// Tests of <see cref="WindowChrome.Size"/>, <see cref="WindowChrome.MinimumSize"/>,
/// <see cref="WindowChrome.Resizable"/>, and <see cref="WindowChrome.Resized"/>: the getters and setters, the
/// create-info members, the layout minimum without a floor, and the one call per changed size of a drag resize.
/// </summary>
/// <remarks>
/// <para>
/// The scene is <see cref="WindowTree"/>: the window is 300 x 200 at (100, 100). Some tests clear the two inline
/// sizes of the scene, so the sheet or the content gives the size again. A press point sits on the middle of an
/// edge or on the point of a corner of the shown rect. The tests intern no class.
/// </para>
/// <para>
/// A set from code, a layout change, and a viewport change call no report. Only a drag move that changes the size
/// calls <see cref="WindowChrome.Resized"/>, one time for each change, after <see cref="WindowChrome.Moved"/>.
/// </para>
/// </remarks>
public sealed class WindowSizeTests
{
    /// <summary>
    /// Before the first layout, a window that never got a size gives 0 on each axis, and (0, 0) for the minimum.
    /// </summary>
    [Fact]
    public void TheGettersGiveZeroWithNothingSetBeforeALayout()
    {
        WindowChrome window = new(default(WindowChrome.CreateInfo));

        Assert.Equal(new float2(0f, 0f), window.Size);
        Assert.Equal(new float2(0f, 0f), window.MinimumSize);
        Assert.True(window.Resizable);
        Assert.Null(window.Resized);
    }

    /// <summary>
    /// With nothing set from code, the <see cref="WindowChrome.Size"/> getter reads the layout after a sheet size,
    /// and the <see cref="WindowChrome.MinimumSize"/> getter still gives 0 for a sheet minimum.
    /// </summary>
    [Fact]
    public void TheSizeGetterFallsBackToTheSheetLayout()
    {
        WindowTree tree = new();
        tree.Window.Inline.Clear(StyleProperty.Width);
        tree.Window.Inline.Clear(StyleProperty.Height);
        tree.Context.AddSheet(new StyleSheet.Builder()
            .Add(
                Selector.For(new CompoundSelector { Type = ElementType.Intern("WindowChrome") }),
                new StyleProperties { Width = 260f, Height = 180f, MinWidth = 120f, MinHeight = 60f })
            .Build());
        tree.Settle();

        Assert.Equal(new float2(260f, 180f), tree.Window.Size);
        Assert.Equal(new float4(100f, 100f, 260f, 180f), tree.Window.Layout.Rect);
        Assert.Equal(new float2(0f, 0f), tree.Window.MinimumSize);
    }

    /// <summary>
    /// The <see cref="WindowChrome.Size"/> getter gives the set value, also when the layout shows a clamped one.
    /// </summary>
    [Fact]
    public void TheSizeGetterGivesTheSetValueOverAClamppedOne()
    {
        WindowTree tree = new();
        tree.Window.Inline.Width = 1000f;
        tree.Window.Inline.MaxWidth = 640f;
        tree.Settle();

        Assert.Equal(new float2(1000f, 200f), tree.Window.Size);
        Assert.Equal(640f, tree.Window.Layout.Rect.Z);
    }

    /// <summary>
    /// A size component that is finite and above 0 writes the inline pixel value. Each other component clears the
    /// inline value of its axis, so the sheet gives the size again. A set calls nothing.
    /// </summary>
    /// <param name="x">The set width.</param>
    /// <param name="y">The set height.</param>
    /// <param name="expected">The size the window keeps: the inline value, or the layout value of 0.</param>
    [Theory]
    [InlineData(200f, 100f, 200f, 100f)]
    [InlineData(0f, 0f, 0f, 0f)]
    [InlineData(-5f, -5f, 0f, 0f)]
    [InlineData(float.NaN, float.NaN, 0f, 0f)]
    [InlineData(float.PositiveInfinity, float.PositiveInfinity, 0f, 0f)]
    [InlineData(float.NegativeInfinity, float.NegativeInfinity, 0f, 0f)]
    [InlineData(250f, float.NaN, 250f, 0f)]
    [InlineData(float.NaN, 250f, 0f, 250f)]
    [InlineData(-5f, 250f, 0f, 250f)]
    public void TheSizeSetterWritesOrClearsEachAxis(float x, float y, float expectedX, float expectedY)
    {
        int calls = 0;
        WindowChrome window = new(default(WindowChrome.CreateInfo));
        window.Resized = _ => calls++;
        window.Size = new float2(300f, 200f);

        window.Size = new float2(x, y);

        Assert.Equal(new float2(expectedX, expectedY), window.Size);
        Assert.Equal(expectedX > 0f, window.Inline.Width.Unit == LengthUnit.Pixel);
        Assert.Equal(expectedY > 0f, window.Inline.Height.Unit == LengthUnit.Pixel);
        Assert.Equal(0, calls);
    }

    /// <summary>The minimum setter follows the <see cref="WindowChrome.Size"/> setter rule on each axis.</summary>
    /// <param name="x">The set minimum width.</param>
    /// <param name="y">The set minimum height.</param>
    /// <param name="expectedX">The kept minimum width, or 0.</param>
    /// <param name="expectedY">The kept minimum height, or 0.</param>
    [Theory]
    [InlineData(150f, 90f, 150f, 90f)]
    [InlineData(0f, 0f, 0f, 0f)]
    [InlineData(-1f, 40f, 0f, 40f)]
    [InlineData(float.NaN, float.PositiveInfinity, 0f, 0f)]
    [InlineData(60f, float.NegativeInfinity, 60f, 0f)]
    public void TheMinimumSizeSetterWritesOrClearsEachAxis(float x, float y, float expectedX, float expectedY)
    {
        WindowChrome window = new(default(WindowChrome.CreateInfo));
        window.MinimumSize = new float2(120f, 60f);

        window.MinimumSize = new float2(x, y);

        Assert.Equal(new float2(expectedX, expectedY), window.MinimumSize);
        Assert.Equal(expectedX > 0f, window.Inline.MinWidth.Unit == LengthUnit.Pixel);
        Assert.Equal(expectedY > 0f, window.Inline.MinHeight.Unit == LengthUnit.Pixel);
    }

    /// <summary>
    /// The create-info carries the two sizes through the properties. The default create-info leaves both inline
    /// members unset, so the sheet gives the size.
    /// </summary>
    [Fact]
    public void TheCreateInfoCarriesTheTwoSizes()
    {
        WindowChrome sized = new(new WindowChrome.CreateInfo
        {
            Size = new float2(250f, 150f),
            MinimumSize = new float2(50f, 30f),
        });

        Assert.Equal(new float2(250f, 150f), sized.Size);
        Assert.Equal(new float2(50f, 30f), sized.MinimumSize);
        Assert.Equal(LengthUnit.Pixel, sized.Inline.Width.Unit);
        Assert.Equal(LengthUnit.Pixel, sized.Inline.MinHeight.Unit);

        WindowChrome plain = new(default(WindowChrome.CreateInfo));

        Assert.Equal(LengthUnit.Undefined, plain.Inline.Width.Unit);
        Assert.Equal(LengthUnit.Undefined, plain.Inline.Height.Unit);
        Assert.Equal(LengthUnit.Undefined, plain.Inline.MinWidth.Unit);
        Assert.Equal(LengthUnit.Undefined, plain.Inline.MinHeight.Unit);
    }

    /// <summary>
    /// The layout applies a code minimum to a small size from code. The getter still gives the small set value.
    /// </summary>
    [Fact]
    public void TheLayoutAppliesAMinimumFromCodeToASmallSize()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Window.MinimumSize = new float2(150f, 100f);
        tree.Window.Size = new float2(80f, 40f);
        tree.Settle();

        Assert.Equal(new float4(100f, 100f, 150f, 100f), tree.Window.Layout.Rect);
        Assert.Equal(new float2(80f, 40f), tree.Window.Size);
    }

    /// <summary>
    /// The built-in floor limits a drag only: a smaller size from code shows in the layout.
    /// </summary>
    [Fact]
    public void TheFloorDoesNotLimitASizeFromCode()
    {
        WindowTree tree = new();
        tree.Settle();

        tree.Window.Size = new float2(50f, 20f);
        tree.Settle();

        Assert.Equal(new float4(100f, 100f, 50f, 20f), tree.Window.Layout.Rect);
        Assert.Equal(new float2(50f, 20f), tree.Window.Size);
    }

    /// <summary>
    /// Each drag move that changes the size calls <see cref="WindowChrome.Resized"/> one time with the window as
    /// the sender. A move that changes nothing calls nothing.
    /// </summary>
    [Fact]
    public void ADragResizeCallsResizedOncePerChange()
    {
        WindowTree tree = new();
        tree.Settle();
        int calls = 0;
        WindowChrome? sender = null;
        tree.Window.Resized = window =>
        {
            calls++;
            sender = window;
        };

        float2 press = GripPoint(tree, WindowEdges.Right | WindowEdges.Bottom);
        tree.Context.PushEvent(PointerTree.Down(press, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(press + new float2(50f, 40f)));
        tree.Context.Update(0f);

        Assert.Equal(1, calls);
        Assert.Same(tree.Window, sender);
        Assert.Equal(new float2(350f, 240f), tree.Window.Size);

        tree.Context.PushEvent(PointerTree.Move(press + new float2(60f, 50f)));
        tree.Context.Update(0f);
        Assert.Equal(2, calls);
        Assert.Equal(new float2(360f, 250f), tree.Window.Size);

        // The same total delta again gives no change, so no call comes.
        tree.Context.PushEvent(PointerTree.Move(press + new float2(60f, 50f)));
        tree.Context.Update(0f);
        Assert.Equal(2, calls);
    }

    /// <summary>
    /// A set from code, a layout change of the parent, a viewport change, and a release call nothing.
    /// </summary>
    [Fact]
    public void ASetAndALayoutChangeCallResizedNothing()
    {
        WindowTree tree = new();
        tree.Window.Inline.Width = Length.Percent(50f);
        tree.Settle();
        int calls = 0;
        tree.Window.Resized = _ => calls++;

        tree.Window.Size = new float2(100f, 90f);
        tree.Window.Size = new float2(0f, 0f);
        tree.Window.MinimumSize = new float2(60f, 40f);
        tree.Window.Resizable = false;
        tree.Window.Resizable = true;
        tree.Window.Position = new float2(120f, 130f);
        tree.Settle();

        tree.Root!.Inline.Width = 600f;
        tree.Root.Inline.Height = 500f;
        tree.Settle();

        tree.Context.ViewportSize = new float2(400f, 300f);
        tree.Settle();

        Assert.Equal(0, calls);
    }

    /// <summary>A move at the minimum stops the edge and calls nothing more.</summary>
    [Fact]
    public void AMoveAtTheMinimumCallsResizedNothingMore()
    {
        WindowTree tree = new();
        tree.Window.MinimumSize = new float2(200f, 150f);
        tree.Settle();
        int calls = 0;
        tree.Window.Resized = _ => calls++;

        float2 press = GripPoint(tree, WindowEdges.Right);
        tree.Context.PushEvent(PointerTree.Down(press, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(150f, 200f)));
        tree.Context.Update(0f);

        Assert.Equal(1, calls);
        Assert.Equal(new float2(200f, 200f), tree.Window.Size);

        tree.Context.PushEvent(PointerTree.Move(new float2(100f, 200f)));
        tree.Context.Update(0f);

        Assert.Equal(1, calls);
        Assert.Equal(new float2(200f, 200f), tree.Window.Size);
        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);
    }

    /// <summary>
    /// A left-edge resize runs <see cref="WindowChrome.Moved"/> before <see cref="WindowChrome.Resized"/>, and
    /// both new values are in place when <see cref="WindowChrome.Moved"/> runs.
    /// </summary>
    [Fact]
    public void MovedRunsBeforeResizedWithBothNewValues()
    {
        WindowTree tree = new();
        tree.Settle();
        List<string> order = new();
        float4 seenByMoved = default;
        tree.Window.Moved = window =>
        {
            order.Add("moved");
            float2 position = window.Position;
            float2 size = window.Size;
            seenByMoved = new float4(position.X, position.Y, size.X, size.Y);
        };
        tree.Window.Resized = _ => order.Add("resized");

        float2 press = GripPoint(tree, WindowEdges.Left | WindowEdges.Top);
        tree.Context.PushEvent(PointerTree.Down(press, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(new float2(50f, 40f)));
        tree.Context.Update(0f);

        Assert.Equal(new[] { "moved", "resized" }, order);
        Assert.Equal(new float4(50f, 40f, 350f, 260f), seenByMoved);
        Assert.Equal(new float4(50f, 40f, 350f, 260f), ShownRect(tree.Window));
    }

    /// <summary>
    /// A right-edge drag of a window with an auto height keeps the height auto: the write touches the width only,
    /// and one call reports the change.
    /// </summary>
    [Fact]
    public void ARightEdgeDragKeepsAnAutoHeight()
    {
        WindowTree tree = new();
        tree.Window.Inline.Height = Length.Auto;
        tree.Settle();
        float height = tree.Window.Layout.Rect.W;
        int calls = 0;
        tree.Window.Resized = _ => calls++;

        float2 press = GripPoint(tree, WindowEdges.Right);
        tree.Context.PushEvent(PointerTree.Down(press, PointerButton.Left));
        tree.Context.PushEvent(PointerTree.Move(press + new float2(100f, 0f)));
        tree.Context.Update(0f);
        tree.Settle();

        Assert.Equal(1, calls);
        Assert.Equal(LengthUnit.Auto, tree.Window.Inline.Height.Unit);
        Assert.Equal(400f, tree.Window.Size.X);
        Assert.Equal(height, tree.Window.Size.Y);
        Assert.Equal(height, tree.Window.Layout.Rect.W);
    }

    /// <summary>A set to <see cref="WindowChrome.Resizable"/> false changes no size and calls nothing.</summary>
    [Fact]
    public void TheResizableSetterChangesNoSizeAndCallsNothing()
    {
        WindowTree tree = new();
        tree.Settle();
        int calls = 0;
        tree.Window.Resized = _ => calls++;
        tree.Window.Moved = _ => calls++;

        tree.Window.Resizable = false;
        tree.Window.Resizable = true;

        Assert.Equal(0, calls);
        Assert.Equal(new float4(100f, 100f, 300f, 200f), ShownRect(tree.Window));
    }

    /// <summary>Gives the middle point of an edge or the point of a corner of the shown window rect.</summary>
    /// <param name="tree">The scene.</param>
    /// <param name="edges">The edges of the grip.</param>
    /// <returns>The press point in viewport pixels.</returns>
    private static float2 GripPoint(WindowTree tree, WindowEdges edges)
    {
        float4 rect = PointerTree.ViewportRect(tree.Window);
        float xPart = (edges & WindowEdges.Left) != 0 ? 0f : (edges & WindowEdges.Right) != 0 ? 1f : 0.5f;
        float yPart = (edges & WindowEdges.Top) != 0 ? 0f : (edges & WindowEdges.Bottom) != 0 ? 1f : 0.5f;
        return new float2(rect.X + (rect.Z * xPart), rect.Y + (rect.W * yPart));
    }

    /// <summary>Reads the shown rect of the element in viewport pixels.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The rect.</returns>
    private static float4 ShownRect(Element element) => PointerTree.ViewportRect(element);
}
