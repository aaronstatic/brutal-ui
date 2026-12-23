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
/// The skip rule: <see cref="Load"/> stores whether the exit save is safe, and <see cref="Save"/> reads that
/// store. After a read fault, or after a file that names a version this build does not know, the run loaded no
/// state, so the save writes nothing and the file keeps its bytes. A damaged text with no readable version is no
/// state either, so a save may still replace it.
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
    /// Whether the exit save may write. <see cref="Load"/> stores the result of the load, and <see cref="Save"/>
    /// reads this field. A run that loads no file keeps the default <see langword="true"/>.
    /// </summary>
    private static bool s_saveSafe = true;

    /// <summary>
    /// Reads the state file, applies it to the windows, and stores whether the exit save is safe. When no file
    /// exists, the method returns <see langword="true"/> with no line.
    /// </summary>
    /// <remarks>
    /// The version rule: a read of the version this build knows, or of a text with no readable version, is safe.
    /// The known version loads the state, and a damaged text is no state, so a save may replace it. A read of an
    /// unknown version stores no compare state, so it is not safe.
    /// </remarks>
    /// <param name="windows">The manager that holds the registered windows.</param>
    /// <param name="errors">The writer for a file fault. The sample passes <see cref="Console.Error"/>.</param>
    /// <returns>
    /// <see langword="true"/> when this run loaded the file or found no file to load; <see langword="false"/>
    /// after a read fault or after a version this build does not know. <see cref="Save"/> then writes nothing.
    /// </returns>
    internal static bool Load(WindowManager windows, TextWriter errors)
    {
        if (!File.Exists(s_path))
        {
            s_saveSafe = true;
            return true;
        }

        try
        {
            // Version 1 is the version this build writes, and version 0 names a text with no readable version.
            s_saveSafe = windows.ReadState(File.ReadAllBytes(s_path)).Version is 0 or 1;
            return s_saveSafe;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            errors.WriteLine($"HelloPanel: the window state did not load: {e.Message}");
            s_saveSafe = false;
            return false;
        }
    }

    /// <summary>
    /// Writes the state file when the load said that a save is safe and when a window changed since the last
    /// register, write, or read. The method returns with no write when the load was unsafe or no window changed.
    /// </summary>
    /// <param name="windows">The manager that holds the registered windows.</param>
    /// <param name="errors">The writer for a file fault. The sample passes <see cref="Console.Error"/>.</param>
    internal static void Save(WindowManager windows, TextWriter errors)
    {
        if (!s_saveSafe || !windows.HasStateChanged)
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
