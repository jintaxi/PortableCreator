using System;
using System.IO;

namespace PortableCreator.Services;

/// <summary>
/// Service for processing and validating EXE file paths.
/// </summary>
public static class ExePathProcessor
{
    /// <summary>
    /// Processes and validates the EXE file path.
    /// </summary>
    /// <param name="exePath">The EXE file path to process.</param>
    /// <param name="appPath">The application base directory.</param>
    /// <returns>The processed and validated EXE file path.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the EXE file is not found.</exception>
    public static string ProcessExePath(string exePath, string appPath)
    {
        var cleanedPath = exePath.Replace("\"", "");
        
        if (!cleanedPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            cleanedPath += ".exe";
        }

        string fullPathToCheck;
        
        if (exePath.Contains("\\Program Files\\"))
        {
            fullPathToCheck = cleanedPath.Replace(Path.Combine(appPath, "Data\\Program Files"), "C:\\Program Files");
        }
        else if (exePath.Contains("\\Program Files (x86)\\"))
        {
            fullPathToCheck = cleanedPath.Replace(Path.Combine(appPath, "Data\\Program Files (x86)"), "C:\\Program Files (x86)");
        }
        else
        {
            fullPathToCheck = cleanedPath.Replace(appPath, "");
            if (!Path.IsPathRooted(fullPathToCheck))
            {
                fullPathToCheck = Path.Combine(appPath, fullPathToCheck);
            }
        }

        if (!File.Exists(fullPathToCheck) && !File.Exists(exePath.Replace("\"", "")))
        {
            throw new InvalidOperationException($".exe file not found at specified path: \"{fullPathToCheck}\"");
        }

        return cleanedPath;
    }

    /// <summary>
    /// Resolves the full path based on the application path and relative path.
    /// </summary>
    /// <param name="exePath">The EXE path from input.</param>
    /// <param name="appPath">The application base directory.</param>
    /// <returns>The resolved full path.</returns>
    public static string ResolveFullPath(string exePath, string appPath)
    {
        var cleanedPath = exePath.Replace("\"", "");
        
        if (exePath.Contains("\\Program Files\\"))
        {
            return cleanedPath.Replace(Path.Combine(appPath, "Data\\Program Files"), "C:\\Program Files");
        }
        
        if (exePath.Contains("\\Program Files (x86)\\"))
        {
            return cleanedPath.Replace(Path.Combine(appPath, "Data\\Program Files (x86)"), "C:\\Program Files (x86)");
        }
        
        var relativePath = cleanedPath.Replace(appPath, "").TrimStart('\\');
        return Path.IsPathRooted(relativePath) ? relativePath : Path.Combine(appPath, relativePath);
    }
}
