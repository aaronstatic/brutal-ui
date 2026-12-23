using System;
using System.Text;
using Brutal.Localization;
using Brutal.Numerics;

namespace BrutalUi.Framework;

/// <summary>
/// One mode name that a window opens in. It is an entry of the mode list of a <see cref="WindowDefinition"/>.
/// </summary>
/// <remarks>
/// A UTF-8 literal is a span and cannot sit in an array, so the struct copies the name. A
/// <see langword="default"/> value holds no name, and the <see cref="WindowDefinition"/> constructor rejects it.
/// </remarks>
public readonly struct WindowMode
{
    /// <summary>The copy of the name.</summary>
    private readonly byte[]? _name;

    /// <summary>
    /// Creates a mode entry. The constructor copies the name.
    /// </summary>
    /// <param name="name">The UTF-8 name of the mode.</param>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty.</exception>
    public WindowMode(ReadOnlySpan<byte> name)
    {
        if (name.IsEmpty)
        {
            throw new ArgumentException("The name of a window mode must not be empty.", nameof(name));
        }

        _name = name.ToArray();
    }

    /// <summary>Gets the UTF-8 name of the mode. The span is empty for a <see langword="default"/> value.</summary>
    public ReadOnlySpan<byte> Name => _name;

    /// <summary>Gets the copy of the name for the window record. No code writes the array.</summary>
    internal byte[]? NameBytes => _name;
}

/// <summary>
/// The definition of a window: a UTF-8 name, the name of its content panel, a title, a place and a size, two flags,
/// and the modes that it opens in.
/// </summary>
/// <remarks>
/// <para>
/// The record copies each name at build time, so a change of the source bytes changes nothing. A name getter returns
/// a span over the copy and allocates nothing.
/// </para>
/// <para>
/// <see cref="Resizable"/> and <see cref="Closable"/> each hold <see langword="true"/> when the create-info gives
/// <see langword="null"/>. A loader reads an absent attribute as <see langword="null"/>, so the record keeps one
/// source of each default. <see cref="Modal"/> holds <see langword="false"/> when the create-info omits it.
/// </para>
/// <para>
/// An empty mode list is valid, and it means that the window stays open in each mode. A non-empty list names the
/// modes that the window opens in.
/// </para>
/// <para>
/// Set <see cref="Title"/> or <see cref="LocalizedTitle"/>, not both. <see cref="Title"/> is the UTF-8 text. A
/// localized title reads back through <see cref="LocalizedTitle"/>, and <see cref="Title"/> stays empty.
/// </para>
/// <para>
/// Each position and size component must be finite. A negative position is valid, because the window chrome clamps
/// the shown place. A size component of 0 is valid, and a <see cref="DefaultSize"/> equal to the
/// <see cref="MinimumSize"/> is valid. The mode list names each mode one time.
/// </para>
/// <para>
/// The record keeps the equality that the compiler generates. It compares the name copies by reference, so two
/// records from two constructor calls are not equal, and a <see langword="with"/> copy equals its source. Compare the
/// names with <c>Name.SequenceEqual(other)</c>. The record has no <see langword="init"/> member, so a
/// <see langword="with"/> expression cannot change a member and cannot skip the validation.
/// </para>
/// <para>
/// <see cref="object.ToString"/> shows the names and the mode count as text. It allocates, so use it in a debugger
/// and a log, not in a frame. The record runs on the UI thread.
/// </para>
/// </remarks>
public sealed record WindowDefinition
{
    /// <summary>The copy of the name.</summary>
    private readonly byte[] _name;

    /// <summary>The copy of the content panel name.</summary>
    private readonly byte[] _panel;

    /// <summary>The copy of the title text. The array is empty for no title and for a localized title.</summary>
    private readonly byte[] _title;

    /// <summary>The optional localized title.</summary>
    private readonly LString? _localizedTitle;

    /// <summary>The default place of the window.</summary>
    private readonly float2 _defaultPosition;

    /// <summary>The optional default size. <see langword="null"/> lets the stylesheet or the content size the window.</summary>
    private readonly float2? _defaultSize;

    /// <summary>The minimum size of the window.</summary>
    private readonly float2 _minimumSize;

    /// <summary>Whether the player can resize the window.</summary>
    private readonly bool _resizable;

    /// <summary>Whether the player can close the window.</summary>
    private readonly bool _closable;

    /// <summary>Whether the window is modal: it shows above each window that is not modal, blocks the input to
    /// everything below it, and keeps the keyboard focus. See the modal rule and the focus rule in the remarks of
    /// <see cref="WindowManager"/>.</summary>
    private readonly bool _modal;

    /// <summary>The mode names, in the order of the list. The array is empty when the window opens in each mode.</summary>
    private readonly byte[][] _modes;

    /// <summary>
    /// Creates a definition. The constructor copies the names and the title, and reuses the name copies of the modes.
    /// </summary>
    /// <param name="info">The create-info. It holds the UTF-8 names, the title, the place, the size, the flags, and the modes.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="info"/> has an empty name, an empty panel, both a title and a localized title, a position
    /// component that is not finite, a size component that is not finite or is negative, a default size below the
    /// minimum size on an axis, a mode entry that is a <see langword="default"/> value, or one mode name two times.
    /// </exception>
    public WindowDefinition(in CreateInfo info)
    {
        if (info.Name.IsEmpty)
        {
            throw new ArgumentException("The name of a window must not be empty.", nameof(info));
        }

        if (info.Panel.IsEmpty)
        {
            throw new ArgumentException("The panel of a window must not be empty.", nameof(info));
        }

        if (!info.Title.IsEmpty && info.LocalizedTitle is not null)
        {
            throw new ArgumentException(
                "Set Title or LocalizedTitle of the WindowDefinition.CreateInfo, not both.", nameof(info));
        }

        if (!float.IsFinite(info.DefaultPosition.X) || !float.IsFinite(info.DefaultPosition.Y))
        {
            throw new ArgumentException("The default position of a window must hold finite numbers.", nameof(info));
        }

        if (!IsSoundSize(info.MinimumSize))
        {
            throw new ArgumentException(
                "The minimum size of a window must hold finite numbers of 0 or more.", nameof(info));
        }

        if (info.DefaultSize is { } defaultSize)
        {
            if (!IsSoundSize(defaultSize))
            {
                throw new ArgumentException(
                    "The default size of a window must hold finite numbers of 0 or more.", nameof(info));
            }

            if (defaultSize.X < info.MinimumSize.X || defaultSize.Y < info.MinimumSize.Y)
            {
                throw new ArgumentException(
                    "The default size of a window must not be smaller than its minimum size on an axis.",
                    nameof(info));
            }
        }

        for (int i = 0; i < info.Modes.Length; i++)
        {
            if (info.Modes[i].NameBytes is null)
            {
                throw new ArgumentException("An entry of the mode list must not be empty.", nameof(info));
            }
        }

        for (int i = 0; i < info.Modes.Length; i++)
        {
            for (int j = i + 1; j < info.Modes.Length; j++)
            {
                if (info.Modes[i].Name.SequenceEqual(info.Modes[j].Name))
                {
                    throw new ArgumentException("A window must not list a mode two times.", nameof(info));
                }
            }
        }

        byte[][] modes = new byte[info.Modes.Length][];
        for (int i = 0; i < info.Modes.Length; i++)
        {
            modes[i] = info.Modes[i].NameBytes!;
        }

        _name = info.Name.ToArray();
        _panel = info.Panel.ToArray();
        _title = info.Title.ToArray();
        _localizedTitle = info.LocalizedTitle;
        _defaultPosition = info.DefaultPosition;
        _defaultSize = info.DefaultSize;
        _minimumSize = info.MinimumSize;
        _resizable = info.Resizable ?? true;
        _closable = info.Closable ?? true;
        _modal = info.Modal;
        _modes = modes;
    }

    /// <summary>Shows whether each component of a size is finite and 0 or more.</summary>
    /// <param name="size">The size to check.</param>
    /// <returns><see langword="true"/> when the constructor accepts the size.</returns>
    private static bool IsSoundSize(float2 size)
    {
        return float.IsFinite(size.X) && float.IsFinite(size.Y) && size.X >= 0f && size.Y >= 0f;
    }

    /// <summary>Gets the UTF-8 name of the window.</summary>
    public ReadOnlySpan<byte> Name => _name;

    /// <summary>Gets the UTF-8 name of the content panel of the window.</summary>
    public ReadOnlySpan<byte> Panel => _panel;

    /// <summary>Gets the UTF-8 title text. The span is empty for no title, and for a localized title.</summary>
    public ReadOnlySpan<byte> Title => _title;

    /// <summary>Gets the localized title, or <see langword="null"/> when the window has none.</summary>
    public LString? LocalizedTitle => _localizedTitle;

    /// <summary>Gets the default place of the window. It is (0, 0) for no value.</summary>
    public float2 DefaultPosition => _defaultPosition;

    /// <summary>
    /// Gets the default size of the window. <see langword="null"/> lets the stylesheet or the content size the window.
    /// </summary>
    public float2? DefaultSize => _defaultSize;

    /// <summary>Gets the minimum size of the window. It is (0, 0) for no value.</summary>
    public float2 MinimumSize => _minimumSize;

    /// <summary>Gets whether the player can resize the window. The default is <see langword="true"/>.</summary>
    public bool Resizable => _resizable;

    /// <summary>Gets whether the player can close the window. The default is <see langword="true"/>.</summary>
    public bool Closable => _closable;

    /// <summary>
    /// Gets whether the window is modal: it shows above each window that is not modal, blocks the input to everything
    /// below it, and keeps the keyboard focus. The default is <see langword="false"/>. See the modal rule and the focus
    /// rule in the remarks of <see cref="WindowManager"/>.
    /// </summary>
    public bool Modal => _modal;

    /// <summary>Gets the count of modes. A count of 0 means that the window stays open in each mode.</summary>
    public int ModeCount => _modes.Length;

    /// <summary>Gets the UTF-8 name of a mode.</summary>
    /// <param name="index">The index of the mode, from 0 to <see cref="ModeCount"/> minus 1.</param>
    /// <returns>The name of the mode.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is outside the range.</exception>
    public ReadOnlySpan<byte> GetModeName(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _modes.Length);
        return _modes[index];
    }

    /// <summary>
    /// The create-info of a <see cref="WindowDefinition"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The type is a <see langword="ref struct"/> on purpose, so a caller can write a UTF-8 literal with
    /// <c>"bag"u8</c> and give no array. Set <see cref="Name"/> and <see cref="Panel"/>. Each other member has a safe
    /// default.
    /// </para>
    /// <para>
    /// <see cref="Resizable"/> and <see cref="Closable"/> are <see cref="Nullable{T}"/> of <see cref="bool"/>,
    /// because a field initializer does not run for a <see langword="default"/> value. <see langword="null"/> means
    /// the default of <see langword="true"/>. The record reads each flag once.
    /// </para>
    /// </remarks>
    public ref struct CreateInfo
    {
        /// <summary>The UTF-8 name of the window. The record copies it.</summary>
        public required ReadOnlySpan<byte> Name;

        /// <summary>The UTF-8 name of the content panel. The record copies it.</summary>
        public required ReadOnlySpan<byte> Panel;

        /// <summary>The UTF-8 title text. The record copies it. Set it or <see cref="LocalizedTitle"/>, not both.</summary>
        public ReadOnlySpan<byte> Title;

        /// <summary>The localized title. <see langword="null"/> gives none. Set it or <see cref="Title"/>, not both.</summary>
        public LString? LocalizedTitle;

        /// <summary>The default place of the window. Each component must be finite; a negative number is valid.
        /// The default is (0, 0).</summary>
        public float2 DefaultPosition;

        /// <summary>
        /// The default size of the window. Each component must be finite, 0 or more, and not below the same component
        /// of <see cref="MinimumSize"/>. <see langword="null"/> lets the stylesheet or the content size the window.
        /// </summary>
        public float2? DefaultSize;

        /// <summary>The minimum size of the window. Each component must be finite and 0 or more. The default is
        /// (0, 0).</summary>
        public float2 MinimumSize;

        /// <summary>Whether the player can resize the window. <see langword="null"/> means <see langword="true"/>.</summary>
        public bool? Resizable;

        /// <summary>Whether the player can close the window. <see langword="null"/> means <see langword="true"/>.</summary>
        public bool? Closable;

        /// <summary>Whether the window is modal: it shows above each window that is not modal, blocks the input to
        /// everything below it, and keeps the keyboard focus. The default is <see langword="false"/>. See the modal
        /// rule and the focus rule in the remarks of <see cref="WindowManager"/>.</summary>
        public bool Modal;

        /// <summary>The modes that the window opens in. An empty span means each mode. The list names each mode
        /// one time.</summary>
        public ReadOnlySpan<WindowMode> Modes;
    }

    /// <summary>Writes the names and the mode count as text for <see cref="object.ToString"/>.</summary>
    /// <param name="builder">The builder of the text.</param>
    /// <returns><see langword="true"/> always, because the method writes members.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Name = ");
        builder.Append(Encoding.UTF8.GetString(_name));
        builder.Append(", Panel = ");
        builder.Append(Encoding.UTF8.GetString(_panel));
        builder.Append(", ModeCount = ");
        builder.Append(_modes.Length);
        return true;
    }
}
