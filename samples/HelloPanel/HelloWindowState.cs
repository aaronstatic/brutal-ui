using System;
using System.IO;
using BrutalUi.Framework;

namespace HelloPanel;

/// <summary>Loads and saves the places of the windows.</summary>
/// <remarks>
/// <para>
/// The sample loads the file at the start of a run with no frame limit and saves it at the end of such a run
/// (A2, A3). A run with a frame limit reads no file and writes none, so its start places are always the defaults.
/// </para>
/// <para>
/// A missing file gives the default places and no line. A damaged file applies its good lines, and each other
/// window keeps its default. The read throws no exception for a damaged line. A file that the sample cannot read
/// or write prints one line to standard error and does not change the exit code.
/// </para>
/// </remarks>
internal static class HelloWindowState
{
    // A real game writes to its user data folder, because the program folder can be read-only.
    private static readonly string s_path = Path.Combine(AppContext.BaseDirectory, "HelloWindows.txt");

    /// <summary>
    /// Reads the state file and applies it to the windows. When no file exists, the method returns with no line.
    /// </summary>
    /// <param name="windows">The manager that holds the registered windows.</param>
    /// <param name="errors">The writer for a file fault. The sample passes <see cref="Console.Error"/>.</param>
    internal static void Load(WindowManager windows, TextWriter errors)
    {
        if (!File.Exists(s_path))
        {
            return;
        }

        try
        {
            windows.ReadState(File.ReadAllBytes(s_path));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            errors.WriteLine($"HelloPanel: the window state did not load: {e.Message}");
        }
    }

    /// <summary>
    /// Writes the state file when a window changed since the last register, write, or read. When no window
    /// changed, the method returns with no write.
    /// </summary>
    /// <param name="windows">The manager that holds the registered windows.</param>
    /// <param name="errors">The writer for a file fault. The sample passes <see cref="Console.Error"/>.</param>
    internal static void Save(WindowManager windows, TextWriter errors)
    {
        if (!windows.HasStateChanged)
        {
            return;
        }

        try
        {
            // An empty span writes nothing and gives the needed count.
            byte[] text = new byte[windows.WriteState(default)];
            windows.WriteState(text);
            File.WriteAllBytes(s_path, text);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            errors.WriteLine($"HelloPanel: the window state did not save: {e.Message}");
        }
    }
}
