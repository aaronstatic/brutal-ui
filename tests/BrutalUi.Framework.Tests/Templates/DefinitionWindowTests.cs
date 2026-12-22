using System;
using System.Collections.Generic;
using System.Text;
using Brutal.Numerics;
using BrutalUi.Core;
using BrutalUi.Core.Tests;
using BrutalUi.Markup;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// One <c>ui:Window</c> loads into the record the C# form gives. Each test compares the loaded
/// record with the C# record getter by getter, never with <c>==</c>, because the generated equality compares the
/// name copies by reference (A1).
/// </summary>
/// <remarks>
/// <para>
/// The texts use the XML of "The XML Form" of the plan, with <c>resizable="false"</c>, <c>closable="false"</c>,
/// and <c>modal="true"</c>: each value differs from its default. The loader checks each reference, each repeat,
/// each size, and each conflict, so each text that names a panel, a layout, or a mode carries those entries in
/// the same text. The window panel sits in no mode of the text, because a panel that stands in a window and in a
/// mode slot gives <c>PanelConflict</c>.
/// </para>
/// <para>
/// One <see cref="DefinitionLoader"/> serves one <see cref="TemplateLoader"/>, so each load makes its own pair.
/// The <c>RegisterTo</c> tests create a manager the way <c>DefinitionParityTests</c> does.
/// </para>
/// </remarks>
public sealed class DefinitionWindowTests
{
    /// <summary>Gets the panel template: one element with no child.</summary>
    private static ReadOnlySpan<byte> PanelTemplate => "<ui:Element name=\"dw.panelRoot\" xmlns:ui=\"brutal-ui\" />"u8;

    /// <summary>Gets the layout template: a root with the slots <c>top</c> and <c>bottom</c>.</summary>
    private static ReadOnlySpan<byte> LayoutTemplate => """
        <ui:Element pickable="false" xmlns:ui="brutal-ui"><ui:SlotContainer slot="top" /><ui:SlotContainer slot="bottom" /></ui:Element>
        """u8;

    /// <summary>
    /// The full window of "The XML Form" with each flag away from its default loads into the record that the C#
    /// form gives: every getter matches, and the one <c>ModeRef</c> gives the one mode name <c>play</c>.
    /// </summary>
    [Fact]
    public void AFullWindowEqualsTheCSharpRecordOnEachGetter()
    {
        const string Text = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="bag.panel" slot="none" template="bag.panel" />
            <ui:Layout name="game" template="game.layout" />
            <ui:Mode name="play" layout="game" />
            <ui:Window name="bag" panel="bag.panel" title="Bag" position="40 60" size="320 200" min-size="160 120"
            resizable="false" closable="false" modal="true"><ui:ModeRef name="play" /></ui:Window>
            </ui:Definitions>
            """;
        DefinitionLoadResult result = Load(CreateLoader(), Text);
        Assert.True(result.Succeeded);
        WindowDefinition loaded = Assert.Single(result.Windows);

        WindowDefinition code = new(new WindowDefinition.CreateInfo
        {
            Name = "bag"u8,
            Panel = "bag.panel"u8,
            Title = "Bag"u8,
            DefaultPosition = new float2(40f, 60f),
            DefaultSize = new float2(320f, 200f),
            MinimumSize = new float2(160f, 120f),
            Resizable = false,
            Closable = false,
            Modal = true,
            Modes = [new WindowMode("play"u8)],
        });

        AssertSameWindow(code, loaded);
    }

    /// <summary>
    /// A window with <c>name</c> and <c>panel</c> only has each default: no title, no localized title, the place
    /// (0, 0), no default size, the minimum size (0, 0), <c>resizable</c> and <c>closable</c> true,
    /// <c>modal</c> false, and no mode.
    /// </summary>
    [Fact]
    public void AWindowWithOnlyNameAndPanelHasEachDefault()
    {
        const string Text = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="bag.panel" slot="none" template="bag.panel" />
            <ui:Window name="bag" panel="bag.panel" />
            </ui:Definitions>
            """;
        DefinitionLoadResult result = Load(CreateLoader(), Text);
        Assert.True(result.Succeeded);
        WindowDefinition loaded = Assert.Single(result.Windows);

        WindowDefinition code = new(new WindowDefinition.CreateInfo
        {
            Name = "bag"u8,
            Panel = "bag.panel"u8,
        });

        AssertSameWindow(code, loaded);
        Assert.True(loaded.Title.IsEmpty);
        Assert.Null(loaded.LocalizedTitle);
        Assert.Equal(new float2(0f, 0f), loaded.DefaultPosition);
        Assert.Null(loaded.DefaultSize);
        Assert.Equal(new float2(0f, 0f), loaded.MinimumSize);
        Assert.True(loaded.Resizable);
        Assert.True(loaded.Closable);
        Assert.False(loaded.Modal);
        Assert.Equal(0, loaded.ModeCount);
    }

    /// <summary>
    /// <c>title-key</c> with <c>title</c> gives an <see cref="Brutal.Localization.LString"/> with the key as its
    /// id and the title text as its template, and an empty <c>Title</c>. <c>title-key</c> alone gives an empty
    /// template.
    /// </summary>
    [Fact]
    public void ATitleKeyGivesALocalizedTitleWithAndWithoutATitle()
    {
        const string Text = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="bag.panel" slot="none" template="bag.panel" />
            <ui:Panel name="chat.panel" slot="none" template="bag.panel" />
            <ui:Window name="bag" panel="bag.panel" title="Bag" title-key="definition-window-tests.bag" />
            <ui:Window name="chat" panel="chat.panel" title-key="definition-window-tests.chat" />
            </ui:Definitions>
            """;
        DefinitionLoadResult result = Load(CreateLoader(), Text);
        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Windows.Count);

        WindowDefinition withTitle = result.Windows[0];
        Assert.True(withTitle.Title.IsEmpty);
        Assert.NotNull(withTitle.LocalizedTitle);
        Assert.Equal("definition-window-tests.bag", withTitle.LocalizedTitle!.Id.ToString());
        Assert.Equal("Bag", withTitle.LocalizedTitle.Template);

        WindowDefinition onlyKey = result.Windows[1];
        Assert.True(onlyKey.Title.IsEmpty);
        Assert.NotNull(onlyKey.LocalizedTitle);
        Assert.Equal("definition-window-tests.chat", onlyKey.LocalizedTitle!.Id.ToString());
        Assert.Equal(string.Empty, onlyKey.LocalizedTitle.Template);
    }

    /// <summary>
    /// Extra whitespace in <c>position</c> and in a flag loads: <c>position="  40   60  "</c> gives the place
    /// (40, 60), and <c>closable=" false "</c> gives the flag false. The step trims each value before it reads it.
    /// </summary>
    [Fact]
    public void ExtraWhitespaceInPositionAndInAFlagLoads()
    {
        const string Text = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="bag.panel" slot="none" template="bag.panel" />
            <ui:Window name="bag" panel="bag.panel" position="  40   60  " closable=" false " />
            </ui:Definitions>
            """;
        DefinitionLoadResult result = Load(CreateLoader(), Text);
        Assert.True(result.Succeeded);
        WindowDefinition loaded = Assert.Single(result.Windows);

        WindowDefinition code = new(new WindowDefinition.CreateInfo
        {
            Name = "bag"u8,
            Panel = "bag.panel"u8,
            DefaultPosition = new float2(40f, 60f),
            Closable = false,
        });

        AssertSameWindow(code, loaded);
    }

    /// <summary>
    /// A window before its panel, its layout, and its mode loads with the same data, because the resolve pass checks the
    /// names after the read pass has each entry.
    /// </summary>
    [Fact]
    public void AWindowBeforeItsPanelAndModeLoads()
    {
        const string Text = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Window name="bag" panel="bag.panel" title="Bag"><ui:ModeRef name="play" /></ui:Window>
            <ui:Panel name="bag.panel" slot="none" template="bag.panel" />
            <ui:Layout name="game" template="game.layout" />
            <ui:Mode name="play" layout="game" />
            </ui:Definitions>
            """;
        DefinitionLoadResult result = Load(CreateLoader(), Text);
        Assert.True(result.Succeeded);
        WindowDefinition loaded = Assert.Single(result.Windows);

        WindowDefinition code = new(new WindowDefinition.CreateInfo
        {
            Name = "bag"u8,
            Panel = "bag.panel"u8,
            Title = "Bag"u8,
            Modes = [new WindowMode("play"u8)],
        });

        AssertSameWindow(code, loaded);
    }

    /// <summary>
    /// Two windows load in the order of the text, not in name order: <c>chat</c> stands before <c>bag</c>, and
    /// each record keeps its own panel and its own mode list.
    /// </summary>
    [Fact]
    public void TwoWindowsKeepTheOrderOfTheText()
    {
        const string Text = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="chat.panel" slot="none" template="bag.panel" />
            <ui:Panel name="bag.panel" slot="none" template="bag.panel" />
            <ui:Layout name="game" template="game.layout" />
            <ui:Mode name="play" layout="game" />
            <ui:Window name="chat" panel="chat.panel" title="Chat"><ui:ModeRef name="play" /></ui:Window>
            <ui:Window name="bag" panel="bag.panel" title="Bag" />
            </ui:Definitions>
            """;
        DefinitionLoadResult result = Load(CreateLoader(), Text);
        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Windows.Count);

        Assert.True(result.Windows[0].Name.SequenceEqual("chat"u8));
        Assert.True(result.Windows[0].Panel.SequenceEqual("chat.panel"u8));
        Assert.True(result.Windows[0].Title.SequenceEqual("Chat"u8));
        Assert.Equal(1, result.Windows[0].ModeCount);
        Assert.True(result.Windows[0].GetModeName(0).SequenceEqual("play"u8));

        Assert.True(result.Windows[1].Name.SequenceEqual("bag"u8));
        Assert.True(result.Windows[1].Panel.SequenceEqual("bag.panel"u8));
        Assert.True(result.Windows[1].Title.SequenceEqual("Bag"u8));
        Assert.Equal(0, result.Windows[1].ModeCount);
    }

    /// <summary>
    /// A failed load gives an empty <c>Windows</c> list: a window with no <c>panel</c> attribute gives one
    /// <c>MissingAttribute</c> error, and the all-or-nothing result holds no record of any kind.
    /// </summary>
    [Fact]
    public void AFailedLoadGivesAnEmptyWindowsList()
    {
        const string Text = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="bag.panel" slot="none" template="bag.panel" />
            <ui:Window name="bag" title="Bag" />
            </ui:Definitions>
            """;
        DefinitionLoadResult result = Load(CreateLoader(), Text);
        DefinitionError error = Assert.Single(result.Errors);

        Assert.False(result.Succeeded);
        Assert.Equal(DefinitionErrorKind.MissingAttribute, error.Kind);
        Assert.Equal("Window needs the attribute 'panel'.", error.Message);
        Assert.Empty(result.Windows);
        Assert.Empty(result.Panels);
        Assert.Empty(result.Layouts);
        Assert.Empty(result.Modes);
    }

    /// <summary>
    /// <c>RegisterTo</c> on a manager with a <c>WindowManager</c> gives one controller for each panel and registers
    /// both windows: each name opens with its content. Before the first mode the listed window <c>chat</c> stays
    /// hidden and records open (A7), so the test applies the mode <c>play</c> with one update before it asserts
    /// <c>IsShown</c>.
    /// </summary>
    [Fact]
    public void RegisterToWithAWindowManagerRegistersBothWindows()
    {
        const string Text = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="chat.panel" slot="none" template="bag.panel" />
            <ui:Panel name="bag.panel" slot="none" template="bag.panel" />
            <ui:Layout name="game" template="game.layout" />
            <ui:Mode name="play" layout="game" />
            <ui:Window name="chat" panel="chat.panel" title="Chat"><ui:ModeRef name="play" /></ui:Window>
            <ui:Window name="bag" panel="bag.panel" title="Bag" />
            </ui:Definitions>
            """;
        DefinitionLoadResult result = Load(CreateLoader(), Text);
        Assert.True(result.Succeeded);

        UiContext context = CreateContext();
        UiManager ui = CreateManager(context);
        WindowManager windows = new(new WindowManager.CreateInfo { Ui = ui });
        IReadOnlyList<PanelController> controllers = result.RegisterTo(ui);

        Assert.Equal(2, controllers.Count);
        Assert.NotNull(controllers[0]);
        Assert.NotNull(controllers[1]);

        // Each window member accepts the two names, so both records registered. Each open builds the content root.
        windows.Open("chat"u8);
        windows.Open("bag"u8);
        Assert.True(windows.IsOpen("chat"u8));
        Assert.True(windows.IsOpen("bag"u8));
        Assert.NotNull(windows.GetChrome("chat"u8).Content);
        Assert.NotNull(windows.GetChrome("bag"u8).Content);
        Assert.True(windows.GetChrome("chat"u8).Title.SequenceEqual("Chat"u8));

        // A7: before the first mode, the window with a list stays hidden, and the window with no list shows.
        Assert.False(windows.IsShown("chat"u8));
        Assert.True(windows.IsShown("bag"u8));

        // SetMode takes the target, and the update runs the diff with its window step: chat lists play, and bag
        // lists no mode, so both stand in the layer after it.
        ui.SetMode("play"u8);
        context.Update(0f);
        Assert.True(windows.IsShown("chat"u8));
        Assert.True(windows.IsShown("bag"u8));
    }

    /// <summary>
    /// <c>RegisterTo</c> on a manager with no <c>WindowManager</c> throws <see cref="InvalidOperationException"/>
    /// with the full message for the two-window text and registers nothing: the panel name of the text stays free.
    /// The same manager without a window manager still takes each record of a text with no window: one controller
    /// for each panel, and the mode of the text applies.
    /// </summary>
    [Fact]
    public void RegisterToWithoutAWindowManagerThrowsAndANoWindowTextStillRegisters()
    {
        const string WindowText = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="chat.panel" slot="none" template="bag.panel" />
            <ui:Panel name="bag.panel" slot="none" template="bag.panel" />
            <ui:Layout name="game" template="game.layout" />
            <ui:Mode name="play" layout="game" />
            <ui:Window name="chat" panel="chat.panel" title="Chat"><ui:ModeRef name="play" /></ui:Window>
            <ui:Window name="bag" panel="bag.panel" title="Bag" />
            </ui:Definitions>
            """;
        const string PlainText = """
            <ui:Definitions xmlns:ui="brutal-ui">
            <ui:Panel name="chat.panel" slot="none" template="bag.panel" />
            <ui:Panel name="bag.panel" slot="none" template="bag.panel" />
            <ui:Layout name="game" template="game.layout" />
            <ui:Mode name="play" layout="game" />
            </ui:Definitions>
            """;
        DefinitionLoadResult windowResult = Load(CreateLoader(), WindowText);
        Assert.True(windowResult.Succeeded);

        UiManager ui = CreateManager(CreateContext());
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            () => windowResult.RegisterTo(ui));
        Assert.Equal(
            "The definitions hold a window, and the UiManager has no window manager. Create a WindowManager for the UiManager before RegisterTo.",
            error.Message);

        // The check sits before the panels, so the name of one text panel stays free.
        PanelController free = ui.Register(new PanelDefinition("chat.panel"u8, "none"u8, static _ => new Element()));
        Assert.NotNull(free);

        // A manager with no window manager still takes each record of a text with no window.
        DefinitionLoadResult plainResult = Load(CreateLoader(), PlainText);
        Assert.True(plainResult.Succeeded);
        UiContext plainContext = CreateContext();
        UiManager plain = CreateManager(plainContext);
        IReadOnlyList<PanelController> plainControllers = plainResult.RegisterTo(plain);

        Assert.Equal(2, plainControllers.Count);

        // The update runs the diff, so the mode of the text is current after it.
        plain.SetMode("play"u8);
        plainContext.Update(0f);
        Assert.True(plain.CurrentMode!.Name.SequenceEqual("play"u8));
    }

    /// <summary>Compares two window records getter by getter, because the generated equality compares the name
    /// copies by reference.</summary>
    /// <param name="expected">The C# record.</param>
    /// <param name="loaded">The loaded record.</param>
    private static void AssertSameWindow(WindowDefinition expected, WindowDefinition loaded)
    {
        Assert.True(expected.Name.SequenceEqual(loaded.Name));
        Assert.True(expected.Panel.SequenceEqual(loaded.Panel));
        Assert.True(expected.Title.SequenceEqual(loaded.Title));
        if (expected.LocalizedTitle is null)
        {
            Assert.Null(loaded.LocalizedTitle);
        }
        else
        {
            Assert.NotNull(loaded.LocalizedTitle);
            Assert.Equal(expected.LocalizedTitle.Id.ToString(), loaded.LocalizedTitle!.Id.ToString());
            Assert.Equal(expected.LocalizedTitle.Template, loaded.LocalizedTitle.Template);
        }

        Assert.Equal(expected.DefaultPosition, loaded.DefaultPosition);
        Assert.Equal(expected.DefaultSize, loaded.DefaultSize);
        Assert.Equal(expected.MinimumSize, loaded.MinimumSize);
        Assert.Equal(expected.Resizable, loaded.Resizable);
        Assert.Equal(expected.Closable, loaded.Closable);
        Assert.Equal(expected.Modal, loaded.Modal);
        Assert.Equal(expected.ModeCount, loaded.ModeCount);
        for (int i = 0; i < expected.ModeCount; i++)
        {
            Assert.True(expected.GetModeName(i).SequenceEqual(loaded.GetModeName(i)));
        }
    }

    /// <summary>Creates a loader with the panel template and the layout template on a new template loader.</summary>
    private static DefinitionLoader CreateLoader()
    {
        DefinitionLoader loader = new(new TemplateLoader());
        loader.AddTemplate("bag.panel", PanelTemplate);
        loader.AddTemplate("game.layout", LayoutTemplate);
        return loader;
    }

    /// <summary>Loads one definitions text with the source name <c>defs.xml</c>.</summary>
    private static DefinitionLoadResult Load(DefinitionLoader loader, string text)
    {
        return loader.Load(Encoding.UTF8.GetBytes(text), "defs.xml");
    }

    /// <summary>Creates a context with a measurer, a default font size of 16, and a viewport of 800 by 600.</summary>
    /// <returns>The context.</returns>
    private static UiContext CreateContext()
    {
        return new UiContext(new UiContext.CreateInfo { Measurer = new RecordingRenderer(), DefaultFontSize = 16f })
        {
            ViewportSize = new float2(800f, 600f),
        };
    }

    /// <summary>Creates a manager on one context, with a fresh panel context.</summary>
    /// <param name="context">The context.</param>
    /// <returns>The manager.</returns>
    private static UiManager CreateManager(UiContext context)
    {
        return new UiManager(new UiManager.CreateInfo { Context = context, Panels = CreatePanels() });
    }

    /// <summary>Creates a panel context with a new command registry, event bus, and service registry.</summary>
    /// <returns>The panel context.</returns>
    private static PanelContext CreatePanels()
    {
        return new PanelContext
        {
            Commands = new CommandRegistry(),
            Events = new EventBus(),
            Services = new ServiceRegistry(),
        };
    }
}
