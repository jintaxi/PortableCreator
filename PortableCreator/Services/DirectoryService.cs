using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PortableCreator.Services;

/// <summary>
/// Service for managing application directories and files.
/// </summary>
public static class DirectoryService
{
    /// <summary>
    /// Creates a list of standard directories for the portable application.
    /// </summary>
    /// <param name="appPath">The application base directory.</param>
    /// <returns>A list of directory paths to create.</returns>
    public static IEnumerable<string> GetStandardDirectories(string appPath)
    {
        return new List<string>
        {
            Path.Combine(appPath, "App"),
            Path.Combine(appPath, "Data\\AppData\\Local"),
            Path.Combine(appPath, "Data\\AppData\\LocalLow"),
            Path.Combine(appPath, "Data\\AppData\\Roaming"),
            Path.Combine(appPath, "Data\\ProgramData"),
            Path.Combine(appPath, "Data\\Program Files"),
            Path.Combine(appPath, "Data\\Program Files (x86)"),
            Path.Combine(appPath, "Data\\Program Files (x86)\\Common Files"),
            Path.Combine(appPath, "Data\\Program Files\\Common Files"),
            Path.Combine(appPath, "Data\\Пользователи\\Видео"),
            Path.Combine(appPath, "Data\\Пользователи\\Документы"),
            Path.Combine(appPath, "Data\\Пользователи\\Общие\\\\Документы"),
            Path.Combine(appPath, "Data\\Пользователи\\Загрузки"),
            Path.Combine(appPath, "Data\\Пользователи\\Изображения"),
            Path.Combine(appPath, "Data\\Пользователи\\Музыка"),
            Path.Combine(appPath, "Data\\Пользователи\\Рабочий стол"),
            Path.Combine(appPath, "Data\\Реестр"),
            Path.Combine(appPath, "Data\\Драйвер")
        };
    }

    /// <summary>
    /// Creates a list of standard files for the portable application.
    /// </summary>
    /// <param name="appPath">The application base directory.</param>
    /// <returns>A list of file paths to create.</returns>
    public static IEnumerable<string> GetStandardFiles(string appPath)
    {
        return new List<string>
        {
            Path.Combine(appPath, "Data\\Закрыть.txt"),
            Path.Combine(appPath, "Data\\Реестр\\Удалить.txt"),
            Path.Combine(appPath, "Data\\Проводник.txt"),
            Path.Combine(appPath, "Data\\Кастом.txt"),
            Path.Combine(appPath, "Data\\Службы.txt")
        };
    }

    /// <summary>
    /// Ensures all standard directories exist, creating them if necessary.
    /// </summary>
    /// <param name="appPath">The application base directory.</param>
    public static void EnsureStandardDirectoriesExist(string appPath)
    {
        var directories = GetStandardDirectories(appPath);
        Parallel.ForEach(directories, directory =>
        {
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
        });
    }

    /// <summary>
    /// Ensures all standard files exist, creating them if necessary.
    /// </summary>
    /// <param name="appPath">The application base directory.</param>
    public static void EnsureStandardFilesExist(string appPath)
    {
        var files = GetStandardFiles(appPath);
        Parallel.ForEach(files, filePath =>
        {
            if (!File.Exists(filePath))
            {
                File.WriteAllText(filePath, string.Empty, System.Text.Encoding.UTF8);
            }
        });
    }

    /// <summary>
    /// Writes text to a file with UTF-8 encoding.
    /// </summary>
    /// <param name="path">The file path.</param>
    /// <param name="data">The data to write.</param>
    /// <param name="append">If true, appends data; otherwise overwrites.</param>
    public static void WriteToFile(string path, string data, bool append)
    {
        var encoding = System.Text.Encoding.UTF8;
        if (append)
        {
            File.AppendAllText(path, data + Environment.NewLine, encoding);
        }
        else
        {
            File.WriteAllText(path, data, encoding);
        }
    }

    /// <summary>
    /// Checks if a directory is empty.
    /// </summary>
    /// <param name="path">The directory path to check.</param>
    /// <returns>True if the directory is empty, false otherwise.</returns>
    public static bool IsDirectoryEmpty(string path)
    {
        try
        {
            return !Directory.EnumerateFileSystemEntries(path).Any();
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Creates an icons directory if it doesn't exist.
    /// </summary>
    /// <param name="appPath">The application base directory.</param>
    /// <returns>The full path to the icons directory.</returns>
    public static string CreateIconsDirectory(string appPath)
    {
        if (!Directory.Exists(appPath))
        {
            Directory.CreateDirectory(appPath);
        }
        return appPath;
    }
}
