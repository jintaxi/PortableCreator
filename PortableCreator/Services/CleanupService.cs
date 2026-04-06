using System;
using System.IO;

namespace PortableCreator.Services;

/// <summary>
/// Service for handling file cleanup operations.
/// </summary>
public static class CleanupService
{
    /// <summary>
    /// Deletes a file if it exists.
    /// </summary>
    /// <param name="filePath">The file path to delete.</param>
    /// <returns>True if the file was deleted, false otherwise.</returns>
    public static bool DeleteFileIfExists(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                return true;
            }
            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Deletes multiple files if they exist.
    /// </summary>
    /// <param name="filePaths">Array of file paths to delete.</param>
    public static void DeleteFilesIfExists(params string[] filePaths)
    {
        foreach (var filePath in filePaths)
        {
            DeleteFileIfExists(filePath);
        }
    }

    /// <summary>
    /// Cleans up compilation artifacts after build.
    /// </summary>
    /// <param name="appPath">The application base directory.</param>
    /// <param name="iconPath">Optional icon file path to delete.</param>
    public static void CleanupAfterCompilation(string appPath, string? iconPath = null)
    {
        var filesToDelete = new[]
        {
            iconPath,
            Path.Combine(appPath, "log.txt"),
            Path.Combine(appPath, "System.Management.Automation.dll"),
            "StringResource.resx",
            Path.Combine(appPath, "customicon.ico")
        };

        DeleteFilesIfExists(filesToDelete);
    }

    /// <summary>
    /// Cleans up custom icon file on form closing.
    /// </summary>
    /// <param name="appPath">The application base directory.</param>
    public static void CleanupOnExit(string appPath)
    {
        var customIconPath = Path.Combine(appPath, "customicon.ico");
        DeleteFileIfExists(customIconPath);
    }
}
