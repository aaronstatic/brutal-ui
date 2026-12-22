using System;
using Brutal.Localization;
using Brutal.Numerics;

namespace BrutalUi.Core;

/// <summary>
/// A composite window element: a title bar with a title and a close button, and a content area. A press and a move on
/// the title bar move the window.
/// </summary>
/// <remarks>
/// <para>
/// The parts: the constructor builds a fixed tree. The title bar (a <see cref="WindowTitleBar"/>) is child 0 and the
/// content area is child 1. The bar holds the title <see cref="Label"/> at index 0 and the close <see cref="Button"/>
/// at index 1. The parts carry the classes <c>window-title-bar</c>, <c>window-title</c>, <c>window-close</c>, and
/// <c>window-content</c>, so a sheet reaches each part. The title and the content area get <c>flex-grow: 1</c> from
/// the sheet, so the title fills the bar and the content fills the window.
/// </para>
/// <para>
/// The game adds no child to the window, the title bar, or the content area directly. Write <see cref="Content"/> to
/// place one root in the content area. A pickable child in the title bar takes the press, so it stops the drag.
/// </para>
/// <para>
/// The inline values: the constructor sets <see cref="PositionType.Absolute"/> with the inline <c>Left</c>, <c>Top</c>,
/// <see cref="Length.Auto"/> <c>Right</c>, and <see cref="Length.Auto"/> <c>Bottom</c>, plus
/// <see cref="FlexDirection.Column"/>. The two <c>Auto</c> values matter: without them, a sheet rule such as
/// <c>right: 0</c> makes the engine compute the width from <c>Left</c> and <c>Right</c>, so a drag then resizes the
/// window instead of moving it.
/// </para>
/// <para>
/// The drag: a left press on the title bar and a pointer move move the window, as long as no other button is down. The
/// window sets no minimum place on a drag in this plan step. <see cref="WindowTitleBar"/> holds the drag rule. A
/// <see cref="PseudoStates.Disabled"/> title bar takes no press and captures no move, so it stops the drag.
/// </para>
/// <para>
/// The close button: a click on it runs nothing yet. The <c>CloseRequested</c> slot arrives in a later step.
/// </para>
/// <para>
/// The window takes no focus and no key. It is not a root: the game adds it to a layer or to another element.
/// </para>
/// </remarks>
public sealed class WindowChrome : Element
{
    /// <summary>The type id of each window.</summary>
    private static readonly ElementTypeId s_typeId = ElementType.Intern("WindowChrome");

    /// <summary>The class of the title bar part.</summary>
    private static readonly ClassId s_classTitleBar = ClassName.Intern("window-title-bar");

    /// <summary>The class of the title part.</summary>
    private static readonly ClassId s_classTitle = ClassName.Intern("window-title");

    /// <summary>The class of the close button part.</summary>
    private static readonly ClassId s_classClose = ClassName.Intern("window-close");

    /// <summary>The class of the content area part.</summary>
    private static readonly ClassId s_classContent = ClassName.Intern("window-content");

    /// <summary>The default text of the close button.</summary>
    private const string CloseText = "X";

    /// <summary>The title bar part, and the drag area of the window.</summary>
    private readonly WindowTitleBar _titleBar;

    /// <summary>The title label part.</summary>
    private readonly Label _titleLabel;

    /// <summary>The close button part.</summary>
    private readonly Button _closeButton;

    /// <summary>The content area part. It holds at most one child.</summary>
    private readonly Element _contentArea;

    /// <summary>Creates a window with its four parts.</summary>
    /// <remarks>
    /// The constructor checks the two titles of the create-info first, so the message names the create-info before any
    /// part exists. It then writes the inline values of the window, builds the parts with their classes, and joins the
    /// tree: the bar at index 0 with the title and the close button, and the content area at index 1.
    /// </remarks>
    /// <param name="info">The create-info.</param>
    /// <exception cref="ArgumentException"><see cref="CreateInfo.Title"/> and <see cref="CreateInfo.LocalizedTitle"/> are both set.</exception>
    public WindowChrome(in CreateInfo info)
    {
        if (info.Title is not null && info.LocalizedTitle is not null)
        {
            throw new ArgumentException(
                "Set Title or LocalizedTitle of the WindowChrome.CreateInfo, not both.",
                nameof(info));
        }

        Inline.Position = PositionType.Absolute;
        Position = info.Position;
        Inline.Right = Length.Auto;
        Inline.Bottom = Length.Auto;
        Inline.FlexDirection = FlexDirection.Column;

        _titleBar = new WindowTitleBar(this);
        _titleBar.Classes.Add(s_classTitleBar);
        _titleBar.Inline.FlexDirection = FlexDirection.Row;

        _titleLabel = new Label(new Label.CreateInfo { Text = info.Title, LocalizedText = info.LocalizedTitle });
        _titleLabel.Classes.Add(s_classTitle);
        _titleLabel.IsPickable = false;

        _closeButton = new Button(new Button.CreateInfo { Text = CloseText });
        _closeButton.Classes.Add(s_classClose);

        _contentArea = new Element();
        _contentArea.Classes.Add(s_classContent);

        _titleBar.Children.Add(_titleLabel);
        _titleBar.Children.Add(_closeButton);
        Children.Add(_titleBar);
        Children.Add(_contentArea);
    }

    /// <summary>Gets the type id of the window: <c>WindowChrome</c>.</summary>
    public override ElementTypeId TypeId => s_typeId;

    /// <summary>Gets the title bar: the drag area of the window.</summary>
    /// <remarks>
    /// The bar holds the title and the close button. The game adds no child to it. Set
    /// <see cref="PseudoStates.Disabled"/> on the bar, or clear it with a sheet, to stop the drag.
    /// </remarks>
    public Element TitleBar => _titleBar;

    /// <summary>Gets the close button. Its default text is <c>X</c>.</summary>
    /// <remarks>
    /// A click on the button runs no action yet. A later step adds the <c>CloseRequested</c> slot. Do not add a child
    /// to the button.
    /// </remarks>
    public Button CloseButton => _closeButton;

    /// <summary>Gets or sets the content root, or <see langword="null"/> when the window shows no content.</summary>
    /// <remarks>
    /// <para>
    /// The get reads the first child of the content area. A set to the same reference returns with no change. A set
    /// else adds the new root first and removes the old root last, so a root that cannot join throws from
    /// <see cref="ElementList.Add(Element)"/> and changes nothing. A set of <see langword="null"/> removes the old
    /// root.
    /// </para>
    /// <para>
    /// The new root leaves its old parent first, as each add does. The game adds no other child to the window, the
    /// title bar, or the content area.
    /// </para>
    /// </remarks>
    public Element? Content
    {
        get
        {
            ElementList children = _contentArea.Children;
            return children.Count == 0 ? null : children[0];
        }

        set
        {
            Element? old = Content;
            if (ReferenceEquals(old, value))
            {
                return;
            }

            if (value is not null)
            {
                _contentArea.Children.Add(value);
            }

            if (old is not null)
            {
                _contentArea.Children.Remove(old);
            }
        }
    }

    /// <summary>Gets or sets the set position of the window in pixels, from the leading border of the parent.</summary>
    /// <remarks>
    /// <para>
    /// The property reads and writes the pixel values of the inline <c>Left</c> and <c>Top</c>. The element holds no
    /// second copy. A set component that is not finite gives 0. An inline <c>Left</c> or <c>Top</c> with another unit
    /// reads as 0, so the game writes this property and never the two inline members. A set calls nothing.
    /// </para>
    /// <para>
    /// The layout shows the window at this place, plus the leading margin of the window inside the leading border of
    /// the parent. A later step clamps the shown place so the title bar stays reachable.
    /// </para>
    /// </remarks>
    public float2 Position
    {
        get => new(PixelValue(Inline.Left), PixelValue(Inline.Top));

        set
        {
            Inline.Left = Length.Px(FiniteOrZero(value.X));
            Inline.Top = Length.Px(FiniteOrZero(value.Y));
        }
    }

    /// <summary>Gets the owned UTF-8 text of the title.</summary>
    /// <remarks>The span is valid until the next change of the title text.</remarks>
    public ReadOnlySpan<byte> Title => _titleLabel.Text;

    /// <summary>
    /// Gets the localizable title, or <see langword="null"/> when the title comes from a string.
    /// </summary>
    public LString? LocalizedTitle => _titleLabel.LocalizedText;

    /// <summary>Gets the title label part, for the tests.</summary>
    internal Label TitleLabel => _titleLabel;

    /// <summary>Gets the content area part, for the tests.</summary>
    internal Element ContentArea => _contentArea;

    /// <summary>Gives the position that the layout shows (Decision 2).</summary>
    /// <remarks>
    /// A later step clamps the stored range here, in the manner of <c>ScrollView.AppliedOffset</c>. In this step the
    /// applied place equals <see cref="Position"/>. The drag and the layout hook read this one source.
    /// </remarks>
    /// <returns>The applied position in pixels.</returns>
    internal float2 AppliedPosition()
    {
        return Position;
    }

    /// <summary>Writes a dragged position into <see cref="Position"/>. A value that is not finite gives nothing.</summary>
    /// <remarks>
    /// A later step clamps the value with the stored range, writes only a new value, and then runs <c>Moved</c>. In
    /// this step the method writes the value into <see cref="Position"/>, and the inline write marks
    /// <see cref="DirtyFlags.Style"/>.
    /// </remarks>
    /// <param name="value">The new position in pixels.</param>
    internal void DragTo(float2 value)
    {
        if (!float.IsFinite(value.X) || !float.IsFinite(value.Y))
        {
            return;
        }

        Position = value;
    }

    /// <summary>Gives the pixel value of a length, or 0 for another unit or a value that is not finite.</summary>
    /// <param name="length">The inline length.</param>
    /// <returns>The pixel value.</returns>
    private static float PixelValue(Length length)
    {
        return length.Unit == LengthUnit.Pixel && float.IsFinite(length.Value) ? length.Value : 0f;
    }

    /// <summary>Gives the value, or 0 when the value is not finite.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The finite value, or 0.</returns>
    private static float FiniteOrZero(float value)
    {
        return float.IsFinite(value) ? value : 0f;
    }

    /// <summary>The create-info of a <see cref="WindowChrome"/>.</summary>
    /// <remarks>The create-info has no required member: each member has a safe default.</remarks>
    public struct CreateInfo
    {
        /// <summary>The title text. The window encodes it to UTF-8 one time. <see langword="null"/> gives an empty title.</summary>
        /// <remarks>Set <see cref="Title"/> or <see cref="LocalizedTitle"/>, not both.</remarks>
        public string? Title;

        /// <summary>
        /// The localizable title. The window encodes <see cref="LString.Localized"/> to UTF-8 one time.
        /// <see langword="null"/> gives no localizable title.
        /// </summary>
        /// <remarks>
        /// Set <see cref="Title"/> or <see cref="LocalizedTitle"/>, not both. Call
        /// <see cref="UiContext.RefreshLocalizedText"/> after a locale change.
        /// </remarks>
        public LString? LocalizedTitle;

        /// <summary>The start position in pixels. The default is (0, 0).</summary>
        public float2 Position;
    }
}
