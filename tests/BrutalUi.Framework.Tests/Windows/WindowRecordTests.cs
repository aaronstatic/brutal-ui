using System;
using System.Text;
using Brutal.Localization;
using Brutal.Numerics;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The tests of the window data model: <see cref="WindowMode"/> and <see cref="WindowDefinition"/>.
/// </summary>
public sealed class WindowRecordTests
{
    /// <summary>Gets the bytes of a text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The UTF-8 bytes.</returns>
    private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);

    /// <summary>Creates a window with a name, a panel, a title, a place, a size, and two modes.</summary>
    /// <returns>The window.</returns>
    private static WindowDefinition NewWindow()
    {
        return new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = "bag"u8,
            Panel = "bag.panel"u8,
            Title = "Bag"u8,
            DefaultPosition = new float2(40f, 60f),
            DefaultSize = new float2(320f, 200f),
            MinimumSize = new float2(160f, 120f),
            Modes = [new WindowMode("play"u8), new WindowMode("shop"u8)],
        });
    }

    [Fact]
    public void AWindowDefinitionHoldsEachValue()
    {
        LString title = new("windows.window-definition.bag", "Bag");

        WindowDefinition window = new(new WindowDefinition.CreateInfo
        {
            Name = "bag"u8,
            Panel = "bag.panel"u8,
            LocalizedTitle = title,
            DefaultPosition = new float2(40f, 60f),
            DefaultSize = new float2(320f, 200f),
            MinimumSize = new float2(160f, 120f),
            Resizable = false,
            Closable = false,
            Modal = true,
            Modes = [new WindowMode("play"u8), new WindowMode("shop"u8)],
        });

        Assert.True(window.Name.SequenceEqual("bag"u8));
        Assert.True(window.Panel.SequenceEqual("bag.panel"u8));
        Assert.True(window.Title.IsEmpty);
        Assert.Same(title, window.LocalizedTitle);
        Assert.Equal(40f, window.DefaultPosition.X);
        Assert.Equal(60f, window.DefaultPosition.Y);
        Assert.NotNull(window.DefaultSize);
        Assert.Equal(320f, window.DefaultSize!.Value.X);
        Assert.Equal(200f, window.DefaultSize!.Value.Y);
        Assert.Equal(160f, window.MinimumSize.X);
        Assert.Equal(120f, window.MinimumSize.Y);
        Assert.False(window.Resizable);
        Assert.False(window.Closable);
        Assert.True(window.Modal);
        Assert.Equal(2, window.ModeCount);
        Assert.True(window.GetModeName(0).SequenceEqual("play"u8));
        Assert.True(window.GetModeName(1).SequenceEqual("shop"u8));
    }

    [Fact]
    public void AWindowDefinitionHoldsEachDefault()
    {
        WindowDefinition window = new(new WindowDefinition.CreateInfo
        {
            Name = "bag"u8,
            Panel = "bag.panel"u8,
        });

        Assert.True(window.Title.IsEmpty);
        Assert.Null(window.LocalizedTitle);
        Assert.Equal(0f, window.DefaultPosition.X);
        Assert.Equal(0f, window.DefaultPosition.Y);
        Assert.Null(window.DefaultSize);
        Assert.Equal(0f, window.MinimumSize.X);
        Assert.Equal(0f, window.MinimumSize.Y);
        Assert.True(window.Resizable);
        Assert.True(window.Closable);
        Assert.False(window.Modal);
        Assert.Equal(0, window.ModeCount);
    }

    [Fact]
    public void AWindowDefinitionCopiesItsNamesAndItsTitle()
    {
        byte[] name = Bytes("bag");
        byte[] panel = Bytes("bag.panel");
        byte[] title = Bytes("Bag");

        WindowDefinition window = new(new WindowDefinition.CreateInfo
        {
            Name = name,
            Panel = panel,
            Title = title,
        });
        name[0] = (byte)'X';
        panel[0] = (byte)'X';
        title[0] = (byte)'X';

        Assert.True(window.Name.SequenceEqual("bag"u8));
        Assert.True(window.Panel.SequenceEqual("bag.panel"u8));
        Assert.True(window.Title.SequenceEqual("Bag"u8));
    }

    [Fact]
    public void AWindowModeHoldsACopyOfItsNameAndRejectsAnEmptyName()
    {
        byte[] name = Bytes("play");
        WindowMode mode = new(name);
        name[0] = (byte)'X';

        Assert.True(mode.Name.SequenceEqual("play"u8));

        WindowMode none = default;
        Assert.True(none.Name.IsEmpty);

        ArgumentException empty = Assert.Throws<ArgumentException>(() => new WindowMode(ReadOnlySpan<byte>.Empty));
        Assert.Equal("name", empty.ParamName);
    }

    [Fact]
    public void AWithCopyEqualsItsSource()
    {
        WindowDefinition window = NewWindow();
        WindowDefinition copy = window with { };

        Assert.Equal(window, copy);
        Assert.True(copy.Name.SequenceEqual("bag"u8));
        Assert.True(copy.Panel.SequenceEqual("bag.panel"u8));
        Assert.Equal(2, copy.ModeCount);
    }

    [Fact]
    public void TwoRecordsFromTwoCallsAreNotEqual()
    {
        Assert.NotEqual(NewWindow(), NewWindow());
    }

    [Fact]
    public void ToStringShowsTheNamesAsText()
    {
        Assert.Equal("WindowDefinition { Name = bag, Panel = bag.panel, ModeCount = 1 }", NewNamedWindow().ToString());
    }

    /// <summary>Creates a window with one mode so that the test sees a mode count of 1.</summary>
    /// <returns>The window.</returns>
    private static WindowDefinition NewNamedWindow()
    {
        return new WindowDefinition(new WindowDefinition.CreateInfo
        {
            Name = "bag"u8,
            Panel = "bag.panel"u8,
            Modes = [new WindowMode("play"u8)],
        });
    }

    [Fact]
    public void GetModeNameRejectsAnIndexOutsideTheRange()
    {
        WindowDefinition window = NewWindow();

        ArgumentOutOfRangeException negative = Assert.Throws<ArgumentOutOfRangeException>(() => window.GetModeName(-1));
        Assert.Equal("index", negative.ParamName);
        ArgumentOutOfRangeException past = Assert.Throws<ArgumentOutOfRangeException>(
            () => window.GetModeName(window.ModeCount));
        Assert.Equal("index", past.ParamName);
    }

    [Fact]
    public void ADefaultCreateInfoIsRejected()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(
            () => new WindowDefinition(default(WindowDefinition.CreateInfo)));
        Assert.Equal("info", error.ParamName);
    }

    [Fact]
    public void TheConstructorRejectsAnEmptyName()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo { Name = ReadOnlySpan<byte>.Empty, Panel = "bag.panel"u8 }));
        Assert.Equal("info", error.ParamName);
        Assert.Contains("The name of a window must not be empty.", error.Message);
    }

    [Fact]
    public void TheConstructorRejectsAnEmptyPanel()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo { Name = "bag"u8, Panel = ReadOnlySpan<byte>.Empty }));
        Assert.Equal("info", error.ParamName);
        Assert.Contains("The panel of a window must not be empty.", error.Message);
    }

    [Fact]
    public void TheConstructorRejectsBothATitleAndALocalizedTitle()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                Title = "Bag"u8,
                LocalizedTitle = new LString("windows.window-definition.bag", "Bag"),
            }));
        Assert.Equal("info", error.ParamName);
        Assert.Contains("Set Title or LocalizedTitle of the WindowDefinition.CreateInfo, not both.", error.Message);
    }

    [Fact]
    public void TheConstructorRejectsADefaultModeEntry()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                Modes = [new WindowMode("play"u8), default],
            }));
        Assert.Equal("info", error.ParamName);
        Assert.Contains("An entry of the mode list must not be empty.", error.Message);
    }

    [Fact]
    public void TheConstructorRejectsANonFinitePosition()
    {
        ArgumentException nanX = Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                DefaultPosition = new float2(float.NaN, 40f),
            }));
        Assert.Equal("info", nanX.ParamName);
        Assert.Contains("The default position of a window must hold finite numbers.", nanX.Message);

        Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                DefaultPosition = new float2(40f, float.NaN),
            }));

        Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                DefaultPosition = new float2(float.PositiveInfinity, 40f),
            }));

        Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                DefaultPosition = new float2(40f, float.NegativeInfinity),
            }));
    }

    [Fact]
    public void TheConstructorRejectsANonFiniteMinimumSize()
    {
        ArgumentException nanX = Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                MinimumSize = new float2(float.NaN, 120f),
            }));
        Assert.Equal("info", nanX.ParamName);
        Assert.Contains("The minimum size of a window must hold finite numbers of 0 or more.", nanX.Message);

        Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                MinimumSize = new float2(160f, float.NaN),
            }));

        Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                MinimumSize = new float2(float.PositiveInfinity, 120f),
            }));

        Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                MinimumSize = new float2(160f, float.NegativeInfinity),
            }));
    }

    [Fact]
    public void TheConstructorRejectsANonFiniteDefaultSize()
    {
        ArgumentException nanX = Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                DefaultSize = new float2(float.NaN, 200f),
            }));
        Assert.Equal("info", nanX.ParamName);
        Assert.Contains("The default size of a window must hold finite numbers of 0 or more.", nanX.Message);

        Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                DefaultSize = new float2(320f, float.NaN),
            }));

        Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                DefaultSize = new float2(float.PositiveInfinity, 200f),
            }));

        Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                DefaultSize = new float2(320f, float.NegativeInfinity),
            }));
    }

    [Fact]
    public void TheConstructorRejectsANegativeMinimumSize()
    {
        ArgumentException negativeX = Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                MinimumSize = new float2(-1f, 0f),
            }));
        Assert.Equal("info", negativeX.ParamName);
        Assert.Contains("The minimum size of a window must hold finite numbers of 0 or more.", negativeX.Message);

        Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                MinimumSize = new float2(0f, -1f),
            }));
    }

    [Fact]
    public void TheConstructorRejectsANegativeDefaultSize()
    {
        ArgumentException negativeX = Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                DefaultSize = new float2(-320f, 200f),
            }));
        Assert.Equal("info", negativeX.ParamName);
        Assert.Contains("The default size of a window must hold finite numbers of 0 or more.", negativeX.Message);

        Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                DefaultSize = new float2(320f, -200f),
            }));
    }

    [Fact]
    public void TheConstructorRejectsADefaultSizeBelowTheMinimumOnOneAxis()
    {
        ArgumentException lowY = Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                DefaultSize = new float2(320f, 100f),
                MinimumSize = new float2(160f, 120f),
            }));
        Assert.Equal("info", lowY.ParamName);
        Assert.Contains(
            "The default size of a window must not be smaller than its minimum size on an axis.", lowY.Message);

        Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                DefaultSize = new float2(100f, 200f),
                MinimumSize = new float2(160f, 120f),
            }));
    }

    [Fact]
    public void ADefaultSizeEqualToTheMinimumSizeIsValid()
    {
        WindowDefinition window = new(new WindowDefinition.CreateInfo
        {
            Name = "bag"u8,
            Panel = "bag.panel"u8,
            DefaultSize = new float2(160f, 120f),
            MinimumSize = new float2(160f, 120f),
        });

        Assert.NotNull(window.DefaultSize);
        Assert.Equal(160f, window.DefaultSize!.Value.X);
        Assert.Equal(120f, window.DefaultSize!.Value.Y);
        Assert.Equal(160f, window.MinimumSize.X);
        Assert.Equal(120f, window.MinimumSize.Y);
    }

    [Fact]
    public void ANegativeDefaultPositionIsValid()
    {
        WindowDefinition window = new(new WindowDefinition.CreateInfo
        {
            Name = "bag"u8,
            Panel = "bag.panel"u8,
            DefaultPosition = new float2(-40f, -60f),
        });

        Assert.Equal(-40f, window.DefaultPosition.X);
        Assert.Equal(-60f, window.DefaultPosition.Y);
    }

    [Fact]
    public void ASizeComponentOfZeroIsValid()
    {
        WindowDefinition window = new(new WindowDefinition.CreateInfo
        {
            Name = "bag"u8,
            Panel = "bag.panel"u8,
            DefaultSize = new float2(320f, 0f),
            MinimumSize = new float2(0f, 0f),
        });

        Assert.NotNull(window.DefaultSize);
        Assert.Equal(320f, window.DefaultSize!.Value.X);
        Assert.Equal(0f, window.DefaultSize!.Value.Y);
    }

    [Fact]
    public void TheConstructorRejectsARepeatedMode()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => new WindowDefinition(
            new WindowDefinition.CreateInfo
            {
                Name = "bag"u8,
                Panel = "bag.panel"u8,
                Modes = [new WindowMode("play"u8), new WindowMode("shop"u8), new WindowMode("play"u8)],
            }));
        Assert.Equal("info", error.ParamName);
        Assert.Contains("A window must not list a mode two times.", error.Message);
    }
}
