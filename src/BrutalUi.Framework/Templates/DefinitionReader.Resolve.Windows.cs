using System;
using System.Collections.Generic;
using System.Text;
using Brutal.Localization;
using Brutal.Numerics;
using BrutalUi.Markup;

namespace BrutalUi.Framework;

/// <summary>
/// The window step of the resolve pass, step 5 after the modes: the typed value reads of each <c>Window</c> entry
/// and the build of the window records.
/// </summary>
/// <remarks>
/// <para>
/// A value that is not two finite numbers or not a boolean gives one <see cref="DefinitionErrorKind.InvalidValue"/>
/// error at the attribute. An empty value already has its error from the read pass, so the step skips it as an
/// absent value (the follow-on rule). Phase 1 checks no reference, no repeat, no negative size, and no conflict; the
/// later groups of the feature add those checks.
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
    /// <summary>Reads the typed values of each window entry and builds the records, in the order of the text.</summary>
    /// <param name="windows">The list that takes the window records.</param>
    private void ResolveWindows(List<WindowDefinition> windows)
    {
        for (int i = 0; i < _windowEntries.Count; i++)
        {
            WindowEntry entry = _windowEntries[i];

            // The check order of the loader: position, then size, then min-size, then the three flags. A skipped or
            // faulty value leaves the default, and only a sound size value gives a size to the record.
            TryReadPair(entry.Position, out float2 position);
            float2? size = TryReadPair(entry.Size, out float2 sizeValue) ? sizeValue : null;
            TryReadPair(entry.MinSize, out float2 minSize);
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
            // from the read pass, so the step skips it (the follow-on rule). Phase 2 adds the name checks.
            List<WindowMode> modes = [];
            for (int m = 0; m < entry.Modes.Count; m++)
            {
                if (entry.Modes[m].HasName)
                {
                    modes.Add(new WindowMode(Encoding.UTF8.GetBytes(entry.Modes[m].Text!)));
                }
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
