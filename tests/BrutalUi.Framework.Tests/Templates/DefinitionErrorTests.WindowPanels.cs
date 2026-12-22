using System.Collections.Generic;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The two <c>PanelConflict</c> rows of the error table of the window-definition plan, and "The Conflict Rule".
/// Each test checks the kind, the position with <see cref="AssertAt"/>, the full message, and the line inside each
/// <c>PanelConflict</c> message. The error sits at the <c>panel</c> attribute of a window in each case, never at a
/// <c>PanelRef</c>. No text here makes <c>Load</c> throw, because the record build waits for an error-free load
/// (Decision 6). The tests reuse <see cref="SoundText"/> and change one value, as <c>DefinitionErrorTests.Windows</c>
/// does.
/// </summary>
public sealed partial class DefinitionErrorTests
{
    /// <summary>Rows 22 of the error table: a second window with the panel of the first window gives one
    /// <c>PanelConflict</c> error at its own <c>panel</c> attribute, with the line of the <c>panel</c> attribute
    /// of the first window.</summary>
    [Fact]
    public void TwoWindowsOfOnePanelAreAPanelConflictError()
    {
        string text = SoundText.Replace(
            "</ui:Definitions>",
            "<ui:Window name=\"de.bag.two\" panel=\"de.bag.panel\" />\n</ui:Definitions>");
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), text));

        Assert.Equal(DefinitionErrorKind.PanelConflict, error.Kind);
        AssertAt(error, text, "panel=\"de.bag.panel\"", 2);
        Assert.Equal(
            "The panel 'de.bag.panel' is in the window at line 6 already. Give each window its own panel.",
            error.Message);
    }

    /// <summary>Row 22 of the error table: three windows with one panel give two <c>PanelConflict</c> errors, one
    /// at each later window, and both messages name the line of the <c>panel</c> attribute of the first window.</summary>
    [Fact]
    public void ThreeWindowsOfOnePanelGiveTwoPanelConflictErrors()
    {
        string text = SoundText.Replace(
            "</ui:Definitions>",
            "<ui:Window name=\"de.bag.two\" panel=\"de.bag.panel\" />\n"
                + "<ui:Window name=\"de.bag.three\" panel=\"de.bag.panel\" />\n</ui:Definitions>");
        IReadOnlyList<DefinitionError> errors = LoadErrors(CreateLoader(), text);

        Assert.Equal(2, errors.Count);
        Assert.Equal(DefinitionErrorKind.PanelConflict, errors[0].Kind);
        AssertAt(errors[0], text, "panel=\"de.bag.panel\"", 2);
        Assert.Equal(
            "The panel 'de.bag.panel' is in the window at line 6 already. Give each window its own panel.",
            errors[0].Message);
        Assert.Equal(DefinitionErrorKind.PanelConflict, errors[1].Kind);
        AssertAt(errors[1], text, "panel=\"de.bag.panel\"", 3);
        Assert.Equal(
            "The panel 'de.bag.panel' is in the window at line 6 already. Give each window its own panel.",
            errors[1].Message);
    }

    /// <summary>Row 23 of the error table, the demo of the phase: a direct <c>PanelRef</c> places the panel of the
    /// window, so the window gives one <c>PanelConflict</c> error at its own <c>panel</c> attribute, with the line
    /// of the <c>name</c> attribute of the <c>PanelRef</c>, and the result holds no record.</summary>
    [Fact]
    public void AWindowOnAPanelThatTheModePlacesDirectlyIsAPanelConflictError()
    {
        string text = SoundText.Replace(
            "<ui:PanelRef name=\"de.hud\" />",
            "<ui:PanelRef name=\"de.hud\" /><ui:PanelRef name=\"de.bag.panel\" />");
        DefinitionLoadResult result = Load(CreateLoader(), text);
        DefinitionError error = Assert.Single(result.Errors);

        Assert.Equal(DefinitionErrorKind.PanelConflict, error.Kind);
        AssertAt(error, text, "panel=\"de.bag.panel\"");
        Assert.Equal(
            "The panel 'de.bag.panel' is also in the mode slot at line 5. "
                + "Put the panel in one window or in one mode slot.",
            error.Message);
        Assert.Empty(result.Windows);
    }

    /// <summary>Row 23 of the error table: a <c>PanelRef</c> inside a child <c>Slot</c> counts as a mode place. A
    /// slot that the layout does not hold counts too: its <c>UnknownSlot</c> error joins the text, and the window
    /// still gives the one conflict error at its own <c>panel</c> attribute.</summary>
    [Fact]
    public void AWindowOnAPanelInsideASlotIsAPanelConflictError()
    {
        string text = SoundText.Replace(
            "<ui:PanelRef name=\"de.hud\" />",
            "<ui:Slot name=\"top\"><ui:PanelRef name=\"de.bag.panel\" /></ui:Slot>");
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), text));

        Assert.Equal(DefinitionErrorKind.PanelConflict, error.Kind);
        AssertAt(error, text, "panel=\"de.bag.panel\"");
        Assert.Equal(
            "The panel 'de.bag.panel' is also in the mode slot at line 5. "
                + "Put the panel in one window or in one mode slot.",
            error.Message);

        string unknownSlotText = SoundText.Replace(
            "<ui:PanelRef name=\"de.hud\" />",
            "<ui:Slot name=\"left\"><ui:PanelRef name=\"de.bag.panel\" /></ui:Slot>");
        IReadOnlyList<DefinitionError> errors = LoadErrors(CreateLoader(), unknownSlotText);

        Assert.Equal(2, errors.Count);
        Assert.Equal(DefinitionErrorKind.UnknownSlot, errors[0].Kind);
        AssertAt(errors[0], unknownSlotText, "name=\"left\"");
        Assert.Equal(
            "'left' is not a slot of the layout 'de.game'. The slots are top, bottom.",
            errors[0].Message);
        Assert.Equal(DefinitionErrorKind.PanelConflict, errors[1].Kind);
        AssertAt(errors[1], unknownSlotText, "panel=\"de.bag.panel\"");
        Assert.Equal(
            "The panel 'de.bag.panel' is also in the mode slot at line 5. "
                + "Put the panel in one window or in one mode slot.",
            errors[1].Message);
    }

    /// <summary>"The position" of the conflict rule: a conflict error is always at the <c>panel</c> attribute of a
    /// <c>Window</c>, in both entry orders. The window before its mode and the window after it give the same
    /// place, and the line inside the message is the line of the <c>PanelRef</c> name in each order.</summary>
    [Fact]
    public void APanelConflictSitsAtTheWindowInBothEntryOrders()
    {
        const string WindowFirst = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="de.bag.panel" slot="top" template="de.panel" />
            <ui:Layout name="de.game" template="de.layout" />
            <ui:Window name="de.bag" panel="de.bag.panel" />
            <ui:Mode name="de.play" layout="de.game"><ui:PanelRef name="de.bag.panel" /></ui:Mode>
            </ui:Definitions>
            """;
        DefinitionError before = Assert.Single(LoadErrors(CreateLoader(), WindowFirst));

        Assert.Equal(DefinitionErrorKind.PanelConflict, before.Kind);
        AssertAt(before, WindowFirst, "panel=\"de.bag.panel\"");
        Assert.Equal(
            "The panel 'de.bag.panel' is also in the mode slot at line 5. "
                + "Put the panel in one window or in one mode slot.",
            before.Message);

        const string ModeFirst = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="de.bag.panel" slot="top" template="de.panel" />
            <ui:Layout name="de.game" template="de.layout" />
            <ui:Mode name="de.play" layout="de.game"><ui:PanelRef name="de.bag.panel" /></ui:Mode>
            <ui:Window name="de.bag" panel="de.bag.panel" />
            </ui:Definitions>
            """;
        DefinitionError after = Assert.Single(LoadErrors(CreateLoader(), ModeFirst));

        Assert.Equal(DefinitionErrorKind.PanelConflict, after.Kind);
        AssertAt(after, ModeFirst, "panel=\"de.bag.panel\"");
        Assert.Equal(
            "The panel 'de.bag.panel' is also in the mode slot at line 4. "
                + "Put the panel in one window or in one mode slot.",
            after.Message);
    }

    /// <summary>"A window and a mode" of the conflict rule: two modes place one panel, and the window gives one
    /// error with the line of the first <c>PanelRef</c>. The second place gives no second error.</summary>
    [Fact]
    public void TwoModesWithThePanelGiveOneErrorAtTheFirstPanelRef()
    {
        const string Text = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="de.bag.panel" slot="top" template="de.panel" />
            <ui:Layout name="de.game" template="de.layout" />
            <ui:Mode name="de.a" layout="de.game"><ui:PanelRef name="de.bag.panel" /></ui:Mode>
            <ui:Mode name="de.b" layout="de.game"><ui:PanelRef name="de.bag.panel" /></ui:Mode>
            <ui:Window name="de.bag" panel="de.bag.panel" />
            </ui:Definitions>
            """;
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), Text));

        Assert.Equal(DefinitionErrorKind.PanelConflict, error.Kind);
        AssertAt(error, Text, "panel=\"de.bag.panel\"");
        Assert.Equal(
            "The panel 'de.bag.panel' is also in the mode slot at line 4. "
                + "Put the panel in one window or in one mode slot.",
            error.Message);
    }

    /// <summary>"Both faults" of the conflict rule: one text with two windows and one mode place gives two
    /// errors. The claiming window gives the mode message, and each later window gives the window message with
    /// the line of the claim.</summary>
    [Fact]
    public void BothFaultsInOneTextGiveTheTwoConflictMessages()
    {
        const string Text = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="de.bag.panel" slot="top" template="de.panel" />
            <ui:Layout name="de.game" template="de.layout" />
            <ui:Mode name="de.play" layout="de.game"><ui:PanelRef name="de.bag.panel" /></ui:Mode>
            <ui:Window name="de.a" panel="de.bag.panel" />
            <ui:Window name="de.b" panel="de.bag.panel" />
            </ui:Definitions>
            """;
        IReadOnlyList<DefinitionError> errors = LoadErrors(CreateLoader(), Text);

        Assert.Equal(2, errors.Count);
        Assert.Equal(DefinitionErrorKind.PanelConflict, errors[0].Kind);
        AssertAt(errors[0], Text, "panel=\"de.bag.panel\"");
        Assert.Equal(
            "The panel 'de.bag.panel' is also in the mode slot at line 4. "
                + "Put the panel in one window or in one mode slot.",
            errors[0].Message);
        Assert.Equal(DefinitionErrorKind.PanelConflict, errors[1].Kind);
        AssertAt(errors[1], Text, "panel=\"de.bag.panel\"", 2);
        Assert.Equal(
            "The panel 'de.bag.panel' is in the window at line 5 already. Give each window its own panel.",
            errors[1].Message);
    }

    /// <summary>"A window name that repeats" of the conflict rule: a copy of a window with the same name and the
    /// same panel is one fault. It gives one <c>DuplicateName</c> error and no <c>PanelConflict</c> (O4, first
    /// choice).</summary>
    [Fact]
    public void ACopyOfAWindowGivesTheDuplicateNameErrorOnly()
    {
        string text = SoundText.Replace(
            "</ui:Window>",
            "</ui:Window>\n<ui:Window name=\"de.bag\" panel=\"de.bag.panel\" />");
        DefinitionError error = Assert.Single(LoadErrors(CreateLoader(), text));

        Assert.Equal(DefinitionErrorKind.DuplicateName, error.Kind);
        AssertAt(error, text, "name=\"de.bag\"", 2);
        Assert.Equal("'de.bag' names a window already. Give each window one name.", error.Message);
    }

    /// <summary>"A window name that repeats" of the conflict rule with three windows on one panel: a copy of a window
    /// that does not claim the panel is still one fault. The second window gives one <c>PanelConflict</c> at its
    /// <c>panel</c> attribute, and the third window, a copy of the second, gives one <c>DuplicateName</c> and no
    /// <c>PanelConflict</c>.</summary>
    [Fact]
    public void ACopyOfAWindowThatDoesNotClaimItsPanelGivesTheDuplicateNameErrorOnly()
    {
        const string Text = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="p" slot="top" template="de.panel" />
            <ui:Window name="a" panel="p" />
            <ui:Window name="b" panel="p" />
            <ui:Window name="b" panel="p" />
            </ui:Definitions>
            """;
        IReadOnlyList<DefinitionError> errors = LoadErrors(CreateLoader(), Text);

        Assert.Equal(2, errors.Count);
        Assert.Equal(DefinitionErrorKind.PanelConflict, errors[0].Kind);
        AssertAt(errors[0], Text, "panel=\"p\"", 2);
        Assert.Equal(
            "The panel 'p' is in the window at line 3 already. Give each window its own panel.",
            errors[0].Message);
        Assert.Equal(DefinitionErrorKind.DuplicateName, errors[1].Kind);
        AssertAt(errors[1], Text, "name=\"b\"", 2);
        Assert.Equal("'b' names a window already. Give each window one name.", errors[1].Message);
    }

    /// <summary>Point 7 of "The Follow-On Rule for Windows" with the conflict rule: an unknown panel claims
    /// nothing, so two windows on one unknown panel give two <c>UnknownPanel</c> errors and no
    /// <c>PanelConflict</c>.</summary>
    [Fact]
    public void TwoWindowsOnOneUnknownPanelGiveNoConflict()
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
        Assert.Equal("'no.such' is not a panel of this text. Add a Panel entry with this name.", errors[0].Message);
        Assert.Equal("'no.such' is not a panel of this text. Add a Panel entry with this name.", errors[1].Message);
    }

    /// <summary>"Faulty entries take part" of the conflict rule: a faulty panel entry counts. A window on a panel
    /// with no <c>template</c> that a mode places gives the <c>MissingAttribute</c> error of the panel and one
    /// <c>PanelConflict</c> at the window.</summary>
    [Fact]
    public void AConflictOnAFaultyPanelCounts()
    {
        const string Text = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="de.bag.panel" slot="top" />
            <ui:Layout name="de.game" template="de.layout" />
            <ui:Mode name="de.play" layout="de.game"><ui:PanelRef name="de.bag.panel" /></ui:Mode>
            <ui:Window name="de.bag" panel="de.bag.panel" />
            </ui:Definitions>
            """;
        IReadOnlyList<DefinitionError> errors = LoadErrors(CreateLoader(), Text);

        Assert.Equal(2, errors.Count);
        Assert.Equal(DefinitionErrorKind.MissingAttribute, errors[0].Kind);
        AssertAt(errors[0], Text, "ui:Panel");
        Assert.Equal("Panel needs the attribute 'template'.", errors[0].Message);
        Assert.Equal(DefinitionErrorKind.PanelConflict, errors[1].Kind);
        AssertAt(errors[1], Text, "panel=\"de.bag.panel\"");
        Assert.Equal(
            "The panel 'de.bag.panel' is also in the mode slot at line 4. "
                + "Put the panel in one window or in one mode slot.",
            errors[1].Message);
    }

    /// <summary>"Faulty entries take part" of the conflict rule: a <c>PanelRef</c> of a faulty mode counts. A mode
    /// with an unknown layout gives its <c>UnknownLayout</c> error, and the window on its panel gives one
    /// <c>PanelConflict</c> with the line of the <c>PanelRef</c>.</summary>
    [Fact]
    public void AConflictOnAModeWithAnUnknownLayoutCounts()
    {
        const string Text = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="de.bag.panel" slot="top" template="de.panel" />
            <ui:Layout name="de.game" template="de.layout" />
            <ui:Mode name="de.play" layout="gam"><ui:PanelRef name="de.bag.panel" /></ui:Mode>
            <ui:Window name="de.bag" panel="de.bag.panel" />
            </ui:Definitions>
            """;
        IReadOnlyList<DefinitionError> errors = LoadErrors(CreateLoader(), Text);

        Assert.Equal(2, errors.Count);
        Assert.Equal(DefinitionErrorKind.UnknownLayout, errors[0].Kind);
        AssertAt(errors[0], Text, "layout=\"gam\"");
        Assert.Equal("'gam' is not a layout of this text. Add a Layout entry with this name.", errors[0].Message);
        Assert.Equal(DefinitionErrorKind.PanelConflict, errors[1].Kind);
        AssertAt(errors[1], Text, "panel=\"de.bag.panel\"");
        Assert.Equal(
            "The panel 'de.bag.panel' is also in the mode slot at line 4. "
                + "Put the panel in one window or in one mode slot.",
            errors[1].Message);
    }

    /// <summary>The <c>MissingAttribute</c> row of the error table with the conflict rule: a window with no
    /// <c>name</c> still takes part in the conflict. It gives the read-pass error at its element and one
    /// <c>PanelConflict</c> at its own <c>panel</c> attribute, because it repeats the panel of the first
    /// window.</summary>
    [Fact]
    public void AWindowWithNoNameThatConflictsGivesTwoErrors()
    {
        string text = SoundText.Replace(
            "</ui:Definitions>",
            "<ui:Window panel=\"de.bag.panel\" />\n</ui:Definitions>");
        IReadOnlyList<DefinitionError> errors = LoadErrors(CreateLoader(), text);

        Assert.Equal(2, errors.Count);
        // The first window holds the occurrences 1 and 2 of "ui:Window": its start tag and its end tag.
        Assert.Equal(DefinitionErrorKind.MissingAttribute, errors[0].Kind);
        AssertAt(errors[0], text, "ui:Window", 3);
        Assert.Equal("Window needs the attribute 'name'.", errors[0].Message);
        Assert.Equal(DefinitionErrorKind.PanelConflict, errors[1].Kind);
        AssertAt(errors[1], text, "panel=\"de.bag.panel\"", 2);
        Assert.Equal(
            "The panel 'de.bag.panel' is in the window at line 6 already. Give each window its own panel.",
            errors[1].Message);
    }

    /// <summary><c>PanelConflict</c> joins the enum at byte value 14.</summary>
    [Fact]
    public void PanelConflictKeepsItsByteValue()
    {
        Assert.Equal(14, (byte)DefinitionErrorKind.PanelConflict);
    }
}
