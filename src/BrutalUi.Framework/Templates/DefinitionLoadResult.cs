using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace BrutalUi.Framework;

/// <summary>
/// The result of one <see cref="DefinitionLoader.Load"/> call: the four record lists, or the error list.
/// </summary>
/// <remarks>
/// <para>
/// <strong>All or nothing.</strong> One error or more gives <see langword="false"/> for
/// <see cref="Succeeded"/>, the full sorted <see cref="Errors"/> list, and empty record lists. No error gives the
/// four record lists and an empty <see cref="Errors"/> list. A caller never reads a record from a failed result.
/// </para>
/// <para>
/// <strong>The register order.</strong> <see cref="RegisterTo"/> registers the panels first, then the layouts, then
/// the modes, then the windows (Q6). This is the order in which the names must exist: a panel layout pair before the
/// mode that names them, and each mode before the window that lists it. The method registers the windows through the
/// <see cref="WindowManager"/> attached to the <see cref="UiManager"/>; see <see cref="Windows"/>.
/// </para>
/// <para>
/// <strong>A name that a manager holds.</strong> The load checks duplicate names inside one text only (A6).
/// <see cref="RegisterTo"/> throws <see cref="ArgumentException"/> on three causes, in the register order of
/// panels, then layouts, then modes, then windows: the <see cref="UiManager"/> holds the name of a record, the
/// <see cref="WindowManager"/> holds the name of a window, or the <see cref="CommandRegistry"/> holds one of the
/// three command names of a window. <see cref="RegisterTo"/> is not atomic: the records before the throw stay
/// registered, a clashing window registers nothing, and the call gives no list. The list serves
/// <see cref="PanelController.EnsureRoot"/> before the first frame.
/// </para>
/// </remarks>
public sealed class DefinitionLoadResult
{
    /// <summary>The message of <see cref="RegisterTo"/> when the records hold a window and the
    /// <see cref="UiManager"/> has no window manager.</summary>
    private const string NoWindowManagerMessage =
        "The definitions hold a window, and the UiManager has no window manager. Create a WindowManager for the UiManager before RegisterTo.";

    /// <summary>Creates a result. The lists are the final content; the constructor wraps them.</summary>
    /// <param name="panels">The panel records, in text order.</param>
    /// <param name="layouts">The layout records, in text order.</param>
    /// <param name="modes">The mode records, in text order.</param>
    /// <param name="windows">The window records, in text order.</param>
    /// <param name="errors">The errors, sorted by line, then column.</param>
    private DefinitionLoadResult(
        List<PanelDefinition> panels,
        List<LayoutDefinition> layouts,
        List<ModeDefinition> modes,
        List<WindowDefinition> windows,
        List<DefinitionError> errors)
    {
        Panels = new ReadOnlyCollection<PanelDefinition>(panels);
        Layouts = new ReadOnlyCollection<LayoutDefinition>(layouts);
        Modes = new ReadOnlyCollection<ModeDefinition>(modes);
        Windows = new ReadOnlyCollection<WindowDefinition>(windows);
        Errors = new ReadOnlyCollection<DefinitionError>(errors);
    }

    /// <summary>Gets the panel records, in the order of the text. The list is empty when
    /// <see cref="Errors"/> holds one error or more.</summary>
    public IReadOnlyList<PanelDefinition> Panels { get; }

    /// <summary>Gets the layout records, in the order of the text. The list is empty when
    /// <see cref="Errors"/> holds one error or more.</summary>
    public IReadOnlyList<LayoutDefinition> Layouts { get; }

    /// <summary>Gets the mode records, in the order of the text. The list is empty when
    /// <see cref="Errors"/> holds one error or more.</summary>
    public IReadOnlyList<ModeDefinition> Modes { get; }

    /// <summary>Gets the window records, in the order of the text. The list is empty when
    /// <see cref="Errors"/> holds one error or more. <see cref="RegisterTo"/> registers these records last, through
    /// the <see cref="WindowManager"/> of the <see cref="UiManager"/>.</summary>
    public IReadOnlyList<WindowDefinition> Windows { get; }

    /// <summary>Gets the errors, sorted by line, then column. The list is empty when the load succeeded.</summary>
    public IReadOnlyList<DefinitionError> Errors { get; }

    /// <summary>Gets a value that indicates whether the load gave no error.</summary>
    /// <value><see langword="true"/> when <see cref="Errors"/> is empty.</value>
    public bool Succeeded => Errors.Count == 0;

    /// <summary>Creates a success result.</summary>
    /// <param name="panels">The panel records, in text order.</param>
    /// <param name="layouts">The layout records, in text order.</param>
    /// <param name="modes">The mode records, in text order.</param>
    /// <param name="windows">The window records, in text order.</param>
    /// <returns>The result.</returns>
    internal static DefinitionLoadResult Success(
        List<PanelDefinition> panels,
        List<LayoutDefinition> layouts,
        List<ModeDefinition> modes,
        List<WindowDefinition> windows)
    {
        return new DefinitionLoadResult(panels, layouts, modes, windows, new List<DefinitionError>());
    }

    /// <summary>Creates a failure result.</summary>
    /// <param name="errors">The errors, sorted by line, then column. The list must not be empty.</param>
    /// <returns>The result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="errors"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="errors"/> is empty. A result with no error is a success.</exception>
    internal static DefinitionLoadResult Failure(List<DefinitionError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        if (errors.Count == 0)
        {
            throw new ArgumentException(
                "A failure result needs one error or more. Call Success when the load gave no error.",
                nameof(errors));
        }

        return new DefinitionLoadResult(
            new List<PanelDefinition>(),
            new List<LayoutDefinition>(),
            new List<ModeDefinition>(),
            new List<WindowDefinition>(),
            errors);
    }

    /// <summary>Registers the records on a manager: the panels, then the layouts, then the modes, then the windows.
    /// Gives the controllers of the panels, in the order of <see cref="Panels"/>.</summary>
    /// <remarks>
    /// <para>
    /// The method registers nothing for a failed result. It throws with one <see cref="DefinitionError.ToString"/>
    /// line for each error, separated by LF. This is the form of
    /// <see cref="BrutalUi.Markup.TemplateLoadResult.GetRootOrThrow"/>.
    /// </para>
    /// <para>
    /// The window rule: when the result holds a window and the <see cref="UiManager"/> has no
    /// <see cref="WindowManager"/>, the method throws <see cref="InvalidOperationException"/> before it registers
    /// anything. Else the method registers each window of <see cref="Windows"/> last, through the window manager. The
    /// call opens no window.
    /// </para>
    /// <para>
    /// The list serves <see cref="PanelController.EnsureRoot"/> before the first frame: the caller builds each
    /// panel root at build time and keeps the controllers it needs. The returned list is a
    /// <see cref="ReadOnlyCollection{T}"/> over the panel order of the text.
    /// </para>
    /// <para>
    /// The call is not atomic. The method registers the panels, then the layouts, then the modes, then the windows.
    /// One register call throws <see cref="ArgumentException"/> (A6) on three causes: the <see cref="UiManager"/>
    /// holds the name of a record, the <see cref="WindowManager"/> holds the name of a window, or the
    /// <see cref="CommandRegistry"/> holds one of the three command names of a window. The manager checks the window
    /// name first, then the three command names. The records before the clash stay registered, a clashing window
    /// registers nothing, and a throw in the middle gives no list. A second <see cref="RegisterTo"/> on the same
    /// manager then fails on the first panel name. A game that needs a clean manager builds the manager again and
    /// calls <see cref="RegisterTo"/> once for each text, or registers the records itself.
    /// </para>
    /// </remarks>
    /// <param name="ui">The manager that takes the records.</param>
    /// <returns>The controller of each panel, in the order of <see cref="Panels"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ui"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result holds one error or more, or the result holds a window
    /// and the <see cref="UiManager"/> has no window manager. Nothing registers.</exception>
    /// <exception cref="ArgumentException">The <see cref="UiManager"/> holds the name of a record already, the
    /// <see cref="WindowManager"/> holds the name of a window, or the <see cref="CommandRegistry"/> holds a command
    /// name of a window. The records before the clash stay registered, and the call gives no list.</exception>
    public IReadOnlyList<PanelController> RegisterTo(UiManager ui)
    {
        ArgumentNullException.ThrowIfNull(ui);

        if (!Succeeded)
        {
            StringBuilder text = new();
            for (int i = 0; i < Errors.Count; i++)
            {
                if (i > 0)
                {
                    text.Append('\n');
                }

                text.Append(Errors[i].ToString());
            }

            throw new InvalidOperationException(text.ToString());
        }

        if (Windows.Count > 0 && ui.Windows is null)
        {
            throw new InvalidOperationException(NoWindowManagerMessage);
        }

        PanelController[] controllers = new PanelController[Panels.Count];
        for (int i = 0; i < Panels.Count; i++)
        {
            controllers[i] = ui.Register(Panels[i]);
        }

        foreach (LayoutDefinition layout in Layouts)
        {
            ui.Register(layout);
        }

        foreach (ModeDefinition mode in Modes)
        {
            ui.Register(mode);
        }

        foreach (WindowDefinition window in Windows)
        {
            ui.Windows!.Register(window);
        }

        return new ReadOnlyCollection<PanelController>(controllers);
    }
}
