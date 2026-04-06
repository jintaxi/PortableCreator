using System;
using System.IO;
using System.Runtime.InteropServices;

namespace PortableCreator.Services;

/// <summary>
/// Service for creating and managing symbolic links using native Windows API.
/// </summary>
public static class SymlinkService
{
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CreateSymbolicLink(
        string lpSymlinkFileName,
        string lpTargetFileName,
        SymbolicLinkFlags dwFlags);

    [Flags]
    private enum SymbolicLinkFlags
    {
        File = 0,
        Directory = 1,
        AllowUnprivilegedCreate = 2
    }

    /// <summary>
    /// Creates a symbolic link to a file.
    /// </summary>
    /// <param name="linkPath">The path where the symlink will be created.</param>
    /// <param name="targetPath">The target file path.</param>
    /// <returns>True if successful, false otherwise.</returns>
    public static bool CreateFileSymlink(string linkPath, string targetPath)
    {
        try
        {
            // Delete existing symlink if it exists
            if (File.Exists(linkPath) || Directory.Exists(linkPath))
            {
                File.Delete(linkPath);
            }

            var result = CreateSymbolicLink(linkPath, targetPath, SymbolicLinkFlags.File);
            
            if (!result)
            {
                var error = Marshal.GetLastWin32Error();
                throw new IOException($"Failed to create symlink. Win32 error code: {error}");
            }

            return true;
        }
        catch (Exception ex)
        {
            throw new IOException($"Error creating file symlink: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Creates a symbolic link to a directory.
    /// </summary>
    /// <param name="linkPath">The path where the symlink will be created.</param>
    /// <param name="targetPath">The target directory path.</param>
    /// <returns>True if successful, false otherwise.</returns>
    public static bool CreateDirectorySymlink(string linkPath, string targetPath)
    {
        try
        {
            // Delete existing symlink if it exists
            if (File.Exists(linkPath) || Directory.Exists(linkPath))
            {
                Directory.Delete(linkPath, recursive: true);
            }

            var result = CreateSymbolicLink(linkPath, targetPath, SymbolicLinkFlags.Directory);
            
            if (!result)
            {
                var error = Marshal.GetLastWin32Error();
                throw new IOException($"Failed to create directory symlink. Win32 error code: {error}");
            }

            return true;
        }
        catch (Exception ex)
        {
            throw new IOException($"Error creating directory symlink: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Checks if a path is a symbolic link.
    /// </summary>
    /// <param name="path">The path to check.</param>
    /// <returns>True if the path is a symbolic link, false otherwise.</returns>
    public static bool IsSymlink(string path)
    {
        if (!File.Exists(path) && !Directory.Exists(path))
        {
            return false;
        }

        var fileInfo = new FileInfo(path);
        return fileInfo.Attributes.HasFlag(FileAttributes.ReparsePoint);
    }

    /// <summary>
    /// Gets the target path of a symbolic link.
    /// </summary>
    /// <param name="symlinkPath">The symlink path.</param>
    /// <returns>The target path, or null if not a symlink.</returns>
    public static string? GetSymlinkTarget(string symlinkPath)
    {
        if (!IsSymlink(symlinkPath))
        {
            return null;
        }

        try
        {
            if (Directory.Exists(symlinkPath))
            {
                var directoryInfo = new DirectoryInfo(symlinkPath);
                return directoryInfo.ResolveLinkTarget(returnFinalTarget: false).FullName;
            }
            else
            {
                var fileInfo = new FileInfo(symlinkPath);
                return fileInfo.ResolveLinkTarget(returnFinalTarget: false).FullName;
            }
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Deletes a symbolic link without deleting the target.
    /// </summary>
    /// <param name="linkPath">The symlink path to delete.</param>
    public static void DeleteSymlink(string linkPath)
    {
        if (!IsSymlink(linkPath))
        {
            throw new ArgumentException($"Path is not a symbolic link: {linkPath}");
        }

        if (Directory.Exists(linkPath))
        {
            Directory.Delete(linkPath);
        }
        else if (File.Exists(linkPath))
        {
            File.Delete(linkPath);
        }
    }
}
