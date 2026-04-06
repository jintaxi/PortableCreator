using System;
using System.CodeDom.Compiler;
using System.IO;
using System.Linq;

namespace PortableCreator.Services;

/// <summary>
/// Service for handling compilation of C# source code.
/// </summary>
public static class CompilationService
{
    /// <summary>
    /// Compiles C# source code into an executable.
    /// </summary>
    /// <param name="sourceCode">The source code to compile.</param>
    /// <param name="outputPath">The output executable path.</param>
    /// <param name="iconPath">Optional icon file path.</param>
    /// <param name="embeddedResourcePath">Optional embedded resource path (e.g., RESX file).</param>
    /// <returns>A tuple containing success status and error message (if any).</returns>
    public static (bool Success, string? ErrorMessage) Compile(
        string sourceCode,
        string outputPath,
        string? iconPath = null,
        string? embeddedResourcePath = null)
    {
        var referencedAssemblies = new[]
        {
            "System.dll",
            "System.Drawing.dll",
            "System.Windows.Forms.dll"
        };

        var provider = CodeDomProvider.CreateProvider("CSharp");
        var parameters = new CompilerParameters(referencedAssemblies, string.Empty)
        {
            OutputAssembly = outputPath,
            GenerateExecutable = true,
            GenerateInMemory = true,
            WarningLevel = 3,
            TreatWarningsAsErrors = true
        };

        parameters.ReferencedAssemblies.AddRange(new[]
        {
            "System.Linq.dll",
            "System.Core.dll",
            "Microsoft.CSharp.dll",
            "System.Runtime.InteropServices.dll",
            "System.IO.Compression.dll",
            "System.IO.Compression.FileSystem.dll"
        });

        // Add embedded resource if provided
        if (!string.IsNullOrEmpty(embeddedResourcePath) && File.Exists(embeddedResourcePath))
        {
            parameters.EmbeddedResources.Add(embeddedResourcePath);
        }

        // Configure compiler options based on icon
        if (!string.IsNullOrEmpty(iconPath) && File.Exists(iconPath))
        {
            var iconFileInfo = new FileInfo(iconPath);
            if (iconFileInfo.Length == 0)
            {
                parameters.CompilerOptions = "/optimize /target:winexe";
            }
            else
            {
                parameters.CompilerOptions = $"/optimize /target:winexe /win32icon:\"{iconPath}\"";
            }
        }
        else
        {
            parameters.CompilerOptions = "/optimize /target:winexe";
        }

        try
        {
            var results = provider.CompileAssemblyFromSource(parameters, sourceCode);

            if (results.Errors.Count > 0)
            {
                var errorBuilder = new System.Text.StringBuilder();
                foreach (CompilerError error in results.Errors)
                {
                    errorBuilder.AppendLine(
                        $"Line number {error.Line}, Error Number: {error.ErrorNumber}, '{error.ErrorText}';\r\n");
                }
                return (false, errorBuilder.ToString());
            }

            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    /// <summary>
    /// Checks if a directory is empty.
    /// </summary>
    /// <param name="path">The directory path to check.</param>
    /// <returns>True if the directory is empty, false otherwise.</returns>
    public static bool IsDirectoryEmpty(string path) => !Directory.EnumerateFileSystemEntries(path).Any();
}
