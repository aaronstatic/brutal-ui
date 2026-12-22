using System;

namespace BrutalUi.Core;

/// <summary>
/// The edges that one resize grip of a <see cref="WindowChrome"/> drags. The value names the rect row of the grip
/// and the axes that a drag changes.
/// </summary>
/// <remarks>
/// An edge value gives the band grip for that edge. A pair of one horizontal and one vertical value gives the
/// corner grip for that corner, for example <see cref="Right"/> with <see cref="Bottom"/>.
/// </remarks>
[Flags]
internal enum WindowEdges
{
    /// <summary>No edge. No grip holds this value.</summary>
    None = 0,

    /// <summary>The left edge.</summary>
    Left = 1,

    /// <summary>The top edge.</summary>
    Top = 2,

    /// <summary>The right edge.</summary>
    Right = 4,

    /// <summary>The bottom edge.</summary>
    Bottom = 8,
}
