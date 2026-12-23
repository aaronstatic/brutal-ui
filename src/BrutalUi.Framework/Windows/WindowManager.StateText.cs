using System;
using System.Globalization;
using Brutal.Numerics;
using BrutalUi.Core;

namespace BrutalUi.Framework;

// The window state text part of the manager: the writer and the reader of the window positions, the sizes, and the
// open states.
// One version line, then one line per window, in the order of register. A line holds its fields in this order:
// window, x, y, width, height, and open. A semicolon separates two fields, and one name and one value make each
// field, with an equals sign between them. Each line ends with a line feed, and the text is UTF-8 with no space
// padding. The window field holds the name bytes unchanged. The x and y fields always appear. The width and height
// fields appear only on a window whose definition is resizable, and only when the axis has an inline pixel value
// above 0. The open field is the byte 0 or the byte 1, and a modal window writes none.
// WriteState returns the byte count, and a span that is too short returns the needed count with nothing written.
// Both counts come from one line writer, so they agree exactly. A game owns the file and the buffer: the manager
// reads no file and allocates nothing in the write. ReadState reads the same grammar back: the first non-empty line
// must name version 1, and the read skips a UTF-8 byte order mark before that line. Each later line is one window
// line, or one bad line that the read skips and counts. A bad line has no window, x, or y field, names a window
// that no entry holds, repeats a field name, holds an unknown field name, or holds a bad value. The width, height,
// and open fields may be absent. One number holds no white space and no NUL byte. The read parses the whole text
// before it changes a window. A registered window that no line names keeps its present state. The read applies no
// size to a window whose definition is not resizable, ignores the open field of a modal window, and runs the
// manager guard before it reads a byte.
// HasStateChanged compares each window with the state that the last register, successful write, or successful read
// stored. ResetPlacement and ResetAllPlacements write the position and the size of the definition back into the
// windows and change no open state.
public sealed partial class WindowManager
{
    /// <summary>
    /// The version that <see cref="WriteState"/> writes and that the reader accepts: <c>1</c>. The version line is
    /// the first non-empty line of a text.
    /// </summary>
    private const int StateVersion = 1;

    /// <summary>The version line of a text, with no line feed: <c>version=1</c>.</summary>
    private static ReadOnlySpan<byte> VersionLine => "version=1"u8;

    /// <summary>The name of the version field and its equals sign: <c>version=</c>.</summary>
    private static ReadOnlySpan<byte> VersionField => "version="u8;

    /// <summary>The byte that separates two fields of one line: a semicolon.</summary>
    private static ReadOnlySpan<byte> FieldSeparator => ";"u8;

    /// <summary>The byte that ends one line: a line feed.</summary>
    private static ReadOnlySpan<byte> LineFeed => "\n"u8;

    /// <summary>The name of the window field and its equals sign: <c>window=</c>.</summary>
    private static ReadOnlySpan<byte> WindowField => "window="u8;

    /// <summary>The name of the position field and its equals sign: <c>x=</c>.</summary>
    private static ReadOnlySpan<byte> XField => "x="u8;

    /// <summary>The name of the position field and its equals sign: <c>y=</c>.</summary>
    private static ReadOnlySpan<byte> YField => "y="u8;

    /// <summary>The name of the size field and its equals sign: <c>width=</c>.</summary>
    private static ReadOnlySpan<byte> WidthField => "width="u8;

    /// <summary>The name of the size field and its equals sign: <c>height=</c>.</summary>
    private static ReadOnlySpan<byte> HeightField => "height="u8;

    /// <summary>The name of the open field and its equals sign: <c>open=</c>.</summary>
    private static ReadOnlySpan<byte> OpenField => "open="u8;

    /// <summary>The value of the open field for an open window: the byte <c>1</c>.</summary>
    private static ReadOnlySpan<byte> OpenTrue => "1"u8;

    /// <summary>The value of the open field for a closed window: the byte <c>0</c>.</summary>
    private static ReadOnlySpan<byte> OpenFalse => "0"u8;

    /// <summary>
    /// The most bytes that one number writes. The shortest round-trip form of a <see cref="float"/> needs fewer
    /// than this.
    /// </summary>
    private const int MaxNumberBytes = 32;

    /// <summary>
    /// One parsed window line, held at the index of register. A field that the line omits keeps its default here.
    /// </summary>
    private struct WindowLine
    {
        /// <summary><see langword="true"/> when a good line exists for this window.</summary>
        public bool IsSet;

        /// <summary>The position of the line.</summary>
        public float2 Position;

        /// <summary>The size of the line. A component of 0 means that the line omits the field.</summary>
        public float2 Size;

        /// <summary>The open state of the line. <see langword="null"/> means that the line omits the field.</summary>
        public bool? Open;
    }

    /// <summary>
    /// Writes the state of every registered window as state text, and gives the byte count.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The byte-count rule: the method writes the version line, then one line per window, and it returns the count
    /// of bytes it wrote. An empty manager gives the version line alone, and the count is 10.
    /// </para>
    /// <para>
    /// The needed-count rule: a <paramref name="destination"/> that is shorter than the text gives the needed
    /// count, and the method writes no byte of the text. A caller sizes its buffer with that return, then calls
    /// again with a span of that size. Both counts come from one line writer over the same windows, so they agree
    /// exactly. A short buffer changes no byte and no compare state (A6).
    /// </para>
    /// <para>
    /// The field rule: the <c>window</c>, <c>x</c>, and <c>y</c> fields always appear. The <c>width</c> and
    /// <c>height</c> fields follow them, and the <c>open</c> field comes last. The <c>open</c> field appears on
    /// every line but the line of a modal window (A4).
    /// </para>
    /// <para>
    /// The resizable rule (Q7): the <c>width</c> and <c>height</c> fields appear only on a window whose
    /// definition has <c>Resizable</c> true, and only when the axis has an inline pixel value above 0. A window
    /// that the style sheet alone sizes, and a window that is not resizable, write no size field.
    /// </para>
    /// <para>
    /// The modal rule (A4): a modal window writes its position and its size and no <c>open</c> field. The open
    /// state of a modal window belongs to the game code, not to the text.
    /// </para>
    /// <para>
    /// The set-value rule (A1): the text holds the set <see cref="WindowChrome.Position"/> and the set size, not
    /// the shown ones. The layout applies the minimum size and the title bar rule at each update, so a window goes
    /// back to its place when a small viewport grows again.
    /// </para>
    /// <para>
    /// The name rule: a window name holds no semicolon and no line feed, because the writer emits the name bytes
    /// unchanged. Such a name can give a line that a reader skips or that names another window, but no exception
    /// (A8).
    /// </para>
    /// <para>
    /// The compare rule: after a successful write, the method stores the position, the size, and the open state of
    /// each window as its compare state (A6).
    /// </para>
    /// <para>
    /// The load-time rule: a game stores the text in its own file, and it owns the buffer. The method allocates
    /// nothing: it writes into <paramref name="destination"/> and formats each number into a stack buffer. A write
    /// is valid at each time, also inside a binding handler, because it changes no window.
    /// </para>
    /// </remarks>
    /// <param name="destination">The buffer that takes the text. An empty span measures the text.</param>
    /// <returns>
    /// The count of bytes written, or the count of bytes that the text needs when <paramref name="destination"/> is
    /// too short.
    /// </returns>
    public int WriteState(Span<byte> destination)
    {
        int needed = 0;
        WriteStateText(destination, ref needed, measure: true);
        if (destination.Length < needed)
        {
            return needed;
        }

        int written = 0;
        WriteStateText(destination, ref written, measure: false);
        for (int i = 0; i < _count; i++)
        {
            SaveCompareState(_entries[i]);
        }

        return written;
    }

    /// <summary>
    /// Reads one state text and applies it to the registered windows. The method gives the counts and the version.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The guard rule: the method runs the manager guard before the parse, so a call from a binding handler or
    /// inside the mode diff throws with the guard message of the manager. It also throws for a text that would
    /// change nothing. See the guard rule in the remarks of the class.
    /// </para>
    /// <para>
    /// The version rule: the first non-empty line must be <c>version=1</c>. The read skips a UTF-8 byte order mark
    /// before that line, so a text that an editor saved with a mark still names its version. A missing version line
    /// and an unreadable version each give <c>Version</c> 0, and an unknown number gives that number. Each of those
    /// reads applies no window, and a read of an unknown version stores no compare state (A6). A later
    /// <c>version=</c> line is a bad line, and the read counts it in <c>Skipped</c>.
    /// </para>
    /// <para>
    /// The line rule: one line feed ends one line. A carriage return before it is not part of a value, an empty
    /// line gives no count, and a last line with no line feed is good. The reader accepts each field order,
    /// because the lines land at the index of register. One number holds no white space and no NUL byte.
    /// </para>
    /// <para>
    /// The skip rule: one bad line is counted in the <c>Skipped</c> value and never thrown. A bad line is a line
    /// with no <c>window</c>, <c>x</c>, or <c>y</c> field; a window name that no registered window holds; an
    /// unknown field name, also an empty field; a repeated field; or a bad value. The read skips the whole line,
    /// and the window keeps its present state (Q5). A later line of a window that already has a good line also
    /// counts as skipped (A5).
    /// </para>
    /// <para>
    /// The keep rule (Q4): a registered window that the text does not name keeps its present state. At the start
    /// of a game, that state is the state of the definition.
    /// </para>
    /// <para>
    /// The default-size rule (A3): a good line that omits a size field gives the default size of the definition on
    /// that axis.
    /// </para>
    /// <para>
    /// The resizable rule (Q7): the read applies the position but no size to a window whose definition has
    /// <c>Resizable</c> false. The value check comes before this rule, so a <c>width=0</c> on such a window is
    /// still a bad line.
    /// </para>
    /// <para>
    /// The modal rule (A4): the read ignores an <c>open</c> field of a modal window and keeps its open state. The
    /// value check comes before this rule too, so an <c>open=2</c> on a modal window is still a bad line.
    /// </para>
    /// <para>
    /// The open rule (Q6): the read applies each open state at once, through the open and close paths of the
    /// manager, in the order of register and not in the order of the text. <see cref="OpenChanged"/> reports each
    /// change, and a first open runs the panel factory of the window. A line with no <c>open</c> field keeps the
    /// open state. The read calls <see cref="Open(ReadOnlySpan{byte})"/> for no window that is open already,
    /// because that call brings the window to the front; the open windows keep their place in the stack.
    /// </para>
    /// <para>
    /// The re-entry rule: an <see cref="OpenChanged"/> handler or a panel factory runs game code while step 2
    /// works. For a window that comes later in the order of register, the text wins at its turn, because the read
    /// re-reads the live state of each entry. For an earlier window, the handler wins. A handler that calls this
    /// method finishes the inner read first, and the outer read then goes on with its later windows. A factory or
    /// handler that registers a window leaves the new window closed at its defaults. An exception of a factory or
    /// a handler leaves the method with no wrap, as it leaves <see cref="Open(ReadOnlySpan{byte})"/>: the places of
    /// all windows are set, the windows before this one have their open state, and the later ones keep theirs. A
    /// handler that throws leaves the reported window in the new state of its report, because the manager changes the
    /// state before it calls. A factory that throws leaves its window closed. The compare state does not change (A2).
    /// </para>
    /// <para>
    /// The drag rule: a read does not end a running drag. The next move of that drag writes its own place, as it
    /// does after <see cref="ResetPlacement(ReadOnlySpan{byte})"/>.
    /// </para>
    /// <para>
    /// The load-time rule: a game owns the file, and the method reads no file of its own. The method allocates one
    /// array and can run the factory of a panel, so call it at load, after the last <see cref="Register"/>, not in
    /// the frame loop. A window that the game registers after the read keeps its defaults, and its line counts as
    /// skipped.
    /// </para>
    /// </remarks>
    /// <param name="text">The UTF-8 bytes of one state text.</param>
    /// <returns>
    /// The count of lines that the read applied, the count of lines that it skipped, and the version that the first
    /// line named.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// A binding handler runs, or the mode diff runs: the read then changes nothing. Or an open of a window throws, see
    /// <see cref="Open(ReadOnlySpan{byte})"/>: the places are then set. See the re-entry rule in the remarks.
    /// </exception>
    public (int Applied, int Skipped, int Version) ReadState(ReadOnlySpan<byte> text)
    {
        ThrowIfBlocked();

        // The byte order mark rule: drop a leading UTF-8 mark before the parse, so that the first line can name its
        // version. StyleTokenizer in BrutalUi.Markup has the same rule.
        if (text.StartsWith("\uFEFF"u8))
        {
            text = text[3..];
        }

        WindowLine[] lines = new WindowLine[_count];
        int applied = 0;
        int skipped = 0;
        bool sawVersion = false;

        // The line loop follows ReadBindings: find the line feed, trim a carriage return, and skip an empty line.
        int at = 0;
        while (at < text.Length)
        {
            int feed = text[at..].IndexOf((byte)'\n');
            int cut = feed < 0 ? -1 : at + feed;
            int end = cut < 0 ? text.Length : cut;
            ReadOnlySpan<byte> line = text[at..end].TrimEnd((byte)'\r');
            at = cut < 0 ? text.Length : cut + 1;
            if (line.IsEmpty)
            {
                continue;
            }

            if (!sawVersion)
            {
                if (!TryReadStateVersion(line, out int version))
                {
                    return (0, 0, version);
                }

                sawVersion = true;
                continue;
            }

            if (!TryReadStateLine(line, out int index, out WindowLine read) || lines[index].IsSet)
            {
                skipped++;
                continue;
            }

            lines[index] = read;
            applied++;
        }

        if (!sawVersion)
        {
            return (0, 0, 0);
        }

        // Step 1: the places and the sizes of all windows. No game code runs here.
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].IsSet)
            {
                ApplyPlacement(_entries[i], in lines[i]);
            }
        }

        // Step 2: the open states, in the order of register. Game code can run here, so read the live state of
        // each window. Read _entries[i] again in each turn; hold no copy of the array over a call. The modal rule
        // (A4) skips a modal window: its open state belongs to the game, not to the text.
        for (int i = 0; i < lines.Length; i++)
        {
            WindowEntry entry = _entries[i];
            if (lines[i].Open is not { } open || entry.Definition.Modal || entry.IsOpen == open)
            {
                continue;
            }

            if (open)
            {
                Open(entry);
            }
            else
            {
                Close(entry);
            }
        }

        // Step 3: store the compare state, so the read itself counts as no change (A6).
        for (int i = 0; i < _count; i++)
        {
            SaveCompareState(_entries[i]);
        }

        return (applied, skipped, StateVersion);
    }

    /// <summary>
    /// Gets a value that says whether a window changed since the state that the manager last stored for it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The compare point: <see cref="Register(WindowDefinition)"/>, a <see cref="WriteState"/> that fits its
    /// buffer, and a <see cref="ReadState"/> that ends without an exception store the position, the set size, and
    /// the open state of each window. A new window is therefore unchanged. A write into a short buffer, a read of
    /// an unknown version, and a read that an exception ends store nothing (A6), so the check keeps its value
    /// across such a call.
    /// </para>
    /// <para>
    /// The field rule: the check compares <see cref="WindowChrome.Position"/> and the set size component by
    /// component, and it compares the open state of a window that is not modal. It compares only what the text
    /// holds. A raise, the size of a window whose definition has <c>Resizable</c> false, and the open state of a
    /// modal window never make the check <see langword="true"/>, because the text holds no stack order, no size
    /// for such a window, and no open state for a modal one.
    /// </para>
    /// <para>
    /// The set rule: a set of <see cref="WindowChrome.Position"/> or <see cref="WindowChrome.Size"/> from code
    /// counts as a change, as a drag does. During a drag the check stays <see langword="false"/> until the first
    /// move that changes the place. From that move on it stays <see langword="true"/>, through the release and
    /// after it, because each move writes its place at once.
    /// </para>
    /// <para>
    /// The skip rule: a read that skipped one or more bad lines also gives <see langword="false"/>, because the
    /// read ends at the state that its good lines named (A6). A game that wants to repair its file writes when the
    /// <c>Skipped</c> count of the read is above 0, even when this check is <see langword="false"/>. The read stores
    /// the state that it ends with for every window, also for a window that the text does not name and for a change
    /// that an <see cref="OpenChanged"/> handler made, so the check can give <see langword="false"/> for a state
    /// that the text does not hold.
    /// </para>
    /// <para>
    /// The use: a game calls the check at a save time that the game picks, and skips the write when the check is
    /// <see langword="false"/>. The check walks the entries, allocates nothing, and runs no guard, so a call in a
    /// frame and inside a binding handler is safe.
    /// </para>
    /// </remarks>
    /// <value>
    /// <see langword="true"/> when a registered window holds a position, a set size, or a counted open state that
    /// differs from the stored one; otherwise <see langword="false"/>. A manager with no window gives
    /// <see langword="false"/>.
    /// </value>
    public bool HasStateChanged
    {
        get
        {
            for (int i = 0; i < _count; i++)
            {
                WindowEntry entry = _entries[i];
                if (entry.Chrome.Position != entry.SavedPosition || SetSize(entry) != entry.SavedSize)
                {
                    return true;
                }

                if (!entry.Definition.Modal && entry.IsOpen != entry.SavedOpen)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Puts the place and the size of one window back to the values of its definition. The open state and the
    /// place in the stack stay as they are.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The method writes <see cref="WindowDefinition.DefaultPosition"/> into <see cref="WindowChrome.Position"/>
    /// and <see cref="WindowDefinition.DefaultSize"/> into <see cref="WindowChrome.Size"/>, as the chrome build of
    /// <see cref="Register(WindowDefinition)"/> does. A definition with no default size clears both inline axes, so
    /// the style sheet gives the size again.
    /// </para>
    /// <para>
    /// The keep rule: the reset keeps the open state and the place in the stack, and it calls neither
    /// <see cref="WindowChrome.Moved"/> nor <see cref="WindowChrome.Resized"/>, because a set from code calls
    /// nothing.
    /// </para>
    /// <para>
    /// The reach rule: the reset works for a closed window, a modal window, and a window that is not resizable.
    /// </para>
    /// <para>
    /// The compare rule: the reset stores no compare state, so <see cref="HasStateChanged"/> can become
    /// <see langword="true"/> after it. A game that wants to save the reset layout writes after the reset.
    /// </para>
    /// <para>
    /// The guard rule: the reset runs no manager guard, because it writes inline values only, as a set of
    /// <see cref="WindowChrome.Position"/> does.
    /// </para>
    /// <para>
    /// The drag rule: the reset does not end a running drag. The next move of that drag writes its own place.
    /// </para>
    /// </remarks>
    /// <param name="name">The UTF-8 name of the window.</param>
    /// <exception cref="ArgumentException">No registered window holds <paramref name="name"/>.</exception>
    public void ResetPlacement(ReadOnlySpan<byte> name)
    {
        ResetPlacement(GetEntry(name));
    }

    /// <summary>
    /// Puts the place and the size of every registered window back to the values of its definition, with the rules
    /// of <see cref="ResetPlacement(ReadOnlySpan{byte})"/>. Open states and the stack stay as they are.
    /// </summary>
    public void ResetAllPlacements()
    {
        for (int i = 0; i < _count; i++)
        {
            ResetPlacement(_entries[i]);
        }
    }

    /// <summary>
    /// Writes the place and the size of the definition into the chrome of one entry. See the remarks of
    /// <see cref="ResetPlacement(ReadOnlySpan{byte})"/>.
    /// </summary>
    /// <param name="entry">The entry.</param>
    private static void ResetPlacement(WindowEntry entry)
    {
        entry.Chrome.Position = entry.Definition.DefaultPosition;
        entry.Chrome.Size = entry.Definition.DefaultSize ?? default;
    }

    /// <summary>
    /// Gives the set size of an entry: the inline pixel value of each axis, or 0 on an axis with no set value.
    /// An entry whose definition is not resizable gives (0, 0).
    /// </summary>
    /// <remarks>
    /// The getter of <see cref="WindowChrome.Size"/> falls back to the last layout, so the writer never reads it
    /// here. A percent value in <see cref="Element.Inline"/> counts as no set value. The resizable rule (Q7) reads
    /// the definition value, not the live chrome value.
    /// </remarks>
    /// <param name="entry">The entry.</param>
    /// <returns>The set size, with 0 on an axis with no set value.</returns>
    private static float2 SetSize(WindowEntry entry)
    {
        if (!entry.Definition.Resizable)
        {
            return default;
        }

        return new float2(SetAxis(entry.Chrome.Inline.Width), SetAxis(entry.Chrome.Inline.Height));
    }

    /// <summary>Gives the pixel value of one inline length, or 0 when the length sets no pixel value above 0.</summary>
    /// <param name="length">The inline length of one axis.</param>
    /// <returns>The value, or 0.</returns>
    private static float SetAxis(Length length)
    {
        return length.Unit == LengthUnit.Pixel && length.Value > 0f ? length.Value : 0f;
    }

    /// <summary>Stores the present position, set size, and open state of an entry as its compare state.</summary>
    /// <param name="entry">The entry.</param>
    private static void SaveCompareState(WindowEntry entry)
    {
        entry.SavedPosition = entry.Chrome.Position;
        entry.SavedSize = SetSize(entry);
        entry.SavedOpen = entry.IsOpen;
    }

    /// <summary>
    /// Writes the version line and each window line, or counts their bytes. Both passes call it, so the two counts
    /// agree.
    /// </summary>
    /// <param name="destination">The buffer of the write pass.</param>
    /// <param name="at">The running byte count, or the write position.</param>
    /// <param name="measure"><see langword="true"/> to count only; <see langword="false"/> to write.</param>
    private void WriteStateText(Span<byte> destination, ref int at, bool measure)
    {
        Emit(VersionLine, destination, ref at, measure);
        Emit(LineFeed, destination, ref at, measure);

        for (int i = 0; i < _count; i++)
        {
            WriteStateLine(_entries[i], destination, ref at, measure);
        }
    }

    /// <summary>Writes one window line, or counts its bytes. The two passes share it (the needed-count rule).</summary>
    /// <param name="entry">The entry of the line.</param>
    /// <param name="destination">The buffer of the write pass.</param>
    /// <param name="at">The running byte count, or the write position.</param>
    /// <param name="measure"><see langword="true"/> to count only; <see langword="false"/> to write.</param>
    private void WriteStateLine(WindowEntry entry, Span<byte> destination, ref int at, bool measure)
    {
        float2 position = entry.Chrome.Position;
        float2 size = SetSize(entry);

        Emit(WindowField, destination, ref at, measure);
        Emit(entry.Definition.Name, destination, ref at, measure);

        Emit(FieldSeparator, destination, ref at, measure);
        Emit(XField, destination, ref at, measure);
        EmitNumber(position.X, destination, ref at, measure);

        Emit(FieldSeparator, destination, ref at, measure);
        Emit(YField, destination, ref at, measure);
        EmitNumber(position.Y, destination, ref at, measure);

        if (size.X > 0f)
        {
            Emit(FieldSeparator, destination, ref at, measure);
            Emit(WidthField, destination, ref at, measure);
            EmitNumber(size.X, destination, ref at, measure);
        }

        if (size.Y > 0f)
        {
            Emit(FieldSeparator, destination, ref at, measure);
            Emit(HeightField, destination, ref at, measure);
            EmitNumber(size.Y, destination, ref at, measure);
        }

        // The modal rule (A4): a modal window writes no open field, so its separator stays off the line too.
        if (!entry.Definition.Modal)
        {
            Emit(FieldSeparator, destination, ref at, measure);
            Emit(OpenField, destination, ref at, measure);
            Emit(entry.IsOpen ? OpenTrue : OpenFalse, destination, ref at, measure);
        }

        Emit(LineFeed, destination, ref at, measure);
    }

    /// <summary>
    /// Adds the bytes of one piece to the running count, or copies them into the buffer.
    /// </summary>
    /// <param name="bytes">The bytes of the piece.</param>
    /// <param name="destination">The buffer of the write pass.</param>
    /// <param name="at">The running byte count, or the write position.</param>
    /// <param name="measure"><see langword="true"/> to count only; <see langword="false"/> to write.</param>
    private static void Emit(ReadOnlySpan<byte> bytes, Span<byte> destination, ref int at, bool measure)
    {
        if (measure)
        {
            at += bytes.Length;
            return;
        }

        bytes.CopyTo(destination[at..]);
        at += bytes.Length;
    }

    /// <summary>
    /// Adds the bytes of one number to the running count, or copies them into the buffer. The invariant format
    /// gives the shortest text that reads back as the same number, so the method trims no digit of its own. The
    /// two passes format the number the same way, so the counts agree.
    /// </summary>
    /// <param name="value">The number to write.</param>
    /// <param name="destination">The buffer of the write pass.</param>
    /// <param name="at">The running byte count, or the write position.</param>
    /// <param name="measure"><see langword="true"/> to count only; <see langword="false"/> to write.</param>
    private static void EmitNumber(float value, Span<byte> destination, ref int at, bool measure)
    {
        Span<byte> scratch = stackalloc byte[MaxNumberBytes];
        _ = value.TryFormat(scratch, out int written, default, CultureInfo.InvariantCulture);
        Emit(scratch[..written], destination, ref at, measure);
    }

    /// <summary>
    /// Reads one number of a state text. The method rejects a NUL byte, white space, and a value that is not
    /// finite, so a damaged value makes a bad line instead of a wrong window.
    /// </summary>
    /// <param name="value">The bytes after the equals sign of one field.</param>
    /// <param name="number">When this method returns <see langword="true"/>, the value of the field.</param>
    /// <returns><see langword="true"/> when the bytes name one finite number. Else <see langword="false"/>.</returns>
    private static bool TryReadNumber(ReadOnlySpan<byte> value, out float number)
    {
        const NumberStyles Style =
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;
        number = 0f;
        return !value.Contains((byte)0)
            && float.TryParse(value, Style, CultureInfo.InvariantCulture, out number)
            && float.IsFinite(number);
    }

    /// <summary>
    /// Reads the first line of a text and gives the version number. The method is <see langword="true"/> only for
    /// the <see cref="StateVersion"/> that this reader accepts.
    /// </summary>
    /// <param name="line">The first non-empty line of a text.</param>
    /// <param name="version">
    /// The number after <c>version=</c>, or 0 when the line holds no readable number, also a value with a NUL byte.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when <paramref name="line"/> is <c>version=1</c>. Else <see langword="false"/>, and
    /// <paramref name="version"/> names the number that the read found, or 0.
    /// </returns>
    private static bool TryReadStateVersion(ReadOnlySpan<byte> line, out int version)
    {
        version = 0;
        if (!line.StartsWith(VersionField))
        {
            return false;
        }

        ReadOnlySpan<byte> value = line[VersionField.Length..];
        if (!value.Contains((byte)0)
            && int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int read))
        {
            version = read;
        }

        return version == StateVersion;
    }

    /// <summary>
    /// Reads one window line into a <see cref="WindowLine"/> and gives the index of register. The method walks the
    /// fields, as <c>UiActionMap.TryReadLine</c> does, and throws nothing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// One walk splits the line on each semicolon, and one split on the first equals sign makes each field. A field
    /// spans its name and its equals sign, so a prefix test names the field and the rest is its value. The read
    /// rejects a repeated field name, an unknown field name, and a line that misses one of the three required
    /// fields: <c>window</c>, <c>x</c>, and <c>y</c>.
    /// </para>
    /// <para>
    /// The value check comes before the meaning: <c>open=2</c> makes a bad line, and <c>width=0</c> makes a bad
    /// line. <see cref="TryReadNumber"/> holds the number rules: it rejects white space, a NUL byte, <c>NaN</c>,
    /// and <c>Infinity</c>, and a large exponent overflows to an infinite value, which its finite check also
    /// rejects. A size field needs a value above 0 on top of the helper.
    /// </para>
    /// </remarks>
    /// <param name="line">One window line.</param>
    /// <param name="index">When this method returns <see langword="true"/>, the index of register of the window.</param>
    /// <param name="read">When this method returns <see langword="true"/>, the fields of the line.</param>
    /// <returns><see langword="true"/> when the line is a good window line. Else <see langword="false"/>.</returns>
    private bool TryReadStateLine(ReadOnlySpan<byte> line, out int index, out WindowLine read)
    {
        index = -1;
        read = default;
        const int WindowBit = 1 << 0;
        const int XBit = 1 << 1;
        const int YBit = 1 << 2;
        const int WidthBit = 1 << 3;
        const int HeightBit = 1 << 4;
        const int OpenBit = 1 << 5;
        const int RequiredBits = WindowBit | XBit | YBit;

        int seen = 0;
        int window = -1;
        float x = 0f;
        float y = 0f;
        float width = 0f;
        float height = 0f;
        bool? open = null;

        ReadOnlySpan<byte> rest = line;
        while (true)
        {
            int cut = rest.IndexOf((byte)';');
            ReadOnlySpan<byte> field = cut < 0 ? rest : rest[..cut];
            int bit;
            if (field.StartsWith(WindowField))
            {
                bit = WindowBit;
                window = IndexOf(field[WindowField.Length..]);
                if (window < 0)
                {
                    return false;
                }
            }
            else if (field.StartsWith(XField))
            {
                bit = XBit;
                if (!TryReadNumber(field[XField.Length..], out x))
                {
                    return false;
                }
            }
            else if (field.StartsWith(YField))
            {
                bit = YBit;
                if (!TryReadNumber(field[YField.Length..], out y))
                {
                    return false;
                }
            }
            else if (field.StartsWith(WidthField))
            {
                bit = WidthBit;
                if (!TryReadNumber(field[WidthField.Length..], out width) || width <= 0f)
                {
                    return false;
                }
            }
            else if (field.StartsWith(HeightField))
            {
                bit = HeightBit;
                if (!TryReadNumber(field[HeightField.Length..], out height) || height <= 0f)
                {
                    return false;
                }
            }
            else if (field.StartsWith(OpenField))
            {
                bit = OpenBit;
                ReadOnlySpan<byte> value = field[OpenField.Length..];
                if (value.SequenceEqual(OpenTrue))
                {
                    open = true;
                }
                else if (value.SequenceEqual(OpenFalse))
                {
                    open = false;
                }
                else
                {
                    return false;
                }
            }
            else
            {
                return false;
            }

            if ((seen & bit) != 0)
            {
                return false;
            }

            seen |= bit;
            if (cut < 0)
            {
                break;
            }

            rest = rest[(cut + 1)..];
        }

        if ((seen & RequiredBits) != RequiredBits)
        {
            return false;
        }

        index = window;
        read = new WindowLine
        {
            IsSet = true,
            Position = new float2(x, y),
            Size = new float2(width, height),
            Open = open,
        };
        return true;
    }

    /// <summary>Finds the index of register of a window name.</summary>
    /// <param name="name">The UTF-8 name bytes of a line.</param>
    /// <returns>The index of register, or -1 when no registered window holds the name.</returns>
    private int IndexOf(ReadOnlySpan<byte> name)
    {
        for (int i = 0; i < _count; i++)
        {
            if (_entries[i].Definition.Name.SequenceEqual(name))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Writes the place and the size of one good line into the element of a window. The read applies the method to
    /// every named window before it changes any open state.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A size component of 0 in the line means that the line omits the field, so the axis takes the default size
    /// of the definition (A3). The setter of <see cref="WindowChrome.Size"/> clears the inline value of an axis
    /// that receives 0, so a definition with no default size ends with no set size on that axis.
    /// </para>
    /// <para>
    /// The method clamps nothing. The layout applies the minimum size and the title bar rule at each update (A1).
    /// </para>
    /// <para>
    /// The resizable rule (Q7): a window whose definition has <c>Resizable</c> false keeps its size. The method
    /// still sets its position.
    /// </para>
    /// </remarks>
    /// <param name="entry">The entry of the window.</param>
    /// <param name="line">The good line, with the index of register of the entry.</param>
    private static void ApplyPlacement(WindowEntry entry, in WindowLine line)
    {
        entry.Chrome.Position = line.Position;

        if (!entry.Definition.Resizable)
        {
            return;
        }

        float2 size = entry.Definition.DefaultSize ?? default;
        if (line.Size.X > 0f)
        {
            size.X = line.Size.X;
        }

        if (line.Size.Y > 0f)
        {
            size.Y = line.Size.Y;
        }

        entry.Chrome.Size = size;
    }
}
