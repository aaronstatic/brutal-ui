using System;
using System.Text;
using Brutal.Numerics;
using BrutalUi.Core;
using BrutalUi.Core.Tests;
using Xunit;

namespace BrutalUi.Markup.Tests.Template;

/// <summary>
/// The phase 4 proof: a <c>&lt;ui:WindowChrome&gt;</c> template with one child equals the C# tree. The one child
/// goes into <see cref="WindowChrome.Content"/>, and a second child gives <see cref="TemplateErrorKind.UnexpectedChild"/>.
/// </summary>
/// <remarks>
/// <para>
/// Each test uses the public API of <see cref="TemplateLoader"/> and <see cref="TreeCompare"/> only. The line and
/// the column of an error come from the template text of the test: an element error sits at the first character of
/// the qualified name after the <c>&lt;</c>, and an attribute error at the first character of the attribute name.
/// </para>
/// <para>
/// <see cref="TreeCompare"/> holds the <see cref="WindowChrome"/> case from task 3.6, extended by review fix
/// CR-4 and by phase 3 of window-resize: it compares <see cref="WindowChrome.Position"/>, the inline size under
/// the member name <see cref="WindowChrome.Size"/>, <see cref="WindowChrome.MinimumSize"/>,
/// <see cref="WindowChrome.Resizable"/>, <see cref="WindowChrome.Closable"/>, <see cref="WindowChrome.Moved"/>,
/// <see cref="WindowChrome.Resized"/>, and <see cref="WindowChrome.CloseRequested"/>. <c>BuiltInTypeTests</c>
/// still reads the window attributes back on its own.
/// </para>
/// </remarks>
public sealed class WindowTemplateTests
{
    /// <summary>
    /// A window with <c>title</c>, <c>position</c>, <c>closable</c>, <c>size</c>, <c>minimum-size</c>,
    /// <c>resizable</c>, and one child equals the C# tree.
    /// </summary>
    [Fact]
    public void TheXmlWindowEqualsTheCSharpWindow()
    {
        ReadOnlySpan<byte> template = """
            <ui:WindowChrome xmlns:ui="brutal-ui" title="Bag" position="40 60" closable="false"
                size="300 200" minimum-size="120 60" resizable="false">
              <ui:Label text="item" />
            </ui:WindowChrome>
            """u8;
        WindowChrome actual = (WindowChrome)new TemplateLoader().Load(template, "window.xml").GetRootOrThrow();

        WindowChrome expected = new(new WindowChrome.CreateInfo { Title = "Bag", Position = new float2(40f, 60f) })
        {
            Closable = false,
            Resizable = false,
        };
        expected.Size(new float2(300f, 200f)).MinimumSize(new float2(120f, 60f));
        expected.Content = new Label(new Label.CreateInfo { Text = "item" });

        Assert.Null(TreeCompare.FirstDifference(expected, actual));
    }

    /// <summary>The <c>title-key</c> row gives a <see cref="WindowChrome.LocalizedTitle"/> with the key and the default.</summary>
    [Fact]
    public void ATitleKeyGivesALocalizedTitle()
    {
        ReadOnlySpan<byte> template = """
            <ui:WindowChrome xmlns:ui="brutal-ui" title="Bag" title-key="window.bag" />
            """u8;
        WindowChrome window = (WindowChrome)new TemplateLoader().Load(template, "window.xml").GetRootOrThrow();

        Assert.NotNull(window.LocalizedTitle);
        Assert.Equal("window.bag", window.LocalizedTitle.Id.ToString());
        Assert.Equal("Bag", window.LocalizedTitle.Template);
    }

    /// <summary>The one child goes into <see cref="WindowChrome.Content"/>, not into the element list of the window.</summary>
    [Fact]
    public void TheOneChildGoesIntoContent()
    {
        ReadOnlySpan<byte> template = """
            <ui:WindowChrome xmlns:ui="brutal-ui" title="Bag">
              <ui:Label text="item" />
            </ui:WindowChrome>
            """u8;
        WindowChrome window = (WindowChrome)new TemplateLoader().Load(template, "window.xml").GetRootOrThrow();

        Label content = Assert.IsType<Label>(window.Content);
        Assert.True(content.Text.SequenceEqual("item"u8));
        Assert.Equal(10, window.Children.Count);
        Assert.NotSame(content, window.Children[0]);
        Assert.NotSame(content, window.Children[1]);

        // The window puts the content root into the content area, which is child 1.
        Assert.Same(content, window.Children[1].Children[0]);
    }

    /// <summary>A window with no child has no content.</summary>
    [Fact]
    public void AWindowWithNoChildHasNoContent()
    {
        ReadOnlySpan<byte> template = """<ui:WindowChrome xmlns:ui="brutal-ui" title="Bag" />"""u8;
        WindowChrome window = (WindowChrome)new TemplateLoader().Load(template, "window.xml").GetRootOrThrow();

        Assert.Null(window.Content);
        Assert.Equal(10, window.Children.Count);
    }

    /// <summary>A second child gives one <see cref="TemplateErrorKind.UnexpectedChild"/> at its own position.</summary>
    [Fact]
    public void ASecondChildGivesUnexpectedChild()
    {
        TemplateLoader loader = new();
        string template = """
            <ui:WindowChrome xmlns:ui="brutal-ui">
              <ui:Label text="a" />
              <ui:Button text="b" />
            </ui:WindowChrome>
            """;
        TemplateLoadResult result = loader.Load(Bytes(template), "window.xml");
        Assert.Null(result.Root);

        TemplateError error = Assert.Single(result.Errors);
        Assert.Equal(TemplateErrorKind.UnexpectedChild, error.Kind);
        AssertElement(error, template, "ui:Button");
        Assert.Equal(
            "'Button' is a second child of WindowChrome, and WindowChrome takes one child. Remove it, or put both children into one Element.",
            error.Message);
    }

    /// <summary>A third child gives its own second error, each at its own position.</summary>
    [Fact]
    public void AThirdChildGivesItsOwnUnexpectedChild()
    {
        TemplateLoader loader = new();
        string template = """
            <ui:WindowChrome xmlns:ui="brutal-ui">
              <ui:Element />
              <ui:Element />
              <ui:Element />
            </ui:WindowChrome>
            """;
        TemplateLoadResult result = loader.Load(Bytes(template), "window.xml");
        Assert.Null(result.Root);

        Assert.Equal(2, result.Errors.Count);
        Assert.Equal(TemplateErrorKind.UnexpectedChild, result.Errors[0].Kind);
        Assert.Equal(TemplateErrorKind.UnexpectedChild, result.Errors[1].Kind);

        // The two errors sit on the second and the third child line. The first child holds the content slot.
        Assert.Equal(3, result.Errors[0].Line);
        Assert.Equal(4, result.Errors[1].Line);
        Assert.Equal(result.Errors[0].Message, result.Errors[1].Message);
    }

    /// <summary>A first child that faults of its own still takes the content slot, so the next child is a second child.</summary>
    [Fact]
    public void ABadFirstChildStillCounts()
    {
        TemplateLoader loader = new();
        string template = """
            <ui:WindowChrome xmlns:ui="brutal-ui">
              <ui:Ghost />
              <ui:Label text="a" />
            </ui:WindowChrome>
            """;
        TemplateLoadResult result = loader.Load(Bytes(template), "window.xml");
        Assert.Null(result.Root);

        Assert.Equal(2, result.Errors.Count);
        Assert.Equal(TemplateErrorKind.UnknownElement, result.Errors[0].Kind);
        AssertElement(result.Errors[0], template, "ui:Ghost");
        Assert.Equal(TemplateErrorKind.UnexpectedChild, result.Errors[1].Kind);
        AssertElement(result.Errors[1], template, "ui:Label");
        Assert.Contains("is a second child of WindowChrome", result.Errors[1].Message);
    }

    /// <summary>An empty <c>title-key</c> gives <see cref="TemplateErrorKind.InvalidValue"/> at the attribute.</summary>
    [Fact]
    public void AnEmptyTitleKeyGivesInvalidValue()
    {
        TemplateLoader loader = new();
        string template = """<ui:WindowChrome xmlns:ui="brutal-ui" title-key="" />""";
        TemplateLoadResult result = loader.Load(Bytes(template), "window.xml");
        Assert.Null(result.Root);

        TemplateError error = Assert.Single(result.Errors);
        Assert.Equal(TemplateErrorKind.InvalidValue, error.Kind);
        AssertAttribute(error, template, "title-key");
        Assert.Equal("'' is an empty title key. Write a key with one or more characters.", error.Message);
    }

    /// <summary>Checks the line and the column of an attribute fault against the template text.</summary>
    private static void AssertAttribute(TemplateError error, string template, string attributeName)
    {
        int at = template.IndexOf($"{attributeName}=\"", StringComparison.Ordinal);
        Assert.True(at >= 0, $"The template holds no {attributeName} attribute.");
        AssertPosition(error, template, at);
    }

    /// <summary>Checks the line and the column of an element fault against the template text.</summary>
    private static void AssertElement(TemplateError error, string template, string qualifiedName)
    {
        int at = template.IndexOf(qualifiedName.AsSpan(), StringComparison.Ordinal);
        Assert.True(at >= 0, $"The template holds no {qualifiedName} element.");
        AssertPosition(error, template, at);
    }

    /// <summary>Checks one position against the index of the fault text in the template.</summary>
    private static void AssertPosition(TemplateError error, string template, int index)
    {
        int line = 1;
        int lineStart = 0;
        for (int i = 0; i < index; i++)
        {
            if (template[i] == '\n')
            {
                line++;
                lineStart = i + 1;
            }
        }

        Assert.Equal(line, error.Line);
        Assert.Equal(index - lineStart + 1, error.Column);
    }

    /// <summary>Encodes one template text to UTF-8 bytes for the span overload.</summary>
    private static byte[] Bytes(string template) => Encoding.UTF8.GetBytes(template);
}
