using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

using static System.IO.Path;

using static LPRun.FrameworkInfo;
using static LPRun.LPRunException;

// ReSharper disable UnusedMember.Global

namespace LPRun;

/// <summary>
/// Provides a collection of methods and properties for accessing the LPRun folder structure.
/// </summary>
public static class Context
{
    private const string LPRun = "LPRun9";

    private const int MinVersionSupported = 8;
    private const int MaxVersionSupported = 11;

    private static readonly string BaseDir  =
        Assembly.GetExecutingAssembly().Location is { Length: > 0 } location
            ? GetDirectoryName(location)!
            : AppContext.BaseDirectory; // Single-file application.

    private static readonly string LpRunDir = GetFullPath("LPRun");
    private static readonly string LpRunExe =
        ThrowNotSupportedExceptionIfNot(IsSupportedCpu, "CPU architecture") ??
        ThrowNotSupportedExceptionIfNot(IsSupportedOs, "OS") ??
        ThrowNotSupportedFrameworkException(IsNetFramework, "Framework") ??
        ThrowNotSupportedFrameworkException(IsNetNative, "Native") ??
        FrameworkInfo.Version.Major switch
        {
            >= MinVersionSupported and <= MaxVersionSupported => $"{LPRun}-{(IsArm ? "arm" : "x")}{(Is64Bit ? "64" : "86")}.exe",
            _ => ThrowNotSupportedNetVersionException()
        };

    private static string? ThrowNotSupportedFrameworkException(bool isNotSupported, string platform) =>
        isNotSupported
            ? throw new NotSupportedException($".NET {platform} is not supported. The .NET {platform} version is {FrameworkInfo.Version}.")
            : null;

    private static string? ThrowNotSupportedExceptionIfNot(bool isSupported, string what) =>
        isSupported
            ? null
            : throw new NotSupportedException($"The current {what} is not supported.");

    [DoesNotReturn]
    private static string ThrowNotSupportedNetVersionException() =>
        throw new NotSupportedException($".NET {FrameworkInfo.Version} is not supported.");

    private static readonly string ExeDir       = GetLpRunFullPath("Bin");
    private static readonly string TemplatesDir = GetLpRunFullPath("Templates");
    private static readonly string DataDir      = GetLpRunFullPath("Data");

    /// <summary>
    /// Gets the full path of the LPRun\Files folder.
    /// </summary>
    /// <returns>The full path of the LPRun\Files folder.</returns>
    /// <exception cref="LPRunException">Keeps the original exception as <see cref="P:System.Exception.InnerException"/>.</exception>
    public static string FilesDir { get; } = GetLpRunFullPath("Files");

    /// <summary>
    /// Gets the full path of the LPRun executable in the LPRun\Bin folder.
    /// </summary>
    /// <returns>The full path of the LPRun executable in the LPRun\Bin folder.</returns>
    /// <exception cref="LPRunException">Keeps the original exception as <see cref="P:System.Exception.InnerException"/>.</exception>
    public static string Exe { get; } = GetExeFullPath(LpRunExe);

    /// <summary>
    /// Appends the <paramref name="path"/> to the LPRun\Bin path.
    /// </summary>
    /// <param name="path">The path to append to the LPRun\Bin path.</param>
    /// <returns>The <paramref name="path"/> appended to the LPRun\Bin path.</returns>
    /// <exception cref="LPRunException">Keeps the original exception as <see cref="P:System.Exception.InnerException"/>.</exception>
    public static string GetExeFullPath(string path) =>
        WrapCombine(ExeDir, path);

    /// <summary>
    /// Appends the <paramref name="path"/> to the LPRun\Data path.
    /// </summary>
    /// <param name="path">The path to append to the LPRun\Data path.</param>
    /// <returns>The <paramref name="path"/> appended to the LPRun\Data path.</returns>
    /// <exception cref="LPRunException">Keeps the original exception as <see cref="P:System.Exception.InnerException"/>.</exception>
    public static string GetDataFullPath(string path) =>
        WrapCombine(DataDir, path);

    /// <summary>
    /// Appends the <paramref name="path"/> to the LPRun\Templates path.
    /// </summary>
    /// <param name="path">The path to append to the LPRun\Templates path.</param>
    /// <returns>The <paramref name="path"/> appended to the LPRun\Templates path.</returns>
    /// <exception cref="LPRunException">Keeps the original exception as <see cref="P:System.Exception.InnerException"/>.</exception>
    public static string GetTemplatesFullPath(string path) =>
        WrapCombine(TemplatesDir, path);

    /// <summary>
    /// Appends the <paramref name="path"/> to the LPRun\Files path.
    /// </summary>
    /// <param name="path">The path to append to the LPRun\Files path.</param>
    /// <returns>The <paramref name="path"/> appended to the LPRun\Files path.</returns>
    /// <exception cref="LPRunException">Keeps the original exception as <see cref="P:System.Exception.InnerException"/>.</exception>
    public static string GetFilesFullPath(string path) =>
        WrapCombine(FilesDir, path);

    /// <summary>
    /// Appends the <paramref name="path"/> to the directory of the executing assembly.
    /// </summary>
    /// <param name="path">The path to append to the directory of the executing assembly.</param>
    /// <returns>The <paramref name="path"/> appended to the directory of the executing assembly.</returns>
    /// <exception cref="LPRunException">Keeps the original exception as <see cref="P:System.Exception.InnerException"/>.</exception>
    public static string GetFullPath(string path) =>
        WrapCombine(BaseDir, path);

    /// <summary>
    /// Gets the driver dependencies JSON path relative to the test build folder.
    /// </summary>
    /// <param name="driverFileName">The driver file name including the extension, for example, <c>CsvLINQPadDriver.dll</c>.</param>
    /// <param name="testsFolderPath">The path segments to remove from the test build folder path to get the driver build folder path.</param>
    /// <returns>The driver dependencies JSON path relative to the test build folder.</returns>
    /// <exception cref="LPRunException">Keeps the original exception as <see cref="P:System.Exception.InnerException"/>.</exception>
    /// <remarks>Use this method if the test folder name occurs in the path only once. Otherwise, use the overloaded method <see cref="GetDepsJsonRelativePath(string, Func{string, string})"/>.</remarks>
    /// <seealso cref="GetDepsJsonRelativePath(string, Func{string, string})"/>
    public static string GetDepsJsonRelativePath(string driverFileName, string testsFolderPath) =>
        Wrap(() => GetDepsJsonRelativePath(
            driverFileName,
            baseDir => RemovePathSegments(baseDir, testsFolderPath)));

    /// <summary>
    /// Gets the driver dependencies JSON path relative to the test build folder.
    /// </summary>
    /// <param name="driverFileName">The driver file name including the extension, for example, <c>CsvLINQPadDriver.dll</c>.</param>
    /// <param name="getDepsJsonFileFullPath">The function that returns the absolute driver build folder path (the folder containing the driver dependencies JSON file) based on the test build folder path.</param>
    /// <returns>The driver dependencies JSON path relative to the test build folder.</returns>
    /// <exception cref="LPRunException">Keeps the original exception as <see cref="P:System.Exception.InnerException"/>.</exception>
    /// <remarks>Use this method if the test folder name occurs in the path multiple times. Otherwise, use the overloaded method <see cref="GetDepsJsonRelativePath(string, string)"/>.</remarks>
    /// <seealso cref="GetDepsJsonRelativePath(string, string)"/>
    public static string GetDepsJsonRelativePath(string driverFileName, Func<string, string> getDepsJsonFileFullPath) =>
        Wrap(() => Combine(
            GetRelativePath(
                BaseDir,
                Combine(
                    getDepsJsonFileFullPath(BaseDir),
                    ChangeExtension(driverFileName, ".deps.json")))));

    private static string GetLpRunFullPath(string path) =>
        WrapCombine(LpRunDir, path);

    private static string RemovePathSegments(string path, string segmentsPath)
    {
        char[] separators = [DirectorySeparatorChar, AltDirectorySeparatorChar];

        var parts    = path.Split(separators);
        var segments = segmentsPath.Split(separators, StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length == 0)
        {
            return path;
        }

        return string.Join(DirectorySeparatorChar.ToString(), RemoveSegments(parts, segments));

        static IEnumerable<string> RemoveSegments(string[] parts, string[] segments)
        {
            for (var i = 0; i < parts.Length;)
            {
                if (IsMatchAt(parts, segments, i))
                {
                    i += segments.Length;
                }
                else
                {
                    yield return parts[i++];
                }
            }
        }

        static bool IsMatchAt(string[] parts, string[] segments, int index)
        {
            if (index + segments.Length > parts.Length)
            {
                return false;
            }

            for (var j = 0; j < segments.Length; j++)
            {
                if (!string.Equals(parts[index + j], segments[j], StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }
    }

    private static string WrapCombine(string path1, string path2) =>
        Wrap(() => Combine(path1, path2));
}
