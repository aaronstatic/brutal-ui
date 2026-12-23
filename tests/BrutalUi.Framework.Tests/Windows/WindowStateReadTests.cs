using System;
using System.Collections.Generic;
using System.Text;
using Brutal.Numerics;
using BrutalUi.Core;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The read tests of the window state text: damaged texts apply no harm, the rules of the definition (resizable,
/// modal) hold in the write and the read, a small viewport keeps the title bar reachable, and the guard and the
/// re-entry rules of <see cref="WindowManager.ReadState"/> hold.
/// </summary>
public sealed class WindowStateReadTests
{
    /// <summary>The message of a call inside the mode diff, copied from <see cref="WindowManagerTests"/>.</summary>
    private const string ApplyingMessage = "A window manager must not change during the mode diff.";

    /// <summary>The message of a call from a binding handler, copied from <see cref="WindowManagerTests"/>.</summary>
    private const string BindingMessage =
        "A binding handler must not create a window manager and must not open, close, or toggle a window.";

    /// <summary>The message of an open of a window whose element a <see cref="UiContext"/> holds as a root.</summary>
    private const string ChromeIsRootMessage =
        "The element of the window is a root of the UiContext. The manager owns it, so do not add it as a root.";

    /// <summary>The good demo text: the version line and one line for each of <c>a</c>, <c>b</c>, and <c>c</c>.</summary>
    private const string GoodText =
        "version=1\n" +
        "window=a;x=80;y=90;width=200;height=150;open=1\n" +
        "window=b;x=150;y=100;width=200;height=150;open=0\n" +
        "window=c;x=250;y=150;width=250;height=200;open=1\n";

    /// <summary>The good line of <c>b</c>, used behind each bad line of the theory.</summary>
    private const string GoodBLine = "window=b;x=150;y=100;width=200;height=150;open=1";

    /// <summary>
    /// Each row is one bad line for <c>a</c>. The read skips it, applies the good <c>b</c> line behind it, and
    /// leaves the place, the size, and the open state of <c>a</c> untouched. A number with a NUL byte or with white
    /// space around it is a bad value.
    /// </summary>
    /// <param name="bad">The bad line.</param>
    [Theory]
    [InlineData("window=a;x=1")]
    [InlineData("window=a;y=1")]
    [InlineData("x=1;y=1")]
    [InlineData("window=;x=1;y=1")]
    [InlineData("window=a;x=1;y=1;z=3")]
    [InlineData("window=a;x=1;x=2;y=1")]
    [InlineData("window=a;x=1;y=1;")]
    [InlineData("window=a;x=;y=1")]
    [InlineData("window=a;x=abc;y=1")]
    [InlineData("window=a;x=1,5;y=1")]
    [InlineData("window=a;x=NaN;y=1")]
    [InlineData("window=a;x=Infinity;y=1")]
    [InlineData("window=a;x=1e999;y=1")]
    [InlineData("window=a;x=1\0;y=1")]
    [InlineData("window=a;x= 1 ;y=1")]
    [InlineData("window=a;x=1;y=1;width=0")]
    [InlineData("window=a;x=1;y=1;width=-5")]
    [InlineData("window=a;x=1;y=1;width=NaN")]
    [InlineData("window=a;x=1;y=1;height=0")]
    [InlineData("window=a;x=1;y=1;open=")]
    [InlineData("window=a;x=1;y=1;open=2")]
    [InlineData("window=a;x=1;y=1;open=true")]
    [InlineData("version=1")]
    public void ABadLineIsSkippedAndTheNextLineApplies(string bad)
    {
        WindowScene scene = new();
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        a.Position = new float2(11f, 22f);
        a.Size = new float2(300f, 250f);
        scene.Windows.Open("a"u8);
        scene.Settle();

        string text = "version=1\n" + bad + "\n" + GoodBLine + "\n";
        (int applied, int skipped, int version) = scene.Windows.ReadState(Encoding.UTF8.GetBytes(text));

        Assert.Equal((1, 1, 1), (applied, skipped, version));
        Assert.Equal(11f, a.Position.X);
        Assert.Equal(22f, a.Position.Y);
        Assert.Equal(300f, a.Size.X);
        Assert.Equal(250f, a.Size.Y);
        Assert.True(scene.Windows.IsOpen("a"u8));
        Assert.True(scene.Windows.IsOpen("b"u8));
    }

    /// <summary>
    /// Each row is one text with a missing or bad version line. The read applies nothing, skips nothing, and
    /// changes no window. It gives the version number it found, or 0 when it found none. A version value with a NUL
    /// byte or with white space around it is bad.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="expectedVersion">The version the read gives.</param>
    [Theory]
    [InlineData("", 0)]
    [InlineData("\n\n", 0)]
    [InlineData("window=a;x=1;y=1\n", 0)]
    [InlineData("version=\n", 0)]
    [InlineData("version=x\nwindow=a;x=1;y=1\n", 0)]
    [InlineData("version=1\0\nwindow=a;x=1;y=1\n", 0)]
    [InlineData("version= 1 \nwindow=a;x=1;y=1\n", 0)]
    [InlineData("version=99999999999\n", 0)]
    [InlineData("version=2\nwindow=a;x=1;y=1\n", 2)]
    [InlineData("version=-1\n", -1)]
    public void ABadVersionAppliesNothing(string text, int expectedVersion)
    {
        WindowScene scene = new();
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        a.Position = new float2(11f, 22f);
        a.Size = new float2(300f, 250f);

        (int applied, int skipped, int version) = scene.Windows.ReadState(Encoding.UTF8.GetBytes(text));

        Assert.Equal((0, 0, expectedVersion), (applied, skipped, version));
        Assert.Equal(11f, a.Position.X);
        Assert.Equal(22f, a.Position.Y);
        Assert.Equal(300f, a.Size.X);
        Assert.Equal(250f, a.Size.Y);
        Assert.False(scene.Windows.IsOpen("a"u8));
    }

    /// <summary>
    /// The byte order mark rule: the read skips a leading UTF-8 byte order mark. The marked text still names
    /// version 1, and the read applies each line after it.
    /// </summary>
    [Fact]
    public void ALeadingByteOrderMarkStillNamesTheVersion()
    {
        WindowScene scene = new();
        byte[] text = Encoding.UTF8.GetBytes(
            "\uFEFF"
            + "version=1\n"
            + "window=a;x=30;y=40;width=210;height=160;open=1\n");
        Assert.Equal((byte)0xEF, text[0]);
        Assert.Equal((byte)0xBB, text[1]);
        Assert.Equal((byte)0xBF, text[2]);

        (int applied, int skipped, int version) = scene.Windows.ReadState(text);

        Assert.Equal((1, 0, 1), (applied, skipped, version));
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        Assert.Equal(30f, a.Position.X);
        Assert.Equal(40f, a.Position.Y);
        Assert.Equal(210f, a.Size.X);
        Assert.Equal(160f, a.Size.Y);
        Assert.True(scene.Windows.IsOpen("a"u8));
    }

    /// <summary>
    /// A bad line, a good line, and a second good line for <c>a</c>: the first good line wins (A5), and the read
    /// counts the bad line and the second good line as skipped.
    /// </summary>
    [Fact]
    public void TheFirstGoodLineOfAWindowWins()
    {
        WindowScene scene = new();
        string text =
            "version=1\n"
            + "window=a;x=1\n"
            + "window=a;x=30;y=40;width=210;height=160;open=1\n"
            + "window=a;x=70;y=80;width=220;height=170;open=0\n";

        (int applied, int skipped, int version) = scene.Windows.ReadState(Encoding.UTF8.GetBytes(text));

        Assert.Equal((1, 2, 1), (applied, skipped, version));
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        Assert.Equal(30f, a.Position.X);
        Assert.Equal(40f, a.Position.Y);
        Assert.Equal(210f, a.Size.X);
        Assert.Equal(160f, a.Size.Y);
        Assert.True(scene.Windows.IsOpen("a"u8));
    }

    /// <summary>
    /// The reader accepts CR before LF, empty lines, and a last line with no LF. It also accepts any field order.
    /// </summary>
    [Fact]
    public void CarriageReturnsEmptyLinesAndFieldOrderAreAccepted()
    {
        WindowScene scene = new();
        string text =
            "version=1\r\n"
            + "\r\n"
            + "window=a;open=1;y=40;x=30;height=160;width=210\r\n"
            + "\n"
            + "window=b;open=1;x=10;y=20;width=200;height=150";

        (int applied, int skipped, int version) = scene.Windows.ReadState(Encoding.UTF8.GetBytes(text));

        Assert.Equal((2, 0, 1), (applied, skipped, version));
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        Assert.Equal(30f, a.Position.X);
        Assert.Equal(40f, a.Position.Y);
        Assert.Equal(210f, a.Size.X);
        Assert.Equal(160f, a.Size.Y);
        Assert.True(scene.Windows.IsOpen("a"u8));
        WindowChrome b = scene.Windows.GetChrome("b"u8);
        Assert.Equal(10f, b.Position.X);
        Assert.Equal(20f, b.Position.Y);
        Assert.True(scene.Windows.IsOpen("b"u8));
    }

    /// <summary>
    /// No byte sequence throws. The read runs on each prefix of the good text, and on the text with each byte
    /// replaced by each of six damage bytes. The applied count stays within the three windows.
    /// </summary>
    [Fact]
    public void NoDamagedTextThrows()
    {
        byte[] bytes = Encoding.UTF8.GetBytes(GoodText);
        byte[] damage = [(byte)0x00, (byte)';', (byte)'=', (byte)'\n', (byte)'9', (byte)0xFF];
        WindowScene scene = new();

        for (int cut = 0; cut <= bytes.Length; cut++)
        {
            (int applied, int _, int _) = scene.Windows.ReadState(bytes.AsSpan(0, cut));
            Assert.InRange(applied, 0, 3);
        }

        for (int i = 0; i < bytes.Length; i++)
        {
            foreach (byte value in damage)
            {
                byte[] copy = (byte[])bytes.Clone();
                copy[i] = value;
                (int applied, int _, int _) = scene.Windows.ReadState(copy);
                Assert.InRange(applied, 0, 3);
            }
        }
    }

    /// <summary>
    /// The name rule (A8): a window with the name <c>p;q</c> writes a line whose first field names no window. A
    /// read skips that line and changes nothing for <c>p</c>.
    /// </summary>
    [Fact]
    public void ANameWithASeparatorIsSkipped()
    {
        WindowScene scene = new();
        WindowChrome p = WindowStateHelper.AddWindow(scene, new WindowDefinition.CreateInfo
        {
            Name = "p;q"u8,
            Panel = "p.panel"u8,
            DefaultPosition = new float2(60f, 70f),
            DefaultSize = new float2(200f, 150f),
        });
        scene.Windows.Open("p;q"u8);

        string text = WindowStateHelper.Write(scene.Windows);
        Assert.Contains("window=p;q;x=60;y=70;width=200;height=150;open=1", text);

        p.Position = new float2(1f, 2f);
        (int applied, int skipped, int version) = scene.Windows.ReadState(Encoding.UTF8.GetBytes(text));

        Assert.Equal((3, 1, 1), (applied, skipped, version));
        Assert.Equal(1f, p.Position.X);
        Assert.Equal(2f, p.Position.Y);
        Assert.True(scene.Windows.IsOpen("p;q"u8));
    }

    /// <summary>
    /// The modal rule (A4): a modal window writes no open field. A closed modal window stays closed against
    /// <c>open=1</c>, an open one stays open against <c>open=0</c>, and both take the place and the size.
    /// </summary>
    [Fact]
    public void AModalWindowWritesNoOpenFieldAndKeepsItsOpenState()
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

        string openOne = "version=1\nwindow=m;x=30;y=40;width=210;height=160;open=1\n";
        (int applied, int skipped, int version) = scene.Windows.ReadState(Encoding.UTF8.GetBytes(openOne));
        Assert.Equal((1, 0, 1), (applied, skipped, version));
        Assert.False(scene.Windows.IsOpen("m"u8));
        Assert.Equal(30f, m.Position.X);
        Assert.Equal(210f, m.Size.X);
        Assert.Equal(160f, m.Size.Y);

        scene.Windows.Open("m"u8);
        string openZero = "version=1\nwindow=m;x=10;y=20;width=190;height=140;open=0\n";
        (applied, skipped, version) = scene.Windows.ReadState(Encoding.UTF8.GetBytes(openZero));
        Assert.Equal((1, 0, 1), (applied, skipped, version));
        Assert.True(scene.Windows.IsOpen("m"u8));
        Assert.Equal(10f, m.Position.X);
        Assert.Equal(20f, m.Position.Y);
        Assert.Equal(190f, m.Size.X);
        Assert.Equal(140f, m.Size.Y);

        string text = WindowStateHelper.Write(scene.Windows);
        Assert.Equal("window=m;x=10;y=20;width=190;height=140", LineOf(text, "window=m;"));
    }

    /// <summary>
    /// The resizable rule (Q7): a window with <c>Resizable</c> false in its definition writes no size field, and
    /// a size in the text changes nothing for it. A window with <c>Resizable</c> true in its definition and false
    /// on the live chrome still writes and reads its size.
    /// </summary>
    [Fact]
    public void AWindowThatIsNotResizableIgnoresTheSize()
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
        n.Size = new float2(300f, 250f);

        string text = WindowStateHelper.Write(scene.Windows);
        Assert.Equal("window=n;x=60;y=70;open=0", LineOf(text, "window=n;"));

        string read = "version=1\nwindow=n;x=10;y=20;width=310;height=260;open=1\n";
        (int applied, int skipped, int version) = scene.Windows.ReadState(Encoding.UTF8.GetBytes(read));
        Assert.Equal((1, 0, 1), (applied, skipped, version));
        Assert.Equal(10f, n.Position.X);
        Assert.Equal(20f, n.Position.Y);
        Assert.Equal(300f, n.Size.X);
        Assert.Equal(250f, n.Size.Y);
        Assert.True(scene.Windows.IsOpen("n"u8));

        WindowChrome r = WindowStateHelper.AddWindow(scene, new WindowDefinition.CreateInfo
        {
            Name = "r"u8,
            Panel = "r.panel"u8,
            DefaultPosition = new float2(100f, 100f),
            DefaultSize = new float2(200f, 150f),
        });
        r.Resizable = false;

        string rRead = "version=1\nwindow=r;x=40;y=50;width=220;height=170;open=1\n";
        (applied, skipped, version) = scene.Windows.ReadState(Encoding.UTF8.GetBytes(rRead));
        Assert.Equal((1, 0, 1), (applied, skipped, version));
        Assert.Equal(220f, r.Size.X);
        Assert.Equal(170f, r.Size.Y);

        string written = WindowStateHelper.Write(scene.Windows);
        Assert.Equal("window=r;x=40;y=50;width=220;height=170;open=1", LineOf(written, "window=r;"));
    }

    /// <summary>
    /// An axis that only the style sheet sizes writes no field (Q7): with no default size the line holds no size
    /// field, and with the default size (200, 0) it holds <c>width</c> only, also after a layout.
    /// </summary>
    [Fact]
    public void AnAxisOfTheSheetWritesNoField()
    {
        WindowScene scene = new();
        WindowStateHelper.AddWindow(scene, new WindowDefinition.CreateInfo
        {
            Name = "s"u8,
            Panel = "s.panel"u8,
            DefaultPosition = new float2(10f, 20f),
        });
        WindowStateHelper.AddWindow(scene, new WindowDefinition.CreateInfo
        {
            Name = "t"u8,
            Panel = "t.panel"u8,
            DefaultPosition = new float2(30f, 40f),
            DefaultSize = new float2(200f, 0f),
        });

        string text = WindowStateHelper.Write(scene.Windows);
        Assert.Equal("window=s;x=10;y=20;open=0", LineOf(text, "window=s;"));
        Assert.Equal("window=t;x=30;y=40;width=200;open=0", LineOf(text, "window=t;"));

        scene.Windows.Open("s"u8);
        scene.Windows.Open("t"u8);
        scene.Settle();

        string written = WindowStateHelper.Write(scene.Windows);
        Assert.Equal("window=s;x=10;y=20;open=1", LineOf(written, "window=s;"));
        Assert.Equal("window=t;x=30;y=40;width=200;open=1", LineOf(written, "window=t;"));
    }

    /// <summary>
    /// The default-size rule (A3): a good line with no size field gives the default size of the definition. A
    /// window with no default size ends with no set size on that axis.
    /// </summary>
    [Fact]
    public void AnOmittedSizeGivesTheDefaultSize()
    {
        WindowScene scene = new();
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        a.Size = new float2(300f, 250f);
        WindowChrome v = WindowStateHelper.AddWindow(scene, new WindowDefinition.CreateInfo
        {
            Name = "v"u8,
            Panel = "v.panel"u8,
            DefaultPosition = new float2(10f, 20f),
        });
        v.Size = new float2(260f, 240f);

        string text =
            "version=1\n"
            + "window=a;x=60;y=70;open=1\n"
            + "window=v;x=1;y=2;open=0\n";
        (int applied, int skipped, int version) = scene.Windows.ReadState(Encoding.UTF8.GetBytes(text));

        Assert.Equal((2, 0, 1), (applied, skipped, version));
        Assert.Equal(200f, a.Size.X);
        Assert.Equal(150f, a.Size.Y);
        Assert.Equal(LengthUnit.Undefined, v.Inline.Width.Unit);
        Assert.Equal(LengthUnit.Undefined, v.Inline.Height.Unit);
    }

    /// <summary>
    /// The set-value rule (A1): a text with 50 by 40 on a window with the minimum (120, 80) shows 120 by 80 in
    /// the layout, and the next write still gives the set size.
    /// </summary>
    [Fact]
    public void TheMinimumSizeHolds()
    {
        WindowScene scene = new();
        WindowChrome w = WindowStateHelper.AddWindow(scene, new WindowDefinition.CreateInfo
        {
            Name = "w"u8,
            Panel = "w.panel"u8,
            DefaultPosition = new float2(10f, 20f),
            DefaultSize = new float2(200f, 150f),
            MinimumSize = new float2(120f, 80f),
        });

        string text = "version=1\nwindow=w;x=10;y=20;width=50;height=40;open=1\n";
        (int applied, int skipped, int version) = scene.Windows.ReadState(Encoding.UTF8.GetBytes(text));
        Assert.Equal((1, 0, 1), (applied, skipped, version));

        scene.Settle();
        Assert.Equal(120f, w.Layout.Rect.Z, 2);
        Assert.Equal(80f, w.Layout.Rect.W, 2);

        string written = WindowStateHelper.Write(scene.Windows);
        Assert.Equal("window=w;x=10;y=20;width=50;height=40;open=1", LineOf(written, "window=w;"));
    }

    /// <summary>
    /// The set-value rule (A1) with a viewport: in a viewport of 400 by 300 a text puts <c>a</c> at (2000, 2000),
    /// the layout shows the title bar, and the set place stays. When the viewport grows, the window shows at its
    /// set place again.
    /// </summary>
    [Fact]
    public void ASmallViewportKeepsTheTitleBarReachable()
    {
        WindowScene scene = new();
        scene.Context.ViewportSize = new float2(400f, 300f);
        WindowChrome a = scene.Windows.GetChrome("a"u8);

        string text = "version=1\nwindow=a;x=2000;y=2000;width=200;height=150;open=1\n";
        (int applied, int skipped, int version) = scene.Windows.ReadState(Encoding.UTF8.GetBytes(text));
        Assert.Equal((1, 0, 1), (applied, skipped, version));

        scene.Settle();
        Assert.Equal(276f, a.Layout.Rect.Y);
        Assert.InRange(a.Layout.Rect.X, 0f, 352f);
        Assert.Equal(2000f, a.Position.X);
        Assert.Equal(2000f, a.Position.Y);

        scene.Context.ViewportSize = new float2(3000f, 3000f);
        scene.Settle();
        Assert.Equal(2000f, a.Layout.Rect.X, 2);
        Assert.Equal(2000f, a.Layout.Rect.Y, 2);
    }

    /// <summary>
    /// The guard rule, first message: a read from a binding handler throws with the full binding message before
    /// the parse, so nothing changes. Setup copied from <c>AnOpenFromABindingHandlerThrows</c>.
    /// </summary>
    [Fact]
    public void AReadFromABindingHandlerThrows()
    {
        WindowScene scene = new();
        byte[] text = Encoding.UTF8.GetBytes("version=1\nwindow=a;x=30;y=40;width=200;height=150;open=1\n");
        AddBinding(scene.Context, () => scene.Windows.ReadState(text));

        InvalidOperationException e = Assert.Throws<InvalidOperationException>(scene.Settle);

        Assert.Equal(BindingMessage, e.Message);
        Assert.False(scene.Windows.IsOpen("a"u8));
        Assert.Equal(0, scene.A.Calls);
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        Assert.Equal(50f, a.Position.X);
        Assert.Equal(50f, a.Position.Y);
    }

    /// <summary>
    /// The guard rule, second message: a read from a panel factory inside the mode diff throws with the full
    /// applying message and changes nothing. Setup copied from <c>AnOpenInTheModeDiffThrowsAndTheTargetStays</c>.
    /// </summary>
    [Fact]
    public void AReadInTheModeDiffThrowsAndTheTargetStays()
    {
        WindowScene scene = new();
        byte[] text = Encoding.UTF8.GetBytes("version=1\nwindow=a;x=30;y=40;width=200;height=150;open=1\n");
        bool run = true;
        AddModeWithFactory(scene.Ui, () =>
        {
            if (run)
            {
                scene.Windows.ReadState(text);
            }
        });
        scene.Ui.SetMode("bad"u8);

        InvalidOperationException e = Assert.Throws<InvalidOperationException>(scene.Settle);

        Assert.Equal(ApplyingMessage, e.Message);
        Assert.False(scene.Windows.IsOpen("a"u8));
        Assert.NotNull(scene.Ui.TargetMode);

        run = false;
        scene.Settle();
        Assert.True(scene.Ui.CurrentMode!.Name.SequenceEqual("bad"u8));
        Assert.Null(scene.Ui.TargetMode);
        Assert.False(scene.Windows.IsOpen("a"u8));
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        Assert.Equal(50f, a.Position.X);
        Assert.Equal(50f, a.Position.Y);
    }

    /// <summary>
    /// A panel factory that throws: the same exception object leaves the read with no wrap (A2), the window
    /// stays closed, and the places of all named windows are set.
    /// </summary>
    [Fact]
    public void AFactoryThatThrowsLeavesThePlacesSetAndTheWindowClosed()
    {
        WindowScene scene = new();
        FactoryFailure failure = new();
        scene.A.Inside = () => throw failure;
        byte[] text = Encoding.UTF8.GetBytes(
            "version=1\n"
            + "window=a;x=30;y=40;width=210;height=160;open=1\n"
            + "window=b;x=10;y=20;width=200;height=150;open=1\n");

        FactoryFailure thrown = Assert.Throws<FactoryFailure>(
            () =>
            {
                scene.Windows.ReadState(text);
            });

        Assert.Same(failure, thrown);
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        WindowChrome b = scene.Windows.GetChrome("b"u8);
        Assert.False(scene.Windows.IsOpen("a"u8));
        Assert.False(scene.Windows.IsOpen("b"u8));
        Assert.Null(a.Content);
        Assert.Equal(30f, a.Position.X);
        Assert.Equal(40f, a.Position.Y);
        Assert.Equal(210f, a.Size.X);
        Assert.Equal(10f, b.Position.X);
        Assert.Equal(20f, b.Position.Y);
    }

    /// <summary>
    /// An <see cref="WindowManager.OpenChanged"/> handler that throws: the same exception object leaves the read
    /// with no wrap (A2). The reported window holds its new open state, because the report comes after the state
    /// change. The later windows keep theirs, and their factories run no call. The places of all named windows are
    /// set, and the read stores no compare state.
    /// </summary>
    [Fact]
    public void AHandlerThatThrowsLeavesThePlacesSetAndTheLaterWindowsClosed()
    {
        WindowScene scene = new();
        ReportFailure failure = new();
        scene.Windows.OpenChanged += (WindowManager windows, ReadOnlySpan<byte> name, bool isOpen) =>
        {
            if (isOpen && name.SequenceEqual("a"u8))
            {
                throw failure;
            }
        };

        byte[] text = Encoding.UTF8.GetBytes(
            "version=1\n"
            + "window=a;x=30;y=40;width=210;height=160;open=1\n"
            + "window=b;x=10;y=20;width=200;height=150;open=1\n"
            + "window=c;x=20;y=25;width=200;height=150;open=1\n");

        ReportFailure thrown = Assert.Throws<ReportFailure>(
            () =>
            {
                scene.Windows.ReadState(text);
            });

        Assert.Same(failure, thrown);
        Assert.True(scene.Windows.IsOpen("a"u8));
        Assert.False(scene.Windows.IsOpen("b"u8));
        Assert.False(scene.Windows.IsOpen("c"u8));
        Assert.Equal(1, scene.A.Calls);
        Assert.Equal(0, scene.C.Calls);
        Assert.True(scene.Windows.HasStateChanged);
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        WindowChrome c = scene.Windows.GetChrome("c"u8);
        Assert.Equal(30f, a.Position.X);
        Assert.Equal(40f, a.Position.Y);
        Assert.Equal(210f, a.Size.X);
        Assert.Equal(20f, c.Position.X);
        Assert.Equal(25f, c.Position.Y);
        Assert.Null(c.Content);
    }

    /// <summary>
    /// A window whose element the context holds as a root: the read throws <see cref="InvalidOperationException"/>
    /// in the open path, with the message of <see cref="WindowManager.Open(ReadOnlySpan{byte})"/>. The window stays
    /// closed, its factory runs no call, the earlier window holds its open state, and the places of all named
    /// windows are set.
    /// </summary>
    [Fact]
    public void AReadOfAWindowWhoseElementIsARootThrowsAndSetsThePlaces()
    {
        WindowScene scene = new();
        WindowChrome b = scene.Windows.GetChrome("b"u8);
        scene.Context.AddRoot(b);

        byte[] text = Encoding.UTF8.GetBytes(
            "version=1\n"
            + "window=a;x=30;y=40;width=210;height=160;open=1\n"
            + "window=b;x=10;y=20;width=200;height=150;open=1\n"
            + "window=c;x=20;y=25;width=200;height=150;open=1\n");

        InvalidOperationException e = Assert.Throws<InvalidOperationException>(
            () =>
            {
                scene.Windows.ReadState(text);
            });

        Assert.Equal(ChromeIsRootMessage, e.Message);
        Assert.True(scene.Windows.IsOpen("a"u8));
        Assert.False(scene.Windows.IsOpen("b"u8));
        Assert.False(scene.Windows.IsOpen("c"u8));
        Assert.Equal(0, scene.B.Calls);
        Assert.Equal(0, scene.C.Calls);
        Assert.Null(b.Content);
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        WindowChrome c = scene.Windows.GetChrome("c"u8);
        Assert.Equal(30f, a.Position.X);
        Assert.Equal(40f, a.Position.Y);
        Assert.Equal(10f, b.Position.X);
        Assert.Equal(20f, b.Position.Y);
        Assert.Equal(20f, c.Position.X);
        Assert.Equal(25f, c.Position.Y);
    }

    /// <summary>
    /// The re-entry rule for a later window: a handler that opens <c>c</c> at the report of <c>a</c> loses,
    /// because the line of <c>c</c> comes later in the order of register and names <c>c</c> as closed.
    /// </summary>
    [Fact]
    public void AHandlerThatOpensALaterWindowLosesToTheText()
    {
        WindowScene scene = new();
        scene.Windows.OpenChanged += (WindowManager windows, ReadOnlySpan<byte> name, bool isOpen) =>
        {
            if (isOpen && name.SequenceEqual("a"u8))
            {
                windows.Open("c"u8);
            }
        };

        byte[] text = Encoding.UTF8.GetBytes(
            "version=1\n"
            + "window=a;x=30;y=40;width=200;height=150;open=1\n"
            + "window=c;x=20;y=25;width=200;height=150;open=0\n");
        scene.Windows.ReadState(text);

        Assert.True(scene.Windows.IsOpen("a"u8));
        Assert.False(scene.Windows.IsOpen("c"u8));
        WindowChrome c = scene.Windows.GetChrome("c"u8);
        Assert.Equal(20f, c.Position.X);
        Assert.Equal(25f, c.Position.Y);
    }

    /// <summary>
    /// The re-entry rule for an earlier window: a handler that closes <c>a</c> at the report of <c>c</c> wins,
    /// because <c>a</c> already had its turn in the order of register.
    /// </summary>
    [Fact]
    public void AHandlerThatClosesAnEarlierWindowWins()
    {
        WindowScene scene = new();
        scene.Windows.OpenChanged += (WindowManager windows, ReadOnlySpan<byte> name, bool isOpen) =>
        {
            if (isOpen && name.SequenceEqual("c"u8))
            {
                windows.Close("a"u8);
            }
        };

        byte[] text = Encoding.UTF8.GetBytes(
            "version=1\n"
            + "window=a;x=30;y=40;width=200;height=150;open=1\n"
            + "window=c;x=20;y=25;width=200;height=150;open=1\n");
        scene.Windows.ReadState(text);

        Assert.False(scene.Windows.IsOpen("a"u8));
        Assert.True(scene.Windows.IsOpen("c"u8));
    }

    /// <summary>
    /// The re-entry rule for a handler that calls <see cref="WindowManager.ReadState"/>: the inner read finishes
    /// first, and the outer read then goes on with its later windows. The outer line of <c>c</c> wins at its turn,
    /// so <c>c</c> ends closed, also after the inner read opened it.
    /// </summary>
    [Fact]
    public void AHandlerThatCallsReadStateFinishesTheInnerReadFirst()
    {
        WindowScene scene = new();
        byte[] innerText = Encoding.UTF8.GetBytes(
            "version=1\n"
            + "window=b;x=10;y=20;width=200;height=150;open=1\n"
            + "window=c;x=20;y=25;width=200;height=150;open=1\n");
        byte[] outerText = Encoding.UTF8.GetBytes(
            "version=1\n"
            + "window=a;x=30;y=40;width=210;height=160;open=1\n"
            + "window=b;x=100;y=110;width=200;height=150;open=1\n"
            + "window=c;x=250;y=260;width=250;height=200;open=0\n");

        List<string> reports = [];
        bool ran = false;
        (int Applied, int Skipped, int Version) innerResult = default;
        scene.Windows.OpenChanged += (WindowManager windows, ReadOnlySpan<byte> name, bool isOpen) =>
        {
            reports.Add($"{Encoding.UTF8.GetString(name)}:{isOpen}");
            if (ran || !name.SequenceEqual("a"u8))
            {
                return;
            }

            ran = true;
            innerResult = windows.ReadState(innerText);
        };

        (int Applied, int Skipped, int Version) outerResult = scene.Windows.ReadState(outerText);

        Assert.Equal((2, 0, 1), innerResult);
        Assert.Equal((3, 0, 1), outerResult);
        Assert.Equal(4, reports.Count);
        Assert.Equal("a:True", reports[0]);
        Assert.Equal("b:True", reports[1]);
        Assert.Equal("c:True", reports[2]);
        Assert.Equal("c:False", reports[3]);
        Assert.True(scene.Windows.IsOpen("a"u8));
        Assert.True(scene.Windows.IsOpen("b"u8));
        Assert.False(scene.Windows.IsOpen("c"u8));
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        WindowChrome b = scene.Windows.GetChrome("b"u8);
        WindowChrome c = scene.Windows.GetChrome("c"u8);
        Assert.Equal(30f, a.Position.X);
        Assert.Equal(40f, a.Position.Y);
        Assert.Equal(10f, b.Position.X);
        Assert.Equal(20f, b.Position.Y);
        Assert.Equal(20f, c.Position.X);
        Assert.Equal(25f, c.Position.Y);
    }

    /// <summary>
    /// A factory that registers two more windows: the read finishes, and the new windows stay closed at their
    /// defaults. The index of register of each older window stays.
    /// </summary>
    [Fact]
    public void AFactoryThatRegistersWindowsLeavesThemClosedAtTheirDefaults()
    {
        WindowScene scene = new();
        scene.A.Inside = () =>
        {
            WindowStateHelper.AddWindow(scene, new WindowDefinition.CreateInfo
            {
                Name = "d"u8,
                Panel = "d.panel"u8,
                DefaultPosition = new float2(70f, 80f),
                DefaultSize = new float2(210f, 160f),
            });
            WindowStateHelper.AddWindow(scene, new WindowDefinition.CreateInfo
            {
                Name = "e"u8,
                Panel = "e.panel"u8,
                DefaultPosition = new float2(90f, 100f),
                DefaultSize = new float2(220f, 170f),
            });
        };

        byte[] text = Encoding.UTF8.GetBytes("version=1\nwindow=a;x=30;y=40;width=200;height=150;open=1\n");
        (int applied, int skipped, int version) = scene.Windows.ReadState(text);

        Assert.Equal((1, 0, 1), (applied, skipped, version));
        Assert.True(scene.Windows.IsOpen("a"u8));
        Assert.False(scene.Windows.IsOpen("d"u8));
        Assert.False(scene.Windows.IsOpen("e"u8));
        WindowChrome d = scene.Windows.GetChrome("d"u8);
        WindowChrome e = scene.Windows.GetChrome("e"u8);
        Assert.Equal(70f, d.Position.X);
        Assert.Equal(80f, d.Position.Y);
        Assert.Equal(210f, d.Size.X);
        Assert.Equal(90f, e.Position.X);
        Assert.Equal(100f, e.Position.Y);
        Assert.Equal(220f, e.Size.X);
    }

    /// <summary>
    /// <see cref="WindowManager.OpenChanged"/> gets one report for each changed window, with the name and the
    /// new state, and no report for the window whose state already matches the text.
    /// </summary>
    [Fact]
    public void OpenChangedReportsEachChangedWindowOnce()
    {
        WindowScene scene = new();
        scene.Windows.Open("b"u8);
        scene.Windows.Open("c"u8);
        scene.Settle();

        List<string> reports = [];
        scene.Windows.OpenChanged += (WindowManager windows, ReadOnlySpan<byte> name, bool isOpen) =>
        {
            reports.Add($"{Encoding.UTF8.GetString(name)}:{isOpen}");
        };

        byte[] text = Encoding.UTF8.GetBytes(
            "version=1\n"
            + "window=a;x=30;y=40;width=200;height=150;open=1\n"
            + "window=b;x=150;y=100;width=200;height=150;open=1\n"
            + "window=c;x=250;y=150;width=200;height=150;open=0\n");
        scene.Windows.ReadState(text);

        Assert.Equal(2, reports.Count);
        Assert.Equal("a:True", reports[0]);
        Assert.Equal("c:False", reports[1]);
    }

    /// <summary>
    /// Gives the one state-text line that starts with a prefix. The test fails when no line or a second line
    /// starts with it.
    /// </summary>
    /// <param name="text">A full state text.</param>
    /// <param name="prefix">The start of the wanted line, for example <c>window=m;</c>.</param>
    /// <returns>The line, with no line feed.</returns>
    private static string LineOf(string text, string prefix)
    {
        string found = null!;
        int hits = 0;
        foreach (string line in text.Split('\n'))
        {
            if (line.StartsWith(prefix, StringComparison.Ordinal))
            {
                hits++;
                found = line;
            }
        }

        Assert.Equal(1, hits);
        return found;
    }

    /// <summary>Adds a root whose binding handler runs code in the next update. Copied from <see cref="WindowManagerTests"/>.</summary>
    /// <param name="context">The context.</param>
    /// <param name="inside">The code.</param>
    private static void AddBinding(UiContext context, Action inside)
    {
        Element root = new() { IsPickable = false };
        root.AddBinding(new FakeSource(), (_, _) => inside(), null);
        context.AddRoot(root);
    }

    /// <summary>
    /// Registers a panel and a mode <c>bad</c> in the layout <c>wide</c>. The factory of the panel runs code
    /// inside the mode diff. Copied from <see cref="WindowManagerTests"/>.
    /// </summary>
    /// <param name="ui">The manager. It must hold the layout <c>wide</c>.</param>
    /// <param name="inside">The code.</param>
    private static void AddModeWithFactory(UiManager ui, Action inside)
    {
        ContentFactory factory = new() { Inside = inside };
        ui.Register(new PanelDefinition("bad.panel"u8, "main"u8, factory.Create));
        ModePanel[] entries = [new ModePanel("main"u8, "bad.panel"u8)];
        ui.Register(new ModeDefinition("bad"u8, "wide"u8, entries));
    }

    /// <summary>A source with a new version 1, as the version of a store. Copied from <see cref="WindowManagerTests"/>.</summary>
    private sealed class FakeSource : IBindingSource
    {
        /// <inheritdoc />
        public ulong Version { get; } = 1;
    }

    /// <summary>The exception of a content factory. Copied from <see cref="WindowManagerTests"/>.</summary>
    private sealed class FactoryFailure : Exception
    {
    }

    /// <summary>
    /// The exception of an <see cref="WindowManager.OpenChanged"/> handler. Copied from
    /// <see cref="WindowOpenCloseTests"/>.
    /// </summary>
    private sealed class ReportFailure : Exception
    {
    }
}
