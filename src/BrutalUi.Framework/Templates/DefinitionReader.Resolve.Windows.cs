using System;
using System.Collections.Generic;
using System.Text;
using Brutal.Localization;
using Brutal.Numerics;
using BrutalUi.Markup;

namespace BrutalUi.Framework;

/// <summary>
/// The window step of the resolve pass, step 5 after the modes: the name checks and the typed value reads of each
/// <c>Window</c> entry and the build of the window records.
/// </summary>
/// <remarks>
/// <para>
/// A value that is not two finite numbers or not a boolean gives one <see cref="DefinitionErrorKind.InvalidValue"/>
/// error at the attribute. A negative size number gives one <see cref="DefinitionErrorKind.InvalidValue"/> error at
/// the attribute. An empty value already has its error from the read pass, so the step skips it as an absent value
/// (the follow-on rule). The step checks the window names, the panel name, the panel conflict, the mode names,
/// and the repeated mode.
/// </para>
/// <para>
/// The step builds a record only when the load holds no error (Decision 6), so <see cref="DefinitionLoader.Load"/>
/// never throws for a text. The title rule: <c>title-key</c> wins and gives an <see cref="LString"/> with the
/// <c>title</c> value as its template, or an empty one, and an empty title; <c>title</c> alone gives the title text.
/// This is the rule of <c>TryReadText</c> in <c>BuiltInElements.cs</c>.
/// </para>
/// </remarks>
internal sealed partial class DefinitionReader
{
    /// <summary>Checks the names and reads the typed values of each window entry, and builds the records, in the
    /// order of the text.</summary>
    /// <param name="windows">The list that takes the window records.</param>
    /// <param name="panelNames">The panel name table of the text.</param>
    /// <param name="modeNames">The mode name table of the text.</param>
    private void ResolveWindows(
        List<WindowDefinition> windows,
        Dictionary<string, int> panelNames,
        Dictionary<string, int> modeNames)
    {
        // The window names have their own table, so a window and a panel can share one name. The first entry of a
        // name wins. A later entry gives DuplicateName at its name attribute (the check order of the loader).
        Dictionary<string, int> windowNames = BuildNames(_windowEntries, static entry => entry.Name);
        ReportDuplicates(_windowEntries, windowNames, static entry => entry.Name, "window");

        // The conflict rule: the line of the first PanelRef name attribute of each panel, in the order of the text.
        // A PanelRef of a faulty mode, one in an unknown slot, and one that names a faulty panel entry all count.
        // A placement with no name has its error from the read pass, so the walk skips it.
        Dictionary<string, int> modePanelLines = new(StringComparer.Ordinal);
        for (int m = 0; m < _modeEntries.Count; m++)
        {
            List<PlacementEntry> placements = _modeEntries[m].Placements;
            for (int p = 0; p < placements.Count; p++)
            {
                DefinitionValue placementName = placements[p].Name;
                if (placementName.HasName)
                {
                    modePanelLines.TryAdd(placementName.Text!, placementName.Line);
                }
            }
        }

        // The index of the window that claims each panel. The first window in the order of the text claims.
        Dictionary<string, int> windowPanels = new(StringComparer.Ordinal);

        // The (name, panel) pair of each window that the loop saw. A repeated pair is a copy of an earlier window.
        HashSet<(string Name, string Panel)> seenWindows = [];

        for (int i = 0; i < _windowEntries.Count; i++)
        {
            WindowEntry entry = _windowEntries[i];

            // The panel: the name must exist in the text. A faulty panel entry is still in the table, so a reference
            // to it gives no second error (the follow-on rule).
            if (entry.Panel.HasName && !panelNames.ContainsKey(entry.Panel.Text!))
            {
                AddError(
                    DefinitionErrorKind.UnknownPanel,
                    $"'{entry.Panel.Text}' is not a panel of this text. Add a Panel entry with this name.",
                    entry.Panel.Line,
                    entry.Panel.Column);
            }
            else if (entry.Panel.HasName)
            {
                // The conflict, after the name exists (the check order of the loader). An unknown panel claims
                // nothing. One window gives one conflict error at most. The error sits at the panel attribute of the
                // window, never at a PanelRef.
                string panel = entry.Panel.Text!;

                // A copy of a window is one fault: it gives DuplicateName from the name check, so it gives no
                // conflict. The pair of each earlier window decides a copy, not the owner of the panel. A window
                // with no name cannot be a copy, so it can claim and can conflict.
                bool isCopy = entry.Name.HasName && !seenWindows.Add((entry.Name.Text!, panel));
                if (!windowPanels.TryAdd(panel, i))
                {
                    WindowEntry owner = _windowEntries[windowPanels[panel]];
                    if (!isCopy)
                    {
                        AddError(
                            DefinitionErrorKind.PanelConflict,
                            $"The panel '{panel}' is in the window at line {owner.Panel.Line} already. "
                                + "Give each window its own panel.",
                            entry.Panel.Line,
                            entry.Panel.Column);
                    }
                }
                else if (modePanelLines.TryGetValue(panel, out int modeLine))
                {
                    AddError(
                        DefinitionErrorKind.PanelConflict,
                        $"The panel '{panel}' is also in the mode slot at line {modeLine}. "
                            + "Put the panel in one window or in one mode slot.",
                        entry.Panel.Line,
                        entry.Panel.Column);
                }
            }

            // The check order of the loader: position, then size, then min-size, then size against min-size, then
            // the three flags. A skipped or faulty value leaves the default, and only a sound size value gives a
            // size to the record.
            TryReadPair(entry.Position, out float2 position);
            bool sizeSound = TryReadSize(entry.Size, "size", out float2 sizeValue);
            float2? size = sizeSound ? sizeValue : null;
            bool minSound = TryReadSize(entry.MinSize, "min-size", out float2 minSize);

            // Compare size with min-size only when both values are sound (the follow-on rule).
            if (sizeSound && minSound && (sizeValue.X < minSize.X || sizeValue.Y < minSize.Y))
            {
                AddError(
                    DefinitionErrorKind.InvalidValue,
                    $"The size '{entry.Size.Text}' is smaller than the min-size '{entry.MinSize.Text}'. "
                        + "Write a size of min-size or more on each axis.",
                    entry.Size.Line,
                    entry.Size.Column);
            }

            bool? resizable = ReadFlag(entry.Resizable);
            bool? closable = ReadFlag(entry.Closable);
            bool? modal = ReadFlag(entry.Modal);

            // The title rule. An empty title or title-key value has its error from the read pass, so the step reads
            // only the values that hold a name.
            byte[] title = [];
            LString? localizedTitle = null;
            if (entry.TitleKey.HasName)
            {
                string template = entry.Title.HasName ? entry.Title.Text! : string.Empty;
                localizedTitle = new LString(entry.TitleKey.Text!, template);
            }
            else if (entry.Title.HasName)
            {
                title = Encoding.UTF8.GetBytes(entry.Title.Text!);
            }

            // The mode names, in the order of the text. A ModeRef with no name or with an empty name has its error
            // from the read pass, so the step skips it (the follow-on rule). Each other name must exist in the text,
            // and one window lists one mode one time.
            List<WindowMode> modes = [];
            HashSet<string> listed = new(StringComparer.Ordinal);
            for (int m = 0; m < entry.Modes.Count; m++)
            {
                DefinitionValue modeValue = entry.Modes[m];
                if (!modeValue.HasName)
                {
                    continue;
                }

                string modeName = modeValue.Text!;
                if (!modeNames.ContainsKey(modeName))
                {
                    AddError(
                        DefinitionErrorKind.UnknownMode,
                        $"'{modeName}' is not a mode of this text. Add a Mode entry with this name.",
                        modeValue.Line,
                        modeValue.Column);
                    continue;
                }

                if (!listed.Add(modeName))
                {
                    AddError(
                        DefinitionErrorKind.DuplicateName,
                        $"'{modeName}' is in this window already. A window lists a mode one time.",
                        modeValue.Line,
                        modeValue.Column);
                    continue;
                }

                modes.Add(new WindowMode(Encoding.UTF8.GetBytes(modeName)));
            }

            if (Errors.Count > 0)
            {
                continue;
            }

            // The read pass proved name and panel present, so both texts are non-null here (Decision 6).
            windows.Add(new WindowDefinition(new WindowDefinition.CreateInfo
            {
                Name = Encoding.UTF8.GetBytes(entry.Name.Text!),
                Panel = Encoding.UTF8.GetBytes(entry.Panel.Text!),
                Title = title,
                LocalizedTitle = localizedTitle,
                DefaultPosition = position,
                DefaultSize = size,
                MinimumSize = minSize,
                Resizable = resizable,
                Closable = closable,
                Modal = modal ?? false,
                Modes = modes.ToArray(),
            }));
        }
    }

    /// <summary>Reads a value of two numbers with XML whitespace between them, by the value grammar of the
    /// templates.</summary>
    /// <param name="value">The attribute value. A value with <c>HasName</c> false is skipped as an absent value.</param>
    /// <param name="pair">The two numbers, or (0, 0) on a skip or a fault.</param>
    /// <returns><see langword="true"/> when the value holds two finite numbers. On a fault, the method adds one
    /// <see cref="DefinitionErrorKind.InvalidValue"/> error at the attribute.</returns>
    private bool TryReadPair(DefinitionValue value, out float2 pair)
    {
        pair = default;
        if (!value.HasName)
        {
            return false;
        }

        Span<float> numbers = stackalloc float[2];
        if (!TemplateValues.TryParseNumbers(TemplateValues.Trim(value.Text!), numbers))
        {
            AddError(
                DefinitionErrorKind.InvalidValue,
                $"'{value.Text}' is not two numbers. Write two numbers with a space between them, for example '320 200'.",
                value.Line,
                value.Column);
            return false;
        }

        pair = new float2(numbers[0], numbers[1]);
        return true;
    }

    /// <summary>Reads a value of two numbers and rejects a negative component.</summary>
    /// <param name="value">The attribute value. A value with <c>HasName</c> false is skipped as an absent value.</param>
    /// <param name="name">The attribute name, for the message: <c>size</c> or <c>min-size</c>.</param>
    /// <param name="pair">The two numbers. A value that is not a pair gives (0, 0). The caller reads the pair only
    /// when the method returns <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when the pair is sound, so the value holds two numbers and no component is
    /// negative. On a negative pair, the method adds one <see cref="DefinitionErrorKind.InvalidValue"/> error at the
    /// attribute. A value that is not a pair keeps its error from <see cref="TryReadPair"/>.</returns>
    private bool TryReadSize(DefinitionValue value, string name, out float2 pair)
    {
        if (!TryReadPair(value, out pair))
        {
            return false;
        }

        if (pair.X < 0f || pair.Y < 0f)
        {
            AddError(
                DefinitionErrorKind.InvalidValue,
                $"'{value.Text}' holds a negative number. Write numbers of 0 or more for '{name}'.",
                value.Line,
                value.Column);
            return false;
        }

        return true;
    }

    /// <summary>Reads a value of <c>true</c> or <c>false</c>, by the value grammar of the templates.</summary>
    /// <param name="value">The attribute value. A value with <c>HasName</c> false is skipped as an absent value.</param>
    /// <returns>The flag, or <see langword="null"/> for an absent value or a skipped one. On a value that is not a
    /// boolean, the method adds one <see cref="DefinitionErrorKind.InvalidValue"/> error at the attribute and
    /// returns <see langword="null"/>.</returns>
    private bool? ReadFlag(DefinitionValue value)
    {
        if (!value.HasName)
        {
            return null;
        }

        if (!TemplateValues.TryParseBool(TemplateValues.Trim(value.Text!), out bool flag))
        {
            AddError(
                DefinitionErrorKind.InvalidValue,
                $"'{value.Text}' is not a boolean. Write 'true' or 'false'.",
                value.Line,
                value.Column);
            return null;
        }

        return flag;
    }
}
