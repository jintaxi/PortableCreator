using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Resources;
using System.Text;

namespace PortableCreator.Services;

/// <summary>
/// Service for handling source code generation and modification.
/// </summary>
public static class SourceCodeService
{
    /// <summary>
    /// Reads source code from Input.cs file or returns default content.
    /// </summary>
    /// <param name="appPath">The application base directory.</param>
    /// <param name="defaultSource">Default source code if file doesn't exist.</param>
    /// <returns>The source code content.</returns>
    public static string GetSourceCodeFromFile(string appPath, string defaultSource)
    {
        var inputPath = Path.Combine(appPath, "Input.cs");
        return File.Exists(inputPath) ? File.ReadAllText(inputPath) : defaultSource;
    }

    /// <summary>
    /// Sets the project name in the source code.
    /// </summary>
    /// <param name="sourceCode">The original source code.</param>
    /// <param name="projectName">The project name to set.</param>
    /// <returns>The modified source code.</returns>
    public static string SetProjectName(string sourceCode, string projectName)
    {
        var projectNameValue = string.IsNullOrWhiteSpace(projectName) ? "Generated" : projectName;
        sourceCode = sourceCode.Replace("Text = \"Form1\";", $"Text = \"{projectNameValue}\";");
        sourceCode = sourceCode.Replace("\"PortableCreator\"", $"\"{projectNameValue}\"");
        return sourceCode;
    }

    /// <summary>
    /// Sets the EXE path in the source code.
    /// </summary>
    /// <param name="sourceCode">The original source code.</param>
    /// <param name="exePath">The EXE path to set.</param>
    /// <param name="appPath">The application base directory.</param>
    /// <returns>The modified source code.</returns>
    public static string SetExePath(string sourceCode, string exePath, string appPath)
    {
        var cleanedPath = exePath.Replace("\"", "");
        string resolvedPath;

        if (exePath.Contains("\\Program Files\\"))
        {
            resolvedPath = cleanedPath.Replace(Path.Combine(appPath, "Data\\Program Files"), "C:\\Program Files");
            sourceCode = sourceCode.Replace(
                "System.AppDomain.CurrentDomain.BaseDirectory + @\"\\EXEPATH\"",
                $"@\"{resolvedPath}\"");
        }
        else if (exePath.Contains("\\Program Files (x86)\\"))
        {
            resolvedPath = cleanedPath.Replace(Path.Combine(appPath, "Data\\Program Files (x86)"), "C:\\Program Files (x86)");
            sourceCode = sourceCode.Replace(
                "System.AppDomain.CurrentDomain.BaseDirectory + @\"\\EXEPATH\"",
                $"@\"{resolvedPath}\"");
        }
        else
        {
            resolvedPath = cleanedPath.Replace(appPath, "");
            sourceCode = sourceCode.Replace("EXEPATH", resolvedPath);

            // Update version info if available
            var fullPath = Path.IsPathRooted(resolvedPath) ? resolvedPath : Path.Combine(appPath, resolvedPath);
            if (File.Exists(fullPath))
            {
                var versionInfo = FileVersionInfo.GetVersionInfo(fullPath);
                if (!string.IsNullOrEmpty(versionInfo.FileVersion))
                {
                    sourceCode = sourceCode.Replace("\"2.4.0.0\"", $"\"{versionInfo.FileVersion}\"");
                }
            }
        }

        return sourceCode;
    }

    /// <summary>
    /// Enables log clearing in the source code.
    /// </summary>
    /// <param name="sourceCode">The original source code.</param>
    /// <returns>The modified source code.</returns>
    public static string EnableLogClearing(string sourceCode)
    {
        sourceCode = sourceCode.Replace("public static bool clearLogs = false;", "public static bool clearLogs = true;");
        sourceCode = sourceCode.Replace("public bool clearLogs = false;", "public bool clearLogs = true;");
        return sourceCode;
    }

    /// <summary>
    /// Enables network blocking in the source code.
    /// </summary>
    /// <param name="sourceCode">The original source code.</param>
    /// <returns>The modified source code.</returns>
    public static string EnableNetworkBlocking(string sourceCode)
    {
        sourceCode = sourceCode.Replace("private bool _networkBlocked = false;", "private bool _networkBlocked = true;");
        sourceCode = sourceCode.Replace("public static bool networkBlocked = false;", "public static bool networkBlocked = true;");
        sourceCode = sourceCode.Replace("public bool networkBlocked = false;", "public bool networkBlocked = true;");
        return sourceCode;
    }

    /// <summary>
    /// Sets custom arguments in the source code.
    /// </summary>
    /// <param name="sourceCode">The original source code.</param>
    /// <param name="arguments">The custom arguments to set.</param>
    /// <returns>The modified source code.</returns>
    public static string SetCustomArguments(string sourceCode, string arguments)
    {
        if (string.IsNullOrWhiteSpace(arguments) || arguments.Length <= 1)
        {
            return sourceCode;
        }

        var escapedArgs = arguments.Replace("\"", "\\\"");
        return sourceCode.Replace(
            ", Variables.GetInstance.ar);",
            $", \"{escapedArgs} \" + Variables.GetInstance.ar);");
    }

    /// <summary>
    /// Adds resource entries to a RESX file.
    /// </summary>
    /// <param name="filePath">The RESX file path.</param>
    /// <param name="executablePath">The executable path resource.</param>
    /// <param name="executableArgs">The executable arguments resource.</param>
    public static void CreateResourceFile(string filePath, string executablePath, string executableArgs)
    {
        using var resWriter = new ResXResourceWriter(filePath);
        resWriter.AddResource("executablePath\u200e", executablePath);
        resWriter.AddResource("executableArgs\u200e", executableArgs);
    }
}
