using System;
using Brutal.Numerics;
using Xunit;

namespace BrutalUi.Core.Tests;

/// <summary>
/// The tests of <see cref="UiContext.MoveRoot(int, int)"/> and <see cref="UiContext.IsBinding"/>: the order, the index
/// checks, the clean style, the running tween, the hit order, the draw order, and the flag of the binding pass.
/// </summary>
/// <remarks>
/// The class table is global and xUnit runs test classes in parallel, so the class name comes from the test method
/// name. Each root is 100 by 50 at (0, 0), so the roots cover each other.
/// </remarks>
public sealed class RootOrderTests
{
    /// <summary>The fill before the hover.</summary>
    private static readonly Rgba8 Idle = new(0, 0, 0, 255);

    /// <summary>The fill of the hover.</summary>
    private static readonly Rgba8 Hovered = new(200, 100, 50, 255);

    /// <summary>The fill in the middle of the tween.</summary>
    private static readonly Rgba8 Midpoint = new(100, 50, 25, 255);

    /// <summary>Creates a context with a recording measurer, a viewport of 400 by 300, and roots.</summary>
    /// <param name="roots">The roots, in the order of the add.</param>
    /// <returns>The context.</returns>
    private static UiContext NewContext(params Element[] roots)
    {
        UiContext context = new(new UiContext.CreateInfo { Measurer = new RecordingRenderer() })
        {
            ViewportSize = new float2(400f, 300f),
        };
        foreach (Element root in roots)
        {
            context.AddRoot(root);
        }

        return context;
    }

    /// <summary>Creates a root of 100 by 50 with a name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The root.</returns>
    private static Element NewRoot(string name)
    {
        Element root = new() { Name = name };
        root.Inline.Width = 100;
        root.Inline.Height = 50;
        return root;
    }

    /// <summary>Creates a context with the roots <c>a</c>, <c>b</c>, <c>c</c>, and <c>d</c>.</summary>
    /// <returns>The context.</returns>
    private static UiContext NewFourRoots()
    {
        return NewContext(NewRoot("a"), NewRoot("b"), NewRoot("c"), NewRoot("d"));
    }

    /// <summary>Gives the names of the roots in the order of <see cref="UiContext.Roots"/>.</summary>
    /// <param name="context">The context.</param>
    /// <returns>The names with no separator.</returns>
    private static string Order(UiContext context)
    {
        string order = string.Empty;
        foreach (Element root in context.Roots)
        {
            order += root.Name;
        }

        return order;
    }

    [Theory]
    [InlineData(0, 2, "bcad")]
    [InlineData(0, 3, "bcda")]
    [InlineData(3, 1, "adbc")]
    [InlineData(3, 0, "dabc")]
    [InlineData(1, 1, "abcd")]
    public void AMoveGivesTheOrder(int fromIndex, int toIndex, string expected)
    {
        UiContext context = NewFourRoots();

        context.MoveRoot(fromIndex, toIndex);

        Assert.Equal(expected, Order(context));
    }

    [Theory]
    [InlineData(-1, 0, "fromIndex")]
    [InlineData(4, 0, "fromIndex")]
    [InlineData(0, -1, "toIndex")]
    [InlineData(0, 4, "toIndex")]
    [InlineData(4, 4, "fromIndex")]
    public void ABadIndexThrowsAndChangesNothing(int fromIndex, int toIndex, string paramName)
    {
        UiContext context = NewFourRoots();

        Assert.Throws<ArgumentOutOfRangeException>(paramName, () => context.MoveRoot(fromIndex, toIndex));

        Assert.Equal("abcd", Order(context));
    }

    [Fact]
    public void AMoveOnAContextWithNoRootThrows()
    {
        UiContext context = NewContext();

        Assert.Throws<ArgumentOutOfRangeException>("fromIndex", () => context.MoveRoot(0, 0));
    }

    [Fact]
    public void AMoveMarksNoRoot()
    {
        UiContext context = NewFourRoots();
        context.Update(0f);

        context.MoveRoot(0, 3);

        foreach (Element root in context.Roots)
        {
            Assert.Equal(DirtyFlags.None, root.Dirty);
        }
    }

    [Fact]
    public void AMoveKeepsARunningTween()
    {
        ClassId fade = ClassName.Intern(nameof(AMoveKeepsARunningTween) + ".fade");
        StyleTransitions transitions = default;
        transitions.Set(StyleProperty.BackgroundColor, new StyleTransition(0.2f, TransitionEasing.Linear));
        StyleSheet sheet = new StyleSheet.Builder()
            .Add(Selector.ForClass(fade), new StyleProperties { BackgroundColor = Idle }, transitions)
            .Add(
                Selector.For(new CompoundSelector { Class = fade, States = PseudoStates.Hover }),
                new StyleProperties { BackgroundColor = Hovered })
            .Build();
        Element moved = NewRoot("a");
        moved.Classes.Add(fade);
        UiContext context = NewContext(moved, NewRoot("b"));
        context.AddSheet(sheet);
        context.Update(0f);
        moved.States = PseudoStates.Hover;
        context.Update(0.1f);
        Assert.Equal(Midpoint, moved.Style.BackgroundColor);

        context.MoveRoot(0, 1);

        Assert.Equal(1, context.Transitions.ActiveCount);
        Assert.Equal(DirtyFlags.None, moved.Dirty & DirtyFlags.Style);
        context.Update(0f);
        Assert.Equal(Midpoint, moved.Style.BackgroundColor);
        context.Update(0.1f);
        Assert.Equal(Hovered, moved.Style.BackgroundColor);
    }

    [Fact]
    public void TheHitTestTakesTheNewLastRoot()
    {
        UiContext context = NewFourRoots();
        context.Update(0f);
        Assert.Equal("d", context.HitTest(new float2(10f, 10f))!.Name);

        context.MoveRoot(1, 3);

        Assert.Equal("b", context.HitTest(new float2(10f, 10f))!.Name);
    }

    [Fact]
    public void TheDrawPaintsTheNewLastRootLast()
    {
        Element a = NewRoot("a");
        a.Inline.BackgroundColor = Idle;
        Element b = NewRoot("b");
        b.Inline.BackgroundColor = Hovered;
        UiContext context = NewContext(a, b);
        context.Update(0f);

        context.MoveRoot(0, 1);
        RecordingRenderer renderer = new();
        context.Draw(renderer);

        Rgba8[] fills = new Rgba8[2];
        int count = 0;
        foreach (DrawCall call in renderer.Calls)
        {
            if (call.Kind == DrawCallKind.Rect)
            {
                fills[count] = call.Color;
                count++;
            }
        }

        Assert.Equal(2, count);
        Assert.Equal(Hovered, fills[0]);
        Assert.Equal(Idle, fills[1]);
    }

    [Fact]
    public void IsBindingIsTrueOnlyInsideABindingHandler()
    {
        UiContext context = NewContext();
        bool inBeforeUpdate = true;
        bool inRead = true;
        bool inBinding = false;
        context.OnBeforeUpdate = _ => inBeforeUpdate = context.IsBinding;
        context.OnInputRead = c => inRead = c.IsBinding;
        Element root = NewRoot("a");
        root.AddBinding(new FakeSource(), (_, _) => inBinding = context.IsBinding, null);
        context.AddRoot(root);
        Assert.False(context.IsBinding);

        context.Update(0f);

        Assert.False(inBeforeUpdate);
        Assert.False(inRead);
        Assert.True(inBinding);
        Assert.False(context.IsBinding);
    }

    [Fact]
    public void IsBindingIsFalseAfterAHandlerThatThrew()
    {
        Element root = NewRoot("a");
        root.AddBinding(new FakeSource(), (_, _) => throw new BindingFailure(), null);
        UiContext context = NewContext(root);

        Assert.Throws<BindingFailure>(() => context.Update(0f));

        Assert.False(context.IsBinding);
    }

    /// <summary>A source with a new version 1, as the version of a store.</summary>
    private sealed class FakeSource : IBindingSource
    {
        /// <inheritdoc />
        public ulong Version { get; } = 1;
    }

    /// <summary>The exception of the binding handler.</summary>
    private sealed class BindingFailure : Exception
    {
    }
}
