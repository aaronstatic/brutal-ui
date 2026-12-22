using System.Collections.Generic;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The window rows of the error table of the window-definition plan, and "The Follow-On Rule for Windows".
/// Each test starts from <see cref="SoundText"/>, a sound window text, and changes one value. Each test checks the
/// kind, the position with <see cref="AssertAt"/>, and the full message. No text here makes <c>Load</c> throw,
/// because the record build waits for an error-free load (Decision 6). The two <c>PanelConflict</c> rows of the
/// table stand in <c>DefinitionErrorTests.WindowPanels.cs</c>. The two kinds after <c>UnknownSlot</c> keep their
/// byte values.
/// </summary>
public sealed partial class DefinitionErrorTests
{
    /// <summary>Gets the sound base text: a panel for the window, a layout, a mode that places another panel, and
    /// a window with every attribute and one <c>ModeRef</c>. The window panel sits in no mode of the text, because
    /// a panel that stands in a window and in a mode slot gives <c>PanelConflict</c>.</summary>
    private const string SoundText = """
        <ui:Definitions xmlns:ui="brutal-ui">
        <ui:Panel name="de.hud" slot="top" template="de.panel" />
        <ui:Panel name="de.bag.panel" slot="top" template="de.panel" />
        <ui:Layout name="de.game" template="de.layout" />
        <ui:Mode name="de.play" layout="de.game"><ui:PanelRef name="de.hud" /></ui:Mode>
        <ui:Window name="de.bag" panel="de.bag.panel" title="Bag" position="40 60" size="320 200" min-size="160 120" resizable="true" closable="true" modal="false"><ui:ModeRef name="de.play" /></ui:Window>
        </ui:Definitions>
        """;

    /// <summary>Rows 1 to 3 of the error table: a <c>Dialog</c> under <c>Definitions</c>, a <c>Slot</c> under
    /// <c>Window</c>, and a <c>Panel</c> under <c>ModeRef</c> each give one <c>UnknownElement</c> error at the
    /// element.</summary>
    [Fact]
    public void AWrongPlaceElementUnderAWindowElementIsAnUnknownElementError()
    {
        const string DialogText = """
            <ui:Definitions xmlns:ui="brutal-ui"><ui:Dialog name="de.x" /></ui:Definitions>
            """;
        DefinitionError dialog = Assert.Single(LoadErrors(CreateLoader(), DialogText));
        Assert.Equal(DefinitionErrorKind.UnknownElement, dialog.Kind);
        AssertAt(dialog, DialogText, "ui:Dialog");
        Assert.Equal(
            "'Dialog' is not a definition. The definitions are Panel, Layout, Mode, and Window.",
            dialog.Message);

        string childText = SoundText.Replace(
            "<ui:ModeRef name=\"de.play\" />",
            "<ui:Slot name=\"top\" /><ui:ModeRef name=\"de.play\" />");
        DefinitionError child = Assert.Single(LoadErrors(CreateLoader(), childText));
        Assert.Equal(DefinitionErrorKind.UnknownElement, child.Kind);
        AssertAt(child, childText, "ui:Slot");
        Assert.Equal("'Slot' cannot be a child of Window. Write ModeRef.", child.Message);

        string modeRefText = SoundText.Replace(
            "<ui:ModeRef name=\"de.play\" />",
            "<ui:ModeRef name=\"de.play\"><ui:Panel name=\"de.extra\" slot=\"top\" template=\"de.panel\" /></ui:ModeRef>");
        DefinitionError underModeRef = Assert.Single(LoadErrors(CreateLoader(), modeRefText));
        Assert.Equal(DefinitionErrorKind.UnknownElement, underModeRef.Kind);
        AssertAt(underModeRef, modeRefText, "ui:Panel name=\"de.extra\"");
        Assert.Equal("'Panel' cannot be a child of ModeRef. Remove it.", underModeRef.Message);
    }

    /// <summary>Row 4 of the error table: a <c>colour</c> attribute on <c>Window</c> gives one
    /// <c>UnknownAttribute</c> error at the attribute, with the full list of the window names.</summary>
    [Fact]
    public void AWindowAttributeThatTheTableDoesNotHoldIsAnUnknownAttributeError()
    {
        string text = SoundText.Replace("title=\"Bag\"", "colour=\"red\"");
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), text));

        Assert.Equal(DefinitionErrorKind.UnknownAttribute, error.Kind);
        AssertAt(error, text, "colour=\"red\"");
        Assert.Equal(
            "'colour' is not an attribute of Window. The attributes of Window are name, panel, title, title-key, "
                + "position, size, min-size, resizable, closable, modal.",
            error.Message);
    }

    /// <summary>Row 5 of the error table: a <c>Window</c> with no <c>name</c>, and one with no <c>panel</c>, each
    /// give one <c>MissingAttribute</c> error at the element.</summary>
    [Fact]
    public void AWindowWithNoNameOrNoPanelIsAMissingAttributeError()
    {
        string noName = SoundText.Replace("name=\"de.bag\" panel=", "panel=");
        DefinitionError nameError = Assert.Single(LoadErrors(CreateLoader(), noName));
        Assert.Equal(DefinitionErrorKind.MissingAttribute, nameError.Kind);
        AssertAt(nameError, noName, "ui:Window");
        Assert.Equal("Window needs the attribute 'name'.", nameError.Message);

        string noPanel = SoundText.Replace(" panel=\"de.bag.panel\"", "");
        DefinitionError panelError = Assert.Single(LoadErrors(CreateLoader(), noPanel));
        Assert.Equal(DefinitionErrorKind.MissingAttribute, panelError.Kind);
        AssertAt(panelError, noPanel, "ui:Window");
        Assert.Equal("Window needs the attribute 'panel'.", panelError.Message);
    }

    /// <summary>Row 6 of the error table: a <c>ModeRef</c> with no <c>name</c> gives one
    /// <c>MissingAttribute</c> error at the <c>ModeRef</c>, and the window step skips it (the follow-on rule).</summary>
    [Fact]
    public void AModeRefWithNoNameIsAMissingAttributeError()
    {
        string text = SoundText.Replace("<ui:ModeRef name=\"de.play\" />", "<ui:ModeRef />");
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), text));

        Assert.Equal(DefinitionErrorKind.MissingAttribute, error.Kind);
        AssertAt(error, text, "ui:ModeRef");
        Assert.Equal("ModeRef needs the attribute 'name'.", error.Message);
    }

    /// <summary>Rows 7, 8, 9, 11, and 12 of the error table: each empty value of a <c>Window</c> gives one
    /// <c>InvalidValue</c> error at the attribute, and the window step skips it as an absent value (the follow-on
    /// rule), so the load holds exactly one error.</summary>
    [Theory]
    [InlineData("name", "de.bag", "'name' needs a value. Write a name.")]
    [InlineData("panel", "de.bag.panel", "'panel' needs a value. Write the name of a panel of this text.")]
    [InlineData("title", "Bag", "'title' needs a value. Write a title, or remove the attribute for a window with no title.")]
    [InlineData("position", "40 60", "'position' needs a value. Write two numbers with a space between them, for example '320 200'.")]
    [InlineData("size", "320 200", "'size' needs a value. Write two numbers with a space between them, for example '320 200'.")]
    [InlineData("min-size", "160 120", "'min-size' needs a value. Write two numbers with a space between them, for example '320 200'.")]
    [InlineData("resizable", "true", "'resizable' needs a value. Write 'true' or 'false'.")]
    [InlineData("closable", "true", "'closable' needs a value. Write 'true' or 'false'.")]
    [InlineData("modal", "false", "'modal' needs a value. Write 'true' or 'false'.")]
    public void AnEmptyWindowValueIsAnInvalidValueError(string attribute, string value, string message)
    {
        string text = SoundText.Replace($"{attribute}=\"{value}\"", $"{attribute}=\"\"");
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), text));

        Assert.Equal(DefinitionErrorKind.InvalidValue, error.Kind);
        AssertAt(error, text, $"{attribute}=\"\"");
        Assert.Equal(message, error.Message);
    }

    /// <summary>Row 10 of the error table: an empty <c>title-key</c> gives one <c>InvalidValue</c> error at the
    /// attribute.</summary>
    [Fact]
    public void AnEmptyTitleKeyIsAnInvalidValueError()
    {
        string text = SoundText.Replace("title=\"Bag\"", "title-key=\"\"");
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), text));

        Assert.Equal(DefinitionErrorKind.InvalidValue, error.Kind);
        AssertAt(error, text, "title-key=\"\"");
        Assert.Equal(
            "'title-key' needs a value. Write the key of a localized text, or remove the attribute.",
            error.Message);
    }

    /// <summary>Rows 13 and 14 of the error table: a value that is not two numbers, and a value that is not a
    /// boolean, each give one <c>InvalidValue</c> error at the attribute with the raw value in the message.</summary>
    [Fact]
    public void AWindowValueOfTheWrongFormIsAnInvalidValueError()
    {
        string pairText = SoundText.Replace("position=\"40 60\"", "position=\"40x 60\"");
        DefinitionError pair = Assert.Single(LoadErrors(CreateLoader(), pairText));
        Assert.Equal(DefinitionErrorKind.InvalidValue, pair.Kind);
        AssertAt(pair, pairText, "position=\"40x 60\"");
        Assert.Equal(
            "'40x 60' is not two numbers. Write two numbers with a space between them, for example '320 200'.",
            pair.Message);

        string boolText = SoundText.Replace("resizable=\"true\"", "resizable=\"yes\"");
        DefinitionError flag = Assert.Single(LoadErrors(CreateLoader(), boolText));
        Assert.Equal(DefinitionErrorKind.InvalidValue, flag.Kind);
        AssertAt(flag, boolText, "resizable=\"yes\"");
        Assert.Equal("'yes' is not a boolean. Write 'true' or 'false'.", flag.Message);
    }

    /// <summary>Row 15 of the error table: text inside the <c>Window</c> element gives one
    /// <c>UnexpectedText</c> error at the text.</summary>
    [Fact]
    public void TextInsideAWindowIsAnUnexpectedTextError()
    {
        string text = SoundText.Replace("><ui:ModeRef", ">Hello<ui:ModeRef");
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), text));

        Assert.Equal(DefinitionErrorKind.UnexpectedText, error.Kind);
        AssertAt(error, text, "Hello");
        Assert.Equal("Text is not valid in a definition text. Remove the text.", error.Message);
    }

    /// <summary>Row 16 of the error table: a negative number in <c>size</c>, and one in <c>min-size</c>, on each
    /// axis, each give one <c>InvalidValue</c> error at the attribute. The faulty size skips the size-against-minimum
    /// compare (the follow-on rule), so the load holds exactly one error.</summary>
    [Theory]
    [InlineData("size", "320 200", "-5 200")]
    [InlineData("size", "320 200", "320 -5")]
    [InlineData("min-size", "160 120", "-160 120")]
    [InlineData("min-size", "160 120", "160 -120")]
    public void ANegativeSizeNumberIsAnInvalidValueError(string attribute, string value, string badValue)
    {
        string text = SoundText.Replace($"{attribute}=\"{value}\"", $"{attribute}=\"{badValue}\"");
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), text));
        Assert.Equal(DefinitionErrorKind.InvalidValue, error.Kind);
        AssertAt(error, text, $"{attribute}=\"{badValue}\"");
        Assert.Equal(
            $"'{badValue}' holds a negative number. Write numbers of 0 or more for '{attribute}'.",
            error.Message);
    }

    /// <summary>Row 17 of the error table: a <c>size</c> below the <c>min-size</c> on the X axis, and one on the
    /// Y axis, each give one <c>InvalidValue</c> error at the <c>size</c> attribute. The <c>min-size</c> holds the
    /// fault.</summary>
    [Theory]
    [InlineData("400 120")]
    [InlineData("160 400")]
    public void ASizeBelowTheMinimumIsAnInvalidValueError(string minSize)
    {
        string text = SoundText.Replace("min-size=\"160 120\"", $"min-size=\"{minSize}\"");
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), text));

        Assert.Equal(DefinitionErrorKind.InvalidValue, error.Kind);
        AssertAt(error, text, "size=\"320 200\"");
        Assert.Equal(
            $"The size '320 200' is smaller than the min-size '{minSize}'. Write a size of min-size or more on each axis.",
            error.Message);
    }

    /// <summary>Row 13 of the error table, the number form at load: a number above the <c>float</c> limit parses to
    /// a value that is not finite, and the value read rejects it. The load holds one <c>InvalidValue</c> error at
    /// the attribute with the wrong-form message.</summary>
    [Fact]
    public void ANonFiniteSizeNumberIsAnInvalidValueError()
    {
        const string Huge = "40000000000000000000000000000000000000000";
        string text = SoundText.Replace("size=\"320 200\"", $"size=\"{Huge} 200\"");
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), text));

        Assert.Equal(DefinitionErrorKind.InvalidValue, error.Kind);
        AssertAt(error, text, $"size=\"{Huge} 200\"");
        Assert.Equal(
            $"'{Huge} 200' is not two numbers. Write two numbers with a space between them, for example '320 200'.",
            error.Message);
    }

    /// <summary>Row 18 of the error table: two windows of one name give one <c>DuplicateName</c> error at the
    /// <c>name</c> of the later entry. The later window reuses the panel of the first, so the copy gives no second
    /// fault.</summary>
    [Fact]
    public void TwoWindowsOfOneNameAreADuplicateNameError()
    {
        string text = SoundText.Replace(
            "</ui:Window>",
            "</ui:Window>\n<ui:Window name=\"de.bag\" panel=\"de.bag.panel\" />");
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), text));

        Assert.Equal(DefinitionErrorKind.DuplicateName, error.Kind);
        AssertAt(error, text, "name=\"de.bag\"", 2);
        Assert.Equal("'de.bag' names a window already. Give each window one name.", error.Message);
    }

    /// <summary>Row 19 of the error table: a <c>panel</c> that names no entry gives one <c>UnknownPanel</c> error
    /// at the attribute.</summary>
    [Fact]
    public void AWindowOnAnUnknownPanelIsAnUnknownPanelError()
    {
        string text = SoundText.Replace(" panel=\"de.bag.panel\"", " panel=\"no.such\"");
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), text));

        Assert.Equal(DefinitionErrorKind.UnknownPanel, error.Kind);
        AssertAt(error, text, "panel=\"no.such\"");
        Assert.Equal("'no.such' is not a panel of this text. Add a Panel entry with this name.", error.Message);
    }

    /// <summary>Row 20 of the error table: a <c>&lt;ui:ModeRef name="ply" /&gt;</c> gives
    /// one <c>UnknownMode</c> error at the line and the column of its <c>name</c>, and the result holds no
    /// record.</summary>
    [Fact]
    public void AModeRefOnAnUnknownModeIsAnUnknownModeError()
    {
        string text = SoundText.Replace("<ui:ModeRef name=\"de.play\" />", "<ui:ModeRef name=\"ply\" />");
        DefinitionLoadResult result = Load(CreateLoader(), text);
        DefinitionError error = Assert.Single(result.Errors);

        Assert.Equal(DefinitionErrorKind.UnknownMode, error.Kind);
        AssertAt(error, text, "name=\"ply\"");
        Assert.Equal("'ply' is not a mode of this text. Add a Mode entry with this name.", error.Message);
        Assert.Empty(result.Windows);
    }

    /// <summary>Row 21 of the error table: one window that lists one mode two times gives one
    /// <c>DuplicateName</c> error at the <c>name</c> of the later <c>ModeRef</c>.</summary>
    [Fact]
    public void AWindowThatListsAModeTwoTimesIsADuplicateNameError()
    {
        string text = SoundText.Replace(
            "<ui:ModeRef name=\"de.play\" />",
            "<ui:ModeRef name=\"de.play\" /><ui:ModeRef name=\"de.play\" />");
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), text));

        Assert.Equal(DefinitionErrorKind.DuplicateName, error.Kind);
        AssertAt(error, text, "name=\"de.play\"", 3);
        Assert.Equal("'de.play' is in this window already. A window lists a mode one time.", error.Message);
    }

    /// <summary>Point 2 of "The Follow-On Rule for Windows": a window on a faulty panel (no <c>template</c>) and
    /// a faulty mode (unknown <c>layout</c>) gives only the two errors of those entries. The window step reports
    /// no <c>UnknownPanel</c> and no <c>UnknownMode</c>, and the result holds no record.</summary>
    [Fact]
    public void AWindowOnAFaultyPanelAndAFaultyModeGivesOnlyTheirErrors()
    {
        const string Text = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="de.bag.panel" slot="top" />
            <ui:Layout name="de.game" template="de.layout" />
            <ui:Mode name="de.play" layout="gam" />
            <ui:Window name="de.bag" panel="de.bag.panel" title="Bag"><ui:ModeRef name="de.play" /></ui:Window>
            </ui:Definitions>
            """;
        DefinitionLoadResult result = Load(CreateLoader(), Text);
        IReadOnlyList<DefinitionError> errors = result.Errors;

        Assert.Equal(2, errors.Count);
        Assert.Equal(DefinitionErrorKind.MissingAttribute, errors[0].Kind);
        AssertAt(errors[0], Text, "ui:Panel");
        Assert.Equal("Panel needs the attribute 'template'.", errors[0].Message);
        Assert.Equal(DefinitionErrorKind.UnknownLayout, errors[1].Kind);
        AssertAt(errors[1], Text, "layout=\"gam\"");
        Assert.Equal("'gam' is not a layout of this text. Add a Layout entry with this name.", errors[1].Message);
        Assert.Empty(result.Windows);
    }

    /// <summary>Point 3 of "The Follow-On Rule for Windows": a fault hides no other fault of the same window. One
    /// window with an unknown panel, a bad <c>position</c>, a bad <c>resizable</c>, and an unknown mode gives four
    /// errors, in the check order of the loader.</summary>
    [Fact]
    public void AWindowWithFourFaultsGivesFourErrors()
    {
        string text = SoundText
            .Replace(" panel=\"de.bag.panel\"", " panel=\"no.such\"")
            .Replace("position=\"40 60\"", "position=\"40x 60\"")
            .Replace("resizable=\"true\"", "resizable=\"yes\"")
            .Replace("<ui:ModeRef name=\"de.play\" />", "<ui:ModeRef name=\"ply\" />");
        IReadOnlyList<DefinitionError> errors = LoadErrors(CreateLoader(), text);

        Assert.Equal(4, errors.Count);
        Assert.Equal(DefinitionErrorKind.UnknownPanel, errors[0].Kind);
        AssertAt(errors[0], text, "panel=\"no.such\"");
        Assert.Equal(DefinitionErrorKind.InvalidValue, errors[1].Kind);
        AssertAt(errors[1], text, "position=\"40x 60\"");
        Assert.Equal(DefinitionErrorKind.InvalidValue, errors[2].Kind);
        AssertAt(errors[2], text, "resizable=\"yes\"");
        Assert.Equal(DefinitionErrorKind.UnknownMode, errors[3].Kind);
        AssertAt(errors[3], text, "name=\"ply\"");
    }

    /// <summary>Point 1 of "The Follow-On Rule for Windows": a window with a name stays in the window name table,
    /// also when another value has a fault. The first window with a bad <c>size</c> still claims the name, so the
    /// second window gives <c>DuplicateName</c> after the <c>InvalidValue</c>.</summary>
    [Fact]
    public void AFaultyWindowStillClaimsItsName()
    {
        string text = SoundText
            .Replace("size=\"320 200\"", "size=\"big\"")
            .Replace(
                "</ui:Window>",
                "</ui:Window>\n<ui:Window name=\"de.bag\" panel=\"de.bag.panel\" />");
        IReadOnlyList<DefinitionError> errors = LoadErrors(CreateLoader(), text);

        Assert.Equal(2, errors.Count);
        Assert.Equal(DefinitionErrorKind.InvalidValue, errors[0].Kind);
        AssertAt(errors[0], text, "size=\"big\"");
        Assert.Equal(
            "'big' is not two numbers. Write two numbers with a space between them, for example '320 200'.",
            errors[0].Message);
        Assert.Equal(DefinitionErrorKind.DuplicateName, errors[1].Kind);
        AssertAt(errors[1], text, "name=\"de.bag\"", 2);
        Assert.Equal("'de.bag' names a window already. Give each window one name.", errors[1].Message);
    }

    /// <summary>Point 4 of "The Follow-On Rule for Windows": a <c>ModeRef</c> with an empty <c>name</c> has its
    /// error from the read pass, and the window step skips it, so the load holds exactly one error.</summary>
    [Fact]
    public void AModeRefWithAnEmptyNameIsSkipped()
    {
        string text = SoundText.Replace("<ui:ModeRef name=\"de.play\" />", "<ui:ModeRef name=\"\" />");
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), text));

        Assert.Equal(DefinitionErrorKind.InvalidValue, error.Kind);
        AssertAt(error, text, "name=\"\"");
        Assert.Equal("'name' needs a value. Write a name.", error.Message);
    }

    /// <summary>Points 5 and 6 of "The Follow-On Rule for Windows": an empty <c>size</c> with a sound
    /// <c>min-size</c> gives the one read-pass error, and the step skips the size-against-minimum compare.</summary>
    [Fact]
    public void AnEmptySizeWithASoundMinSizeGivesOneError()
    {
        string text = SoundText.Replace("size=\"320 200\"", "size=\"\"");
        DefinitionLoadResult result = Load(CreateLoader(), text);
        DefinitionError error = Assert.Single(result.Errors);

        Assert.Equal(DefinitionErrorKind.InvalidValue, error.Kind);
        AssertAt(error, text, "size=\"\"");
        Assert.Equal(
            "'size' needs a value. Write two numbers with a space between them, for example '320 200'.",
            error.Message);
        Assert.Empty(result.Windows);
    }

    /// <summary>Point 6 of "The Follow-On Rule for Windows": the step compares <c>size</c> with <c>min-size</c>
    /// only when both values are sound. A negative <c>min-size</c> below a sound, smaller <c>size</c> gives the
    /// one negative-number error and no second error.</summary>
    [Fact]
    public void AFaultyMinSizeSkipsTheMinimumCompare()
    {
        string text = SoundText
            .Replace("size=\"320 200\"", "size=\"100 100\"")
            .Replace("min-size=\"160 120\"", "min-size=\"-1 200\"");
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), text));

        Assert.Equal(DefinitionErrorKind.InvalidValue, error.Kind);
        AssertAt(error, text, "min-size=\"-1 200\"");
        Assert.Equal("'-1 200' holds a negative number. Write numbers of 0 or more for 'min-size'.", error.Message);
    }

    /// <summary>Point 7 of "The Follow-On Rule for Windows": an unknown panel gives <c>UnknownPanel</c> for each
    /// window that names it, and claims nothing, so two windows give two errors and no conflict.</summary>
    [Fact]
    public void AnUnknownPanelGivesOneErrorForEachWindowThatNamesIt()
    {
        string text = SoundText
            .Replace(" panel=\"de.bag.panel\"", " panel=\"no.such\"")
            .Replace(
                "</ui:Definitions>",
                "<ui:Window name=\"de.bag.two\" panel=\"no.such\" />\n</ui:Definitions>");
        IReadOnlyList<DefinitionError> errors = LoadErrors(CreateLoader(), text);

        Assert.Equal(2, errors.Count);
        Assert.Equal(DefinitionErrorKind.UnknownPanel, errors[0].Kind);
        AssertAt(errors[0], text, "panel=\"no.such\"");
        Assert.Equal(DefinitionErrorKind.UnknownPanel, errors[1].Kind);
        AssertAt(errors[1], text, "panel=\"no.such\"", 2);
        Assert.Equal("'no.such' is not a panel of this text. Add a Panel entry with this name.", errors[1].Message);
    }

    /// <summary><c>TemplateFault</c> keeps byte value 12, and <c>UnknownMode</c> joins the enum at 13.</summary>
    [Fact]
    public void TheNewKindsKeepTheirByteValues()
    {
        Assert.Equal(12, (int)DefinitionErrorKind.TemplateFault);
        Assert.Equal(13, (int)DefinitionErrorKind.UnknownMode);
    }
}
