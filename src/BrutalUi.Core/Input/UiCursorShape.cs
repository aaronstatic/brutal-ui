namespace BrutalUi.Core;

/// <summary>
/// The cursor shape that the UI wants for the pointer. <see cref="UiContext.CursorShape"/> gives one value, and
/// <c>GlfwUiInput.ApplyCursor</c> of <c>BrutalUi.Glfw</c> sets it on the window.
/// </summary>
/// <remarks>
/// <para>
/// The set holds the resize shapes of the window grips only (A7). A widget cannot request a shape in this feature.
/// A later feature can add shapes, such as the text cursor of <c>TextField</c>, with new values at the end.
/// </para>
/// <para>
/// The value is a live read. It stores nothing, and a read allocates nothing. A game that reads it outside
/// <c>UiContext.Update(float)</c> gets the state of the last pointer event.
/// </para>
/// </remarks>
public enum UiCursorShape : byte
{
    /// <summary>No shape is wanted. The OS window shows its default arrow.</summary>
    Default = 0,

    /// <summary>A horizontal resize arrow. The left edge and the right edge of a window want it.</summary>
    ResizeEw,

    /// <summary>A vertical resize arrow. The top edge and the bottom edge of a window want it.</summary>
    ResizeNs,

    /// <summary>A diagonal resize arrow from the top-left to the bottom-right. The top-left corner and the bottom-right corner want it.</summary>
    ResizeNwse,

    /// <summary>A diagonal resize arrow from the top-right to the bottom-left. The top-right corner and the bottom-left corner want it.</summary>
    ResizeNesw,
}
