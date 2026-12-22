using System.Text;
using BrutalUi.Core;
using Xunit;

namespace BrutalUi.Framework.Tests;

/// <summary>
/// The shared helpers of the window state test classes: a state write to a string, and the add of one window with
/// a custom definition.
/// </summary>
internal static class WindowStateHelper
{
    /// <summary>
    /// Writes the state of a manager to a fresh buffer: one measure with an empty span, then one write. The
    /// method asserts that both counts agree, because one line writer gives them.
    /// </summary>
    /// <param name="windows">The window manager.</param>
    /// <returns>The state text as a string.</returns>
    internal static string Write(WindowManager windows)
    {
        int needed = windows.WriteState([]);
        byte[] buffer = new byte[needed];
        int written = windows.WriteState(buffer);
        Assert.Equal(needed, written);
        return Encoding.UTF8.GetString(buffer);
    }

    /// <summary>
    /// Registers a content panel with the panel name of <paramref name="info"/> and the slot <c>none</c>,
    /// registers the window, sets the inline height of its title bar to 24, and gives the chrome.
    /// </summary>
    /// <param name="scene">The scene that holds the managers.</param>
    /// <param name="info">The create-info of the window. The method reads the name and the panel name from it.</param>
    /// <returns>The <see cref="WindowChrome"/> of the new window.</returns>
    internal static WindowChrome AddWindow(WindowScene scene, in WindowDefinition.CreateInfo info)
    {
        ContentFactory factory = new();
        scene.Ui.Register(new PanelDefinition(info.Panel, "none"u8, factory.Create));
        scene.Windows.Register(new WindowDefinition(info));
        WindowChrome chrome = scene.Windows.GetChrome(info.Name);
        chrome.TitleBar.Inline.Height = 24;
        return chrome;
    }
}
