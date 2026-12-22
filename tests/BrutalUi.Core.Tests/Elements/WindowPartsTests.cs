using System;
using Brutal.Localization;
using Brutal.Numerics;
using Xunit;

namespace BrutalUi.Core.Tests;

/// <summary>
/// Tests of the parts of <see cref="WindowChrome"/>: the tree order, the classes, the type ids, the sheet rules,
/// the <see cref="WindowChrome.Content"/> setter, and the <see cref="WindowChrome.Position"/> property.
/// </summary>
/// <remarks>
/// The scene is <see cref="WindowTree"/>. The sheet tests intern the four part classes by their production names,
/// which the <see cref="WindowChrome"/> constructor already interns, and the type selector <c>WindowChrome</c>.
/// </remarks>
public sealed class WindowPartsTests
{
    /// <summary>The sheet fill of the window.</summary>
    private static readonly Rgba8 WindowFill = new(18, 32, 46, 255);

    /// <summary>The sheet fill of the title bar.</summary>
    private static readonly Rgba8 BarFill = new(38, 64, 96, 255);

    /// <summary>The sheet fill of the title.</summary>
    private static readonly Rgba8 TitleFill = new(64, 128, 96, 255);

    /// <summary>The sheet fill of the close button.</summary>
    private static readonly Rgba8 CloseFill = new(192, 64, 64, 255);

    /// <summary>The sheet fill of the content area.</summary>
    private static readonly Rgba8 ContentFill = new(128, 96, 208, 255);

    /// <summary>The constructor builds the fixed tree: the bar at index 0 with the title and the button, and the content area at index 1.</summary>
    [Fact]
    public void TheTreeOrderIsBarThenContent()
    {
        WindowTree tree = new();

        Assert.Equal(10, tree.Window.Children.Count);
        Assert.Same(tree.Window.TitleBar, tree.Window.Children[0]);
        Assert.Same(tree.Window.ContentArea, tree.Window.Children[1]);
        Assert.Same(tree.Window, tree.Window.TitleBar.Parent);
        Assert.Same(tree.Window, tree.Window.ContentArea.Parent);

        Assert.Equal(2, tree.Window.TitleBar.Children.Count);
        Assert.Same(tree.Window.TitleLabel, tree.Window.TitleBar.Children[0]);
        Assert.Same(tree.Window.CloseButton, tree.Window.TitleBar.Children[1]);
        Assert.Same(tree.Window.TitleBar, tree.Window.TitleLabel.Parent);
        Assert.Same(tree.Window.TitleBar, tree.Window.CloseButton.Parent);

        Assert.Equal(0, tree.Window.ContentArea.Children.Count);
        Assert.False(tree.Window.TitleLabel.IsPickable);
        Assert.True(tree.Window.TitleBar.IsPickable);
        Assert.True(tree.Window.ContentArea.IsPickable);
    }

    /// <summary>Each part carries exactly its own class, and the window carries no class.</summary>
    [Fact]
    public void ThePartsCarryTheirClasses()
    {
        WindowTree tree = new();
        ClassId barClass = ClassName.Intern("window-title-bar");
        ClassId titleClass = ClassName.Intern("window-title");
        ClassId closeClass = ClassName.Intern("window-close");
        ClassId contentClass = ClassName.Intern("window-content");

        Assert.Equal(0, tree.Window.Classes.Count);

        Assert.Equal(1, tree.Window.TitleBar.Classes.Count);
        Assert.Equal(barClass, tree.Window.TitleBar.Classes[0]);

        Assert.Equal(1, tree.Window.TitleLabel.Classes.Count);
        Assert.Equal(titleClass, tree.Window.TitleLabel.Classes[0]);

        Assert.Equal(1, tree.Window.CloseButton.Classes.Count);
        Assert.Equal(closeClass, tree.Window.CloseButton.Classes[0]);

        Assert.Equal(1, tree.Window.ContentArea.Classes.Count);
        Assert.Equal(contentClass, tree.Window.ContentArea.Classes[0]);
    }

    /// <summary>The window has the type id <c>WindowChrome</c>. The bar does not override it, so the bar and the content area have <c>Element</c>.</summary>
    [Fact]
    public void TheWindowHasItsTypeIdAndTheBarHasTheElementOne()
    {
        WindowTree tree = new();

        Assert.Equal(ElementType.Intern("WindowChrome"), tree.Window.TypeId);
        Assert.Equal(ElementType.Intern("Element"), tree.Window.TitleBar.TypeId);
        Assert.Equal(ElementType.Intern("Element"), tree.Window.ContentArea.TypeId);
        Assert.Equal(ElementType.Intern("Label"), tree.Window.TitleLabel.TypeId);
        Assert.Equal(ElementType.Intern("Button"), tree.Window.CloseButton.TypeId);
    }

    /// <summary>A sheet with the type selector of the window and the four part classes reaches each part.</summary>
    [Fact]
    public void ASheetStylesTheWindowAndEachPart()
    {
        WindowTree tree = new();
        StyleSheet sheet = new StyleSheet.Builder()
            .Add(
                Selector.For(new CompoundSelector { Type = ElementType.Intern("WindowChrome") }),
                new StyleProperties { BackgroundColor = WindowFill })
            .Add(
                Selector.For(new CompoundSelector { Class = ClassName.Intern("window-title-bar") }),
                new StyleProperties { BackgroundColor = BarFill })
            .Add(
                Selector.For(new CompoundSelector { Class = ClassName.Intern("window-title") }),
                new StyleProperties { BackgroundColor = TitleFill })
            .Add(
                Selector.For(new CompoundSelector { Class = ClassName.Intern("window-close") }),
                new StyleProperties { BackgroundColor = CloseFill })
            .Add(
                Selector.For(new CompoundSelector { Class = ClassName.Intern("window-content") }),
                new StyleProperties { BackgroundColor = ContentFill })
            .Build();
        tree.Context.AddSheet(sheet);
        tree.Settle();

        Assert.Equal(WindowFill, tree.Window.Style.BackgroundColor);
        Assert.Equal(BarFill, tree.Window.TitleBar.Style.BackgroundColor);
        Assert.Equal(TitleFill, tree.Window.TitleLabel.Style.BackgroundColor);
        Assert.Equal(CloseFill, tree.Window.CloseButton.Style.BackgroundColor);
        Assert.Equal(ContentFill, tree.Window.ContentArea.Style.BackgroundColor);
        Assert.NotEqual(WindowFill, tree.Root!.Style.BackgroundColor);
    }

    /// <summary>
    /// A sheet rule <c>left: 0</c> and <c>right: 0</c> on the window moves nothing and sizes nothing: the inline
    /// <c>Position = Absolute</c> with <see cref="Length.Auto"/> <c>Right</c> and <c>Bottom</c> win, so the window
    /// keeps its place and its size.
    /// </summary>
    [Fact]
    public void ASheetLeftAndRightMoveAndSizeNothing()
    {
        WindowTree tree = new();
        StyleSheet sheet = new StyleSheet.Builder()
            .Add(
                Selector.For(new CompoundSelector { Type = ElementType.Intern("WindowChrome") }),
                new StyleProperties { Left = Length.Px(0f), Right = Length.Px(0f) })
            .Build();
        tree.Context.AddSheet(sheet);
        tree.Settle();

        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);
        Assert.Equal(new float4(100f, 100f, 300f, 200f), PointerTree.ViewportRect(tree.Window));
    }

    /// <summary>Each path of <see cref="WindowChrome.Content"/>: set, replace, the same root, <see langword="null"/>, and a bad root.</summary>
    [Fact]
    public void TheContentSetterWalksEachPath()
    {
        WindowTree tree = new();
        Assert.Null(tree.Window.Content);

        Element first = new() { Name = "first" };
        tree.Window.Content = first;
        Assert.Same(first, tree.Window.Content);
        Assert.Same(tree.Window.ContentArea, first.Parent);
        Assert.Equal(1, tree.Window.ContentArea.Children.Count);

        // Replace: the new root leaves its old parent first, and the old root leaves the content area.
        Element second = new() { Name = "second" };
        Element holder = new() { Name = "holder" };
        holder.Children.Add(second);
        tree.Window.Content = second;
        Assert.Same(second, tree.Window.Content);
        Assert.Same(tree.Window.ContentArea, second.Parent);
        Assert.Equal(0, holder.Children.Count);
        Assert.Null(first.Parent);
        Assert.Equal(1, tree.Window.ContentArea.Children.Count);

        // The same reference returns with no change.
        tree.Window.Content = second;
        Assert.Same(second, tree.Window.Content);
        Assert.Equal(1, tree.Window.ContentArea.Children.Count);

        // A set of null removes the root.
        tree.Window.Content = null;
        Assert.Null(tree.Window.Content);
        Assert.Null(second.Parent);
        Assert.Equal(0, tree.Window.ContentArea.Children.Count);

        // A bad root: a root of the context throws from ElementList.Add and changes nothing.
        Element stray = new() { Name = "stray" };
        tree.Context.AddRoot(stray);
        Assert.Throws<InvalidOperationException>(() => tree.Window.Content = stray);
        Assert.Null(tree.Window.Content);
        Assert.Equal(0, tree.Window.ContentArea.Children.Count);
    }

    /// <summary><see cref="WindowChrome.Position"/> reads the set position before and after <see cref="UiContext.Update"/>, and the layout shows it.</summary>
    [Fact]
    public void ThePositionReadsTheSetPosition()
    {
        WindowTree tree = new();
        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);

        tree.Settle();
        Assert.Equal(WindowTree.StartPosition, tree.Window.Position);
        Assert.Equal(new float4(100f, 100f, 300f, 200f), PointerTree.ViewportRect(tree.Window));

        tree.Window.Position = new float2(640f, 480f);
        Assert.Equal(new float2(640f, 480f), tree.Window.Position);

        tree.Settle();
        Assert.Equal(new float2(640f, 480f), tree.Window.Position);
        Assert.Equal(new float4(640f, 480f, 300f, 200f), PointerTree.ViewportRect(tree.Window));
    }

    /// <summary>A component of a set position that is not finite gives 0, and the other component stands.</summary>
    [Fact]
    public void ANonFiniteComponentGivesZero()
    {
        WindowTree tree = new();

        tree.Window.Position = new float2(float.NaN, 5f);
        Assert.Equal(new float2(0f, 5f), tree.Window.Position);

        tree.Window.Position = new float2(float.PositiveInfinity, float.NegativeInfinity);
        Assert.Equal(new float2(0f, 0f), tree.Window.Position);
    }

    /// <summary>The constructor checks the two titles first. Both set throws. One set gives its title, and none gives an empty title.</summary>
    [Fact]
    public void BothTitlesTogetherThrow()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => new WindowChrome(
            new WindowChrome.CreateInfo { Title = "Panel", LocalizedTitle = new LString("window-parts-tests.title", "Panel") }));
        Assert.Contains("WindowChrome.CreateInfo", error.Message, StringComparison.Ordinal);

        WindowChrome plain = new(new WindowChrome.CreateInfo { Title = "Panel" });
        Assert.True(plain.Title.SequenceEqual("Panel"u8));
        Assert.Null(plain.LocalizedTitle);

        WindowChrome empty = new(default(WindowChrome.CreateInfo));
        Assert.True(empty.Title.IsEmpty);
        Assert.Null(empty.LocalizedTitle);
    }
}
