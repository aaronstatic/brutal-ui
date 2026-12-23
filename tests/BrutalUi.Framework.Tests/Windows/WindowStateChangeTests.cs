using System;
using System.Text;
using Brutal.Numerics;
using BrutalUi.Core;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The changed check and the resets: a drag, a resize, a set from code, an open, and a close make
/// <see cref="WindowManager.HasStateChanged"/> <see langword="true"/>, a write or a read makes it
/// <see langword="false"/>, and <see cref="WindowManager.ResetPlacement(ReadOnlySpan{byte})"/> puts the place and
/// the size of a window back to the values of its definition.
/// </summary>
public sealed class WindowStateChangeTests
{
    /// <summary>The message of a window name that the manager holds, copied from <see cref="WindowManagerTests"/>.</summary>
    private const string UnknownWindowMessage = "No registered window holds the name.";

    /// <summary>The good demo text: the version line and one line for each of <c>a</c>, <c>b</c>, and <c>c</c>.</summary>
    private const string GoodText =
        "version=1\n" +
        "window=a;x=80;y=90;width=200;height=150;open=1\n" +
        "window=b;x=150;y=100;width=200;height=150;open=0\n" +
        "window=c;x=250;y=150;width=250;height=200;open=1\n";

    /// <summary>
    /// The check is <see langword="false"/> after register, after a write, and after a read. A new window is
    /// unchanged, and a write and a read store their own state (A6).
    /// </summary>
    [Fact]
    public void TheCheckStandsAtRegisterWriteAndRead()
    {
        WindowScene scene = new();
        Assert.False(scene.Windows.HasStateChanged);

        WindowStateHelper.Write(scene.Windows);
        Assert.False(scene.Windows.HasStateChanged);

        scene.Windows.ReadState(Encoding.UTF8.GetBytes(GoodText));
        Assert.False(scene.Windows.HasStateChanged);

        scene.Settle();
        Assert.False(scene.Windows.HasStateChanged);
    }

    /// <summary>
    /// A bar drag makes the check <see langword="true"/>, and the way back makes it
    /// <see langword="false"/> again.
    /// </summary>
    [Fact]
    public void ADragMakesTheCheckTrue()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        scene.Settle();
        WindowStateHelper.Write(scene.Windows);
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        Assert.False(scene.Windows.HasStateChanged);

        Drag(scene, WindowScene.OverBarOfA, WindowScene.OverBarOfA + new float2(30f, 40f));

        Assert.Equal(80f, a.Position.X);
        Assert.Equal(90f, a.Position.Y);
        Assert.True(scene.Windows.HasStateChanged);

        a.Position = new float2(50f, 50f);
        Assert.False(scene.Windows.HasStateChanged);
    }

    /// <summary>
    /// A corner resize drag makes the check <see langword="true"/>, and the way back makes it
    /// <see langword="false"/> again.
    /// </summary>
    [Fact]
    public void AResizeDragMakesTheCheckTrue()
    {
        WindowScene scene = new();
        scene.Windows.Open("c"u8);
        scene.Settle();
        WindowStateHelper.Write(scene.Windows);
        WindowChrome c = scene.Windows.GetChrome("c"u8);
        Assert.False(scene.Windows.HasStateChanged);

        Drag(scene, new float2(448f, 298f), new float2(498f, 348f));

        Assert.Equal(250f, c.Size.X);
        Assert.Equal(200f, c.Size.Y);
        Assert.True(scene.Windows.HasStateChanged);

        c.Size = new float2(200f, 150f);
        Assert.False(scene.Windows.HasStateChanged);
    }

    /// <summary>A set of <see cref="WindowChrome.Position"/> or <see cref="WindowChrome.Size"/> from code counts.</summary>
    [Fact]
    public void ASetFromCodeMakesTheCheckTrue()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        scene.Settle();
        WindowStateHelper.Write(scene.Windows);
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        WindowChrome c = scene.Windows.GetChrome("c"u8);
        Assert.False(scene.Windows.HasStateChanged);

        a.Position = new float2(123f, 45f);
        Assert.True(scene.Windows.HasStateChanged);
        a.Position = new float2(50f, 50f);
        Assert.False(scene.Windows.HasStateChanged);

        c.Size = new float2(250f, 200f);
        Assert.True(scene.Windows.HasStateChanged);
        c.Size = new float2(200f, 150f);
        Assert.False(scene.Windows.HasStateChanged);
    }

    /// <summary>
    /// One axis that differs by one makes the check <see langword="true"/>. Each row changes one of the four axes of
    /// <c>a</c> and <c>c</c> and leaves the other three at the written values, so a compare that reads one axis only,
    /// or that needs both axes of a pair to differ, fails here.
    /// </summary>
    /// <param name="x">The x of the place of <c>a</c>. The scene starts at 50.</param>
    /// <param name="y">The y of the place of <c>a</c>. The scene starts at 50.</param>
    /// <param name="width">The width of <c>c</c>. The scene starts at 200.</param>
    /// <param name="height">The height of <c>c</c>. The scene starts at 150.</param>
    [Theory]
    [InlineData(51f, 50f, 200f, 150f)]
    [InlineData(50f, 51f, 200f, 150f)]
    [InlineData(50f, 50f, 201f, 150f)]
    [InlineData(50f, 50f, 200f, 151f)]
    public void OneChangedAxisMakesTheCheckTrue(float x, float y, float width, float height)
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        scene.Windows.Open("c"u8);
        scene.Settle();
        WindowStateHelper.Write(scene.Windows);
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        WindowChrome c = scene.Windows.GetChrome("c"u8);
        Assert.False(scene.Windows.HasStateChanged);

        a.Position = new float2(x, y);
        c.Size = new float2(width, height);

        Assert.True(scene.Windows.HasStateChanged);
    }

    /// <summary>An open and a close count. Each way back makes the check <see langword="false"/> again.</summary>
    [Fact]
    public void AnOpenAndACloseMakeTheCheckTrue()
    {
        WindowScene scene = new();
        Assert.False(scene.Windows.HasStateChanged);

        scene.Windows.Open("a"u8);
        Assert.True(scene.Windows.HasStateChanged);
        scene.Windows.Close("a"u8);
        Assert.False(scene.Windows.HasStateChanged);

        scene.Windows.Open("b"u8);
        WindowStateHelper.Write(scene.Windows);
        Assert.False(scene.Windows.HasStateChanged);
        scene.Windows.Close("b"u8);
        Assert.True(scene.Windows.HasStateChanged);
        scene.Windows.Open("b"u8);
        Assert.False(scene.Windows.HasStateChanged);
    }

    /// <summary>
    /// The check works when the game wrote <see cref="WindowChrome.Moved"/> and
    /// <see cref="WindowChrome.Resized"/> with <c>=</c>: each drag calls its delegate and makes the check
    /// <see langword="true"/>.
    /// </summary>
    [Fact]
    public void TheCheckWorksWithDelegatesWrittenByEquals()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        scene.Windows.Open("c"u8);
        scene.Settle();
        WindowStateHelper.Write(scene.Windows);
        Counter counter = new();
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        WindowChrome c = scene.Windows.GetChrome("c"u8);
        a.Moved = counter.OnMoved;
        a.Resized = counter.OnResized;
        c.Moved = counter.OnMoved;
        c.Resized = counter.OnResized;

        Drag(scene, WindowScene.OverBarOfA, WindowScene.OverBarOfA + new float2(30f, 40f));
        Assert.True(scene.Windows.HasStateChanged);
        Assert.Equal(1, counter.Moves);
        Assert.Equal(0, counter.Resizes);

        WindowStateHelper.Write(scene.Windows);
        Drag(scene, new float2(448f, 298f), new float2(498f, 348f));
        Assert.True(scene.Windows.HasStateChanged);
        Assert.Equal(1, counter.Resizes);
    }

    /// <summary>
    /// The check is <see langword="true"/> between the press and the release of a drag that moved, and it stays
    /// <see langword="true"/> after the release.
    /// </summary>
    [Fact]
    public void TheCheckIsTrueBetweenThePressAndTheRelease()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        scene.Settle();
        WindowStateHelper.Write(scene.Windows);
        Assert.False(scene.Windows.HasStateChanged);

        scene.Push(UiEventType.PointerDown, WindowScene.OverBarOfA);
        scene.Settle();
        Assert.False(scene.Windows.HasStateChanged);

        scene.Push(UiEventType.PointerMove, WindowScene.OverBarOfA + new float2(30f, 40f));
        scene.Settle();
        Assert.True(scene.Windows.HasStateChanged);

        scene.Push(UiEventType.PointerUp, WindowScene.OverBarOfA + new float2(30f, 40f));
        scene.Settle();
        Assert.True(scene.Windows.HasStateChanged);
    }

    /// <summary>A write into a short buffer changes no compare state (A6), so the check stays true.</summary>
    [Fact]
    public void AShortBufferWriteKeepsTheCheckTrue()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        scene.Settle();
        WindowStateHelper.Write(scene.Windows);
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        a.Position = new float2(123f, 45f);
        Assert.True(scene.Windows.HasStateChanged);

        byte[] shortBuffer = new byte[5];
        int needed = scene.Windows.WriteState(shortBuffer);

        Assert.True(needed > shortBuffer.Length);
        Assert.True(scene.Windows.HasStateChanged);
    }

    /// <summary>A read of an unknown version stores no compare state (A6), so the check stays true.</summary>
    [Fact]
    public void AnUnknownVersionReadKeepsTheCheckTrue()
    {
        WindowScene scene = new();
        WindowChrome b = scene.Windows.GetChrome("b"u8);
        b.Position = new float2(70f, 60f);
        Assert.True(scene.Windows.HasStateChanged);

        (int applied, int skipped, int version) = scene.Windows.ReadState(
            Encoding.UTF8.GetBytes("version=2\nwindow=b;x=150;y=100;width=200;height=150;open=0\n"));

        Assert.Equal((0, 0, 2), (applied, skipped, version));
        Assert.Equal(70f, b.Position.X);
        Assert.True(scene.Windows.HasStateChanged);
    }

    /// <summary>
    /// A read that a factory exception ends leaves the method with no wrap and stores no compare state (A2), so
    /// the check stays true and the places of all windows are set.
    /// </summary>
    [Fact]
    public void AFactoryExceptionReadKeepsTheCheckTrue()
    {
        WindowScene scene = new();
        FactoryFailure failure = new();
        scene.A.Inside = () => throw failure;
        WindowChrome b = scene.Windows.GetChrome("b"u8);
        b.Position = new float2(70f, 60f);
        Assert.True(scene.Windows.HasStateChanged);

        byte[] text = Encoding.UTF8.GetBytes(
            "version=1\n"
            + "window=a;x=30;y=40;width=200;height=150;open=1\n"
            + "window=b;x=10;y=20;width=200;height=150;open=0\n");
        FactoryFailure thrown = Assert.Throws<FactoryFailure>(
            () =>
            {
                scene.Windows.ReadState(text);
            });

        Assert.Same(failure, thrown);
        Assert.False(scene.Windows.IsOpen("a"u8));
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        Assert.Equal(30f, a.Position.X);
        Assert.True(scene.Windows.HasStateChanged);
    }

    /// <summary>A raise changes the stack only, and the text holds no stack order, so the check stays false.</summary>
    [Fact]
    public void ARaiseKeepsTheCheckFalse()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        scene.Windows.Open("b"u8);
        scene.Settle();
        WindowStateHelper.Write(scene.Windows);
        Assert.Equal("ab", scene.LayerNames());

        scene.Click(WindowScene.OverBarOfA);

        Assert.Equal("ba", scene.LayerNames());
        Assert.False(scene.Windows.HasStateChanged);
    }

    /// <summary>
    /// The open state of a modal window counts never, because the text holds no open field for it (A4). Its
    /// position counts.
    /// </summary>
    [Fact]
    public void AModalOpenStateStaysOutOfTheCheck()
    {
        WindowScene scene = new();
        WindowChrome m = WindowStateHelper.AddWindow(scene, new WindowDefinition.CreateInfo
        {
            Name = "m"u8,
            Panel = "m.panel"u8,
            DefaultPosition = new float2(60f, 70f),
            DefaultSize = new float2(200f, 150f),
            Modal = true,
        });
        WindowStateHelper.Write(scene.Windows);
        Assert.False(scene.Windows.HasStateChanged);

        scene.Windows.Open("m"u8);
        Assert.False(scene.Windows.HasStateChanged);
        scene.Windows.Close("m"u8);
        Assert.False(scene.Windows.HasStateChanged);

        m.Position = new float2(10f, 10f);
        Assert.True(scene.Windows.HasStateChanged);
    }

    /// <summary>
    /// The size of a window whose definition is not resizable counts never, because the text holds no size field
    /// for it (Q7). Its position counts.
    /// </summary>
    [Fact]
    public void ANonResizableSizeStaysOutOfTheCheck()
    {
        WindowScene scene = new();
        WindowChrome n = WindowStateHelper.AddWindow(scene, new WindowDefinition.CreateInfo
        {
            Name = "n"u8,
            Panel = "n.panel"u8,
            DefaultPosition = new float2(60f, 70f),
            DefaultSize = new float2(200f, 150f),
            Resizable = false,
        });
        WindowStateHelper.Write(scene.Windows);
        Assert.False(scene.Windows.HasStateChanged);

        n.Size = new float2(300f, 250f);
        Assert.False(scene.Windows.HasStateChanged);

        n.Position = new float2(40f, 50f);
        Assert.True(scene.Windows.HasStateChanged);
    }

    /// <summary>
    /// A viewport change and the layout that follows keep the set values (A1), so the check stays false.
    /// </summary>
    [Fact]
    public void AViewportChangeKeepsTheCheckFalse()
    {
        WindowScene scene = new();
        scene.OpenAAndB();
        WindowStateHelper.Write(scene.Windows);
        Assert.False(scene.Windows.HasStateChanged);

        scene.Context.ViewportSize = new float2(400f, 300f);
        scene.Settle();
        Assert.False(scene.Windows.HasStateChanged);

        scene.Context.ViewportSize = new float2(800f, 600f);
        scene.Settle();
        Assert.False(scene.Windows.HasStateChanged);
    }

    /// <summary>
    /// A layout that sizes an axis with no set value gives no inline pixel value, so the check stays false and
    /// the write holds no size field for that axis.
    /// </summary>
    [Fact]
    public void ALayoutOfAnUnsetAxisKeepsTheCheckFalse()
    {
        WindowScene scene = new();
        WindowChrome s = WindowStateHelper.AddWindow(scene, new WindowDefinition.CreateInfo
        {
            Name = "s"u8,
            Panel = "s.panel"u8,
            DefaultPosition = new float2(10f, 20f),
        });
        scene.Windows.Open("s"u8);
        scene.Settle();
        WindowStateHelper.Write(scene.Windows);

        Assert.True(s.Size.X > 0f);
        Assert.Equal(LengthUnit.Undefined, s.Inline.Width.Unit);
        Assert.False(scene.Windows.HasStateChanged);
    }

    /// <summary>A read that skipped a bad line ends at the state its good line named, so the check is false.</summary>
    [Fact]
    public void AReadWithSkippedLinesEndsUnchanged()
    {
        WindowScene scene = new();
        string text =
            "version=1\n"
            + "window=a;x=1\n"
            + "window=b;x=150;y=100;width=200;height=150;open=1\n";

        (int applied, int skipped, int version) = scene.Windows.ReadState(Encoding.UTF8.GetBytes(text));

        Assert.Equal((1, 1, 1), (applied, skipped, version));
        Assert.True(scene.Windows.IsOpen("b"u8));
        Assert.False(scene.Windows.HasStateChanged);
    }

    /// <summary>
    /// The reset of one window puts its place and its size back, keeps the open state and the stack, changes no
    /// other window, calls neither <see cref="WindowChrome.Moved"/> nor <see cref="WindowChrome.Resized"/>, and
    /// stores no compare state.
    /// </summary>
    [Fact]
    public void ResetPlacementPutsOneWindowBack()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        scene.Windows.Open("b"u8);
        scene.Settle();
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        WindowChrome b = scene.Windows.GetChrome("b"u8);
        a.Position = new float2(120f, 130f);
        a.Size = new float2(300f, 250f);
        b.Position = new float2(70f, 60f);
        WindowStateHelper.Write(scene.Windows);
        Assert.False(scene.Windows.HasStateChanged);
        Counter counter = new();
        a.Moved = counter.OnMoved;
        a.Resized = counter.OnResized;

        scene.Windows.ResetPlacement("a"u8);

        Assert.Equal(new float2(50f, 50f), a.Position);
        Assert.Equal(new float2(200f, 150f), a.Size);
        Assert.Equal(70f, b.Position.X);
        Assert.Equal(60f, b.Position.Y);
        Assert.True(scene.Windows.IsOpen("a"u8));
        Assert.True(scene.Windows.IsOpen("b"u8));
        Assert.Equal("ab", scene.LayerNames());
        Assert.Equal(0, counter.Moves);
        Assert.Equal(0, counter.Resizes);

        // The reset stored no compare state: the write kept (120, 130), so the reset place counts as a change.
        Assert.True(scene.Windows.HasStateChanged);
    }

    /// <summary>
    /// The reset of a window with no default size clears both inline axes, so the style sheet gives the size
    /// again and the axis reads <see cref="LengthUnit.Undefined"/>.
    /// </summary>
    [Fact]
    public void ResetPlacementClearsASizeWithNoDefault()
    {
        WindowScene scene = new();
        WindowChrome s = WindowStateHelper.AddWindow(scene, new WindowDefinition.CreateInfo
        {
            Name = "s"u8,
            Panel = "s.panel"u8,
            DefaultPosition = new float2(10f, 20f),
        });
        s.Size = new float2(260f, 240f);
        Assert.True(scene.Windows.HasStateChanged);

        scene.Windows.ResetPlacement("s"u8);

        Assert.Equal(LengthUnit.Undefined, s.Inline.Width.Unit);
        Assert.Equal(LengthUnit.Undefined, s.Inline.Height.Unit);
        Assert.Equal(10f, s.Position.X);
        Assert.Equal(20f, s.Position.Y);
        Assert.False(scene.Windows.HasStateChanged);
    }

    /// <summary>
    /// The reset of all windows also resets a closed one, a modal one, and one that is not resizable. Open
    /// states and the stack stay.
    /// </summary>
    [Fact]
    public void ResetAllPlacementsResetsEveryWindow()
    {
        WindowScene scene = new();
        WindowChrome m = WindowStateHelper.AddWindow(scene, new WindowDefinition.CreateInfo
        {
            Name = "m"u8,
            Panel = "m.panel"u8,
            DefaultPosition = new float2(60f, 70f),
            DefaultSize = new float2(200f, 150f),
            Modal = true,
        });
        WindowChrome n = WindowStateHelper.AddWindow(scene, new WindowDefinition.CreateInfo
        {
            Name = "n"u8,
            Panel = "n.panel"u8,
            DefaultPosition = new float2(80f, 40f),
            DefaultSize = new float2(200f, 150f),
            Resizable = false,
        });
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        WindowChrome b = scene.Windows.GetChrome("b"u8);
        scene.Windows.Open("a"u8);
        scene.Windows.Open("m"u8);
        scene.Settle();
        a.Position = new float2(200f, 300f);
        b.Position = new float2(9f, 9f);
        m.Position = new float2(5f, 6f);
        n.Position = new float2(7f, 8f);
        n.Size = new float2(300f, 250f);

        scene.Windows.ResetAllPlacements();

        Assert.Equal(new float2(50f, 50f), a.Position);
        Assert.Equal(new float2(150f, 100f), b.Position);
        Assert.Equal(new float2(60f, 70f), m.Position);
        Assert.Equal(new float2(80f, 40f), n.Position);
        Assert.Equal(new float2(200f, 150f), n.Size);
        Assert.True(scene.Windows.IsOpen("a"u8));
        Assert.True(scene.Windows.IsOpen("m"u8));
        Assert.False(scene.Windows.IsOpen("b"u8));
        Assert.Equal("am", scene.LayerNames());
    }

    /// <summary>An unknown name throws <see cref="ArgumentException"/> for the parameter <c>name</c>.</summary>
    [Fact]
    public void AnUnknownResetNameThrows()
    {
        WindowScene scene = new();

        ArgumentException e = Assert.Throws<ArgumentException>("name", () => scene.Windows.ResetPlacement("q"u8));

        Assert.StartsWith(UnknownWindowMessage, e.Message);
    }

    /// <summary>Pushes a press, one move, and a release at the given points, with an update after each event.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="from">The press point.</param>
    /// <param name="to">The move and release point.</param>
    private static void Drag(WindowScene scene, float2 from, float2 to)
    {
        scene.Push(UiEventType.PointerDown, from);
        scene.Settle();
        scene.Push(UiEventType.PointerMove, to);
        scene.Settle();
        scene.Push(UiEventType.PointerUp, to);
        scene.Settle();
    }

    /// <summary>The counting holder of a <see cref="WindowChrome.Moved"/> and <see cref="WindowChrome.Resized"/> pair.</summary>
    private sealed class Counter
    {
        /// <summary>The count of <see cref="WindowChrome.Moved"/> calls.</summary>
        public int Moves;

        /// <summary>The count of <see cref="WindowChrome.Resized"/> calls.</summary>
        public int Resizes;

        /// <summary>Adds one to the move count.</summary>
        /// <param name="chrome">The window that moved.</param>
        public void OnMoved(WindowChrome chrome) => Moves++;

        /// <summary>Adds one to the resize count.</summary>
        /// <param name="chrome">The window that resized.</param>
        public void OnResized(WindowChrome chrome) => Resizes++;
    }

    /// <summary>The exception of a content factory, copied from <see cref="WindowManagerTests"/>.</summary>
    private sealed class FactoryFailure : Exception
    {
    }
}
