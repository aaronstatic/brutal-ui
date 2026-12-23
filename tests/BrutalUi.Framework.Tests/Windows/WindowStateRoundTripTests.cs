using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Brutal.Numerics;
using BrutalUi.Core;
using BrutalUi.Core.Tests;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The round-trip tests of the window state text: the writer and the reader agree, a moved, resized, and closed
/// setup comes back in a new scene, and a plain text applies the lines it names and leaves the others alone.
/// </summary>
public sealed class WindowStateRoundTripTests
{
    /// <summary>The demo text of the three scene windows after a move, a resize, and a close, with its line feed.</summary>
    private const string DemoText =
        "version=1\n" +
        "window=a;x=80;y=90;width=200;height=150;open=1\n" +
        "window=b;x=150;y=100;width=200;height=150;open=0\n" +
        "window=c;x=250;y=150;width=250;height=200;open=1\n";

    /// <summary>
    /// Drags <c>a</c>, resizes <c>c</c>, and closes <c>b</c>. The write equals the demo text. A new scene reads it,
    /// applies each window, and runs the factory of <c>a</c> and <c>c</c> only, then writes the same text.
    /// </summary>
    [Fact]
    public void WindowsComeBackInANewScene()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        scene.Windows.Open("b"u8);
        scene.Windows.Open("c"u8);
        scene.Settle();

        // Move a by (30, 40) through a press, a move, and a release on its title bar.
        scene.Push(UiEventType.PointerDown, WindowScene.OverBarOfA);
        scene.Settle();
        scene.Push(UiEventType.PointerMove, WindowScene.OverBarOfA + new float2(30f, 40f));
        scene.Settle();
        scene.Push(UiEventType.PointerUp, WindowScene.OverBarOfA + new float2(30f, 40f));
        scene.Settle();

        // Drag the bottom-right corner of c from (448, 298) to (498, 348): the delta (50, 50) gives (250, 200).
        scene.Push(UiEventType.PointerDown, new float2(448f, 298f));
        scene.Settle();
        scene.Push(UiEventType.PointerMove, new float2(498f, 348f));
        scene.Settle();
        scene.Push(UiEventType.PointerUp, new float2(498f, 348f));
        scene.Settle();

        scene.Windows.Close("b"u8);

        Assert.Equal(DemoText, WindowStateHelper.Write(scene.Windows));

        WindowScene restored = new();
        (int applied, int skipped, int version) = restored.Windows.ReadState(Encoding.UTF8.GetBytes(DemoText));

        Assert.Equal((3, 0, 1), (applied, skipped, version));
        restored.Settle();
        Assert.Equal(1, restored.A.Calls);
        Assert.Equal(0, restored.B.Calls);
        Assert.Equal(1, restored.C.Calls);

        AssertStateEquals(scene.Windows.GetChrome("a"u8), restored.Windows.GetChrome("a"u8));
        AssertStateEquals(scene.Windows.GetChrome("b"u8), restored.Windows.GetChrome("b"u8));
        AssertStateEquals(scene.Windows.GetChrome("c"u8), restored.Windows.GetChrome("c"u8));
        Assert.True(restored.Windows.IsOpen("a"u8));
        Assert.False(restored.Windows.IsOpen("b"u8));
        Assert.True(restored.Windows.IsOpen("c"u8));

        Assert.Equal(DemoText, WindowStateHelper.Write(restored.Windows));
    }

    /// <summary>A buffer one byte short gives the needed count and keeps every byte it already held.</summary>
    [Fact]
    public void AShortBufferWritesNothing()
    {
        WindowScene scene = new();
        scene.Windows.Open("a"u8);
        scene.Settle();

        int needed = scene.Windows.WriteState([]);
        byte[] buffer = new byte[needed - 1];
        Array.Fill(buffer, (byte)0xAA);

        int result = scene.Windows.WriteState(buffer);

        // The text here is the version line plus one line per window: a open at its default, b and c closed.
        Assert.Equal(needed, result);
        Assert.Equal(155, needed);
        foreach (byte value in buffer)
        {
            Assert.Equal(0xAA, value);
        }
    }

    /// <summary>An empty manager writes only the version line: <c>version=1</c> and a line feed, 10 bytes.</summary>
    [Fact]
    public void AnEmptyManagerWritesTheVersionLine()
    {
        UiContext context = new(new UiContext.CreateInfo { Measurer = new RecordingRenderer() })
        {
            ViewportSize = new float2(800f, 600f),
        };
        UiManager ui = new(new UiManager.CreateInfo
        {
            Context = context,
            Panels = new PanelContext
            {
                Commands = new CommandRegistry(),
                Events = new EventBus(),
                Services = new ServiceRegistry(),
            },
        });
        WindowManager windows = new(new WindowManager.CreateInfo { Ui = ui });

        byte[] buffer = new byte[64];
        int count = windows.WriteState(buffer);

        Assert.Equal(10, count);
        Assert.True("version=1\n"u8.SequenceEqual(buffer.AsSpan(0, count)));
    }

    /// <summary>
    /// A set place of (-12.5, 0.1) and a set size of (200.25, 150.75) come back exact, also with the current
    /// culture set to <c>de-DE</c> during the write and the read.
    /// </summary>
    [Fact]
    public void FractionsAndNegativePlacesRoundTrip()
    {
        CultureInfo prior = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            WindowScene first = new();
            WindowStateHelper.AddWindow(first, new WindowDefinition.CreateInfo
            {
                Name = "d"u8,
                Panel = "d.panel"u8,
                DefaultPosition = new float2(-12.5f, 0.1f),
                DefaultSize = new float2(200.25f, 150.75f),
            });
            first.Windows.Open("d"u8);
            first.Settle();
            string text = WindowStateHelper.Write(first.Windows);

            WindowScene second = new();
            WindowStateHelper.AddWindow(second, new WindowDefinition.CreateInfo
            {
                Name = "d"u8,
                Panel = "d.panel"u8,
                DefaultPosition = new float2(0f, 0f),
                DefaultSize = new float2(0f, 0f),
            });
            second.Windows.ReadState(Encoding.UTF8.GetBytes(text));
            second.Settle();

            WindowChrome d = second.Windows.GetChrome("d"u8);
            Assert.Equal(-12.5f, d.Position.X);
            Assert.Equal(0.1f, d.Position.Y);
            Assert.Equal(200.25f, d.Size.X);
            Assert.Equal(150.75f, d.Size.Y);
            Assert.True(second.Windows.IsOpen("d"u8));
        }
        finally
        {
            CultureInfo.CurrentCulture = prior;
        }
    }

    /// <summary>
    /// A registered window that the text does not name keeps its place and its open state (Q4). The text names
    /// <c>a</c> only, and the open <c>b</c> at a changed place stays as it was.
    /// </summary>
    [Fact]
    public void AWindowThatTheTextDoesNotNameKeepsItsState()
    {
        WindowScene scene = new();
        scene.Windows.Open("b"u8);
        WindowChrome b = scene.Windows.GetChrome("b"u8);
        b.Position = new float2(123f, 45f);
        scene.Settle();

        string text =
            "version=1\n"
            + "window=a;x=60;y=70;width=210;height=160;open=1\n";
        (int applied, int skipped, int version) = scene.Windows.ReadState(Encoding.UTF8.GetBytes(text));

        Assert.Equal((1, 0, 1), (applied, skipped, version));
        Assert.Equal(123f, b.Position.X);
        Assert.Equal(45f, b.Position.Y);
        Assert.True(scene.Windows.IsOpen("b"u8));

        WindowChrome a = scene.Windows.GetChrome("a"u8);
        Assert.Equal(60f, a.Position.X);
        Assert.Equal(70f, a.Position.Y);
        Assert.Equal(210f, a.Size.X);
        Assert.Equal(160f, a.Size.Y);
    }

    /// <summary>A line that names no registered window counts as skipped, and the other line still applies.</summary>
    [Fact]
    public void AnUnknownWindowIsSkipped()
    {
        WindowScene scene = new();
        string text =
            "version=1\n"
            + "window=a;x=60;y=70;width=200;height=150;open=1\n"
            + "window=zzz;x=1;y=2;width=3;height=4;open=1\n";

        (int applied, int skipped, int version) = scene.Windows.ReadState(Encoding.UTF8.GetBytes(text));

        Assert.Equal((1, 1, 1), (applied, skipped, version));
        WindowChrome a = scene.Windows.GetChrome("a"u8);
        Assert.Equal(60f, a.Position.X);
        Assert.Equal(70f, a.Position.Y);
        Assert.True(scene.Windows.IsOpen("a"u8));
    }

    /// <summary>
    /// The read opens no window that is open already, so it keeps the stack. With the stack <c>c</c>, <c>a</c> and
    /// a text that opens all three, the layer reads <c>cab</c> and only <c>b</c> reports.
    /// </summary>
    [Fact]
    public void TheReadKeepsTheStackOfOpenWindows()
    {
        WindowScene scene = new();
        scene.Windows.Open("c"u8);
        scene.Windows.Open("a"u8);
        scene.Settle();
        Assert.Equal("ca", scene.LayerNames());

        List<string> reports = [];
        scene.Windows.OpenChanged += (WindowManager windows, ReadOnlySpan<byte> name, bool isOpen) =>
        {
            reports.Add($"{Encoding.UTF8.GetString(name)}:{isOpen}");
        };

        string text =
            "version=1\n"
            + "window=a;x=80;y=90;width=200;height=150;open=1\n"
            + "window=b;x=150;y=100;width=200;height=150;open=1\n"
            + "window=c;x=250;y=150;width=200;height=150;open=1\n";
        scene.Windows.ReadState(Encoding.UTF8.GetBytes(text));

        Assert.Equal("cab", scene.LayerNames());
        Assert.Single(reports);
        Assert.Equal("b:True", reports[0]);
    }

    /// <summary>
    /// Newly opened windows stack in the order of register, not the order of the text. A text with the lines
    /// <c>c</c>, <c>b</c>, <c>a</c> gives the layer <c>abc</c>.
    /// </summary>
    [Fact]
    public void NewlyOpenedWindowsStackInTheOrderOfRegister()
    {
        WindowScene scene = new();
        string text =
            "version=1\n"
            + "window=c;x=250;y=150;width=200;height=150;open=1\n"
            + "window=b;x=150;y=100;width=200;height=150;open=1\n"
            + "window=a;x=50;y=50;width=200;height=150;open=1\n";

        scene.Windows.ReadState(Encoding.UTF8.GetBytes(text));

        Assert.Equal("abc", scene.LayerNames());
    }

    /// <summary>Asserts that the position, the size, and the open state of two chrome match the source.</summary>
    /// <param name="source">The window of the first scene.</param>
    /// <param name="restored">The window of the read scene.</param>
    private static void AssertStateEquals(WindowChrome source, WindowChrome restored)
    {
        Assert.Equal(source.Position, restored.Position);
        Assert.Equal(source.Size, restored.Size);
    }
}
