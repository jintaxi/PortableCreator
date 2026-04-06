using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using PortableCreator.IconEdit;

namespace PortableCreator.Services;

/// <summary>
/// Service for handling icon extraction and management.
/// </summary>
public static class IconService
{
    /// <summary>
    /// Extracts icon from an executable file and saves it to the specified path.
    /// </summary>
    /// <param name="sourceExePath">The source executable file path.</param>
    /// <param name="outputIconPath">The output icon file path.</param>
    /// <returns>True if successful, false otherwise.</returns>
    public static bool ExtractIconFromExe(string sourceExePath, string outputIconPath)
    {
        try
        {
            using var fileStream = new FileStream(outputIconPath, FileMode.Create);
            var iconExtractor = new IconExtractor(sourceExePath);
            iconExtractor.GetIcon(0).Save(fileStream);
            return true;
        }
        catch
        {
            // Ignore icon extraction errors
            return false;
        }
    }

    /// <summary>
    /// Loads an icon file into a PictureBox control.
    /// </summary>
    /// <param name="pictureBox">The PictureBox control to load the icon into.</param>
    /// <param name="iconPath">The icon file path.</param>
    public static void LoadIconToPictureBox(PictureBox pictureBox, string iconPath)
    {
        using var stream = new FileStream(iconPath, FileMode.Open);
        using var icon = new Icon(stream);
        pictureBox.Image = icon.ToBitmap();
    }

    /// <summary>
    /// Handles drag-and-drop of icon files onto a PictureBox.
    /// </summary>
    /// <param name="pictureBox">The PictureBox control.</param>
    /// <param name="destinationPath">The destination path to copy the icon to.</param>
    /// <returns>The loaded image, or null if failed.</returns>
    public static Image? HandleIconDragDrop(PictureBox pictureBox, string destinationPath)
    {
        if (!pictureBox.AllowDrop)
        {
            pictureBox.AllowDrop = true;
            pictureBox.SizeMode = PictureBoxSizeMode.Zoom;

            pictureBox.DragEnter += (s, e) =>
            {
                if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
                    e.Effect = DragDropEffects.Copy;
            };

            pictureBox.DragDrop += (s, e) =>
            {
                if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
                {
                    var extension = Path.GetExtension(files[0]);
                    if (extension.Equals(".ico", StringComparison.OrdinalIgnoreCase))
                    {
                        CopyAndLoadIcon(files[0], destinationPath, pictureBox);
                    }
                }
            };
        }

        return pictureBox.Image;
    }

    /// <summary>
    /// Copies an icon file and loads it into a PictureBox.
    /// </summary>
    /// <param name="sourcePath">The source icon file path.</param>
    /// <param name="destPath">The destination icon file path.</param>
    /// <param name="pictureBox">The PictureBox control to load the icon into.</param>
    private static void CopyAndLoadIcon(string sourcePath, string destPath, PictureBox pictureBox)
    {
        try
        {
            File.Copy(sourcePath, destPath, overwrite: true);
            LoadIconToPictureBox(pictureBox, destPath);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Error: {ex.Message}",
                "Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Ensures an icon file exists, extracting from EXE if necessary.
    /// </summary>
    /// <param name="iconPath">The icon file path to ensure exists.</param>
    /// <param name="customIconPath">Optional custom icon path to use instead.</param>
    /// <param name="sourceExePath">The source EXE to extract icon from if needed.</param>
    public static void EnsureIconExists(string iconPath, string? customIconPath = null, string? sourceExePath = null)
    {
        var hasCustomIcon = !string.IsNullOrEmpty(customIconPath) && File.Exists(customIconPath);

        if (hasCustomIcon && !string.IsNullOrEmpty(customIconPath))
        {
            File.Move(customIconPath, iconPath, overwrite: true);
        }
        else if (!string.IsNullOrEmpty(sourceExePath) && File.Exists(sourceExePath))
        {
            ExtractIconFromExe(sourceExePath, iconPath);
        }
    }
}
