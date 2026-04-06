using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace PortableCreator.Services;

/// <summary>
/// Service for exporting Windows drivers using native pnputil utility.
/// </summary>
public static class DriverExportService
{
    private const string Win10TweakerHtmPattern1 = "<html><head><meta";
    private const string Win10TweakerHtmPattern2 = "<br></div><br><br><br></body></html>";

    /// <summary>
    /// Validates if a folder contains valid Win 10 Tweaker driver export files.
    /// </summary>
    /// <param name="folderPath">The folder path to validate.</param>
    /// <returns>A tuple containing validation result and list of found files.</returns>
    public static (bool IsValid, List<string> FoundFiles) ValidateDriverFolder(string folderPath)
    {
        var allFiles = Directory.GetFiles(folderPath).ToList();
        var foundFiles = new List<string>();

        foreach (var file in allFiles)
        {
            var fileName = Path.GetFileName(file);
            
            if (IsDriverExportFile(fileName))
            {
                if (fileName.EndsWith(".reg", StringComparison.OrdinalIgnoreCase))
                {
                    foundFiles.Add(file);
                }
                else if (fileName.EndsWith(".htm", StringComparison.OrdinalIgnoreCase))
                {
                    var content = File.ReadAllText(file);
                    if (content.StartsWith(Win10TweakerHtmPattern1) || content.EndsWith(Win10TweakerHtmPattern2))
                    {
                        foundFiles.Add(file);
                    }
                }
            }
        }

        return (foundFiles.Count == 2, foundFiles);
    }

    /// <summary>
    /// Checks if a file name matches known driver export file patterns.
    /// </summary>
    /// <param name="fileName">The file name to check.</param>
    /// <returns>True if the file is a driver export file, false otherwise.</returns>
    private static bool IsDriverExportFile(string fileName)
    {
        return fileName.EndsWith("Список установленных программ.htm") ||
               fileName.EndsWith("Installed programs.htm") ||
               fileName.EndsWith("Liste der installierten Programme.htm") ||
               fileName.EndsWith("Список встановлених програм.htm") ||
               fileName.EndsWith("Custom Windows Settings.reg");
    }

    /// <summary>
    /// Exports all third-party drivers to the specified output directory using pnputil.
    /// </summary>
    /// <param name="outputPath">The output directory path.</param>
    /// <returns>True if successful, false otherwise.</returns>
    public static bool ExportDrivers(string outputPath)
    {
        try
        {
            if (!Directory.Exists(outputPath))
            {
                Directory.CreateDirectory(outputPath);
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = "pnputil.exe",
                Arguments = $"/export-driver * \"{outputPath}\"",
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                Verb = "runas" // Request elevation if needed
            };

            using (var process = Process.Start(startInfo))
            {
                process?.WaitForExit();
                return process?.ExitCode == 0;
            }
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Cleans up original directories after driver export.
    /// </summary>
    /// <param name="sourcePath">The original source path.</param>
    /// <param name="destPath">The destination path where drivers were exported.</param>
    public static void CleanupOriginalDirectories(string sourcePath, string destPath)
    {
        var subDirectories = Directory.GetDirectories(sourcePath);
        
        foreach (var dir in subDirectories)
        {
            var newPath = dir.Replace(sourcePath, destPath);
            if (Directory.Exists(newPath))
            {
                Directory.Delete(newPath, recursive: true);
            }
        }
    }

    /// <summary>
    /// Performs complete driver export operation.
    /// </summary>
    /// <param name="sourceFolderPath">The source folder path with Win 10 Tweaker export.</param>
    /// <param name="desktopPath">The user's desktop path for output.</param>
    /// <returns>True if successful, false otherwise.</returns>
    public static bool PerformDriverExport(string sourceFolderPath, string desktopPath)
    {
        var (isValid, _) = ValidateDriverFolder(sourceFolderPath);
        
        if (!isValid)
        {
            return false;
        }

        var driversOutputPath = Path.Combine(desktopPath, "Drivers for portable");
        
        if (!ExportDrivers(driversOutputPath))
        {
            return false;
        }

        CleanupOriginalDirectories(sourceFolderPath, driversOutputPath);
        return true;
    }
}
