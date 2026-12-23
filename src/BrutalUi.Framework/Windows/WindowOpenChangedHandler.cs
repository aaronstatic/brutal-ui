using System;

namespace BrutalUi.Framework;

/// <summary>
/// The handler of the <see cref="WindowManager.OpenChanged"/> report: a window opened or closed.
/// </summary>
/// <remarks>
/// <para>
/// The manager calls the handler after it changes the state and the tree of the window. The handler can call
/// <see cref="WindowManager.Open(ReadOnlySpan{byte})"/>, <see cref="WindowManager.Close(ReadOnlySpan{byte})"/>, and
/// <see cref="WindowManager.Toggle(ReadOnlySpan{byte})"/> for every window, also for the reported one. The inner call
/// finishes, with its own report, before the outer call returns.
/// </para>
/// <para>
/// An exception of the handler leaves the manager call with no wrap, and the new state stays. The name is valid
/// during the call only. Copy it to keep it.
/// </para>
/// </remarks>
/// <param name="windows">The manager that reports the change.</param>
/// <param name="name">The UTF-8 name of the window. It is valid during the call only.</param>
/// <param name="isOpen"><see langword="true"/> when the window is now open, and <see langword="false"/> when the
/// window is now closed.</param>
public delegate void WindowOpenChangedHandler(WindowManager windows, ReadOnlySpan<byte> name, bool isOpen);
