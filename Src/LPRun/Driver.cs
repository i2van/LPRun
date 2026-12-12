using System;
using System.IO;
using System.Linq;

using static System.Environment;
using static System.Environment.SpecialFolder;
using static System.IO.Directory;
using static System.IO.File;
using static System.IO.Path;

using static LPRun.Context;
using static LPRun.LPRunException;

// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Global
// ReSharper disable MemberCanBePrivate.Global

namespace LPRun;

/// <summary>
/// Provides methods for installing the LINQPad driver.
/// </summary>
public static class Driver
{
    /// <summary>
    /// Installs the LINQPad driver and related driver files.
    /// </summary>
    /// <param name="driverDir">The directory to copy driver <paramref name="files"/> to.</param>
    /// <param name="files">The LINQPad driver files. Relative paths are resolved against the directory of the executing assembly. File names must be unique because all files are copied to the same directory.</param>
    /// <exception cref="LPRunException">Keeps the original exception as <see cref="P:System.Exception.InnerException"/>.</exception>
    /// <example>
    /// This shows how to install the LINQPad driver and specify the driver dependencies JSON (or use InstallWithDepsJson instead):
    /// <code>
    /// Driver.Install(
    ///     // The directory to copy driver files to.
    ///     "CsvLINQPadDriver",
    ///     // The LINQPad driver files.
    ///     "CsvLINQPadDriver.dll",
    ///     Context.GetDepsJsonRelativePath("CsvLINQPadDriver.dll", "Tests")
    /// );
    /// </code>
    /// </example>
    /// <seealso cref="GetDepsJsonRelativePath(string, string)"/>
    /// <seealso cref="GetDepsJsonRelativePath(string, Func{string, string})"/>
    /// <seealso cref="InstallWithDepsJson(string, string, string, string[])"/>
    /// <seealso cref="InstallWithDepsJson(string, string, Func{string, string}, string[])"/>
    public static void Install(string driverDir, params string[] files)
    {
        Wrap(Execute);

        void Execute()
        {
            var driverPath = Combine(GetExeFullPath(@"drivers\DataContext\NetCore"), driverDir);

            CreateDirectory(driverPath);

            if (!files.Any())
            {
                throw new ArgumentException("At least one file must be specified.", nameof(files));
            }

            var srcFiles = files
                .Select(static file => Path.GetFullPath(Context.GetFullPath(file)))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            Array.ForEach(srcFiles, static srcFile =>
            {
                if (!File.Exists(srcFile))
                {
                    throw new FileNotFoundException($"The driver file \"{srcFile}\" was not found.", srcFile);
                }
            });

            // Files are copied to the same directory, so different files with the same name would overwrite each other.
            var sameNameFiles = srcFiles
                .GroupBy(static srcFile => GetFileName(srcFile), StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault(static group => group.Count() > 1);

            if (sameNameFiles is not null)
            {
                throw new ArgumentException($"The driver file names must be unique. \"{sameNameFiles.Key}\" is specified more than once: {string.Join(", ", sameNameFiles.Select(static srcFile => $"\"{srcFile}\""))}.", nameof(files));
            }

            Array.ForEach(srcFiles, CopyFileIfChanged);

            void CopyFileIfChanged(string srcFile)
            {
                var dstFile = Combine(driverPath, GetFileName(srcFile));

                var srcFileInfo = new FileInfo(srcFile);
                var dstFileInfo = new FileInfo(dstFile);

                if (!dstFileInfo.Exists ||
                    dstFileInfo.Length != srcFileInfo.Length ||
                    dstFileInfo.LastWriteTimeUtc != srcFileInfo.LastWriteTimeUtc)
                {
                    Copy(srcFile, dstFile, true);
                }
            }
        }
    }

    /// <summary>
    /// Installs the LINQPad driver with the driver dependencies JSON and related driver files.
    /// </summary>
    /// <param name="driverDir">The directory to copy driver <paramref name="files"/> to.</param>
    /// <param name="driverFileName">The driver file name.</param>
    /// <param name="testsFolderPath">The path segments to remove from the test build folder path to get the driver build folder path.</param>
    /// <param name="files">The LINQPad driver files. Relative paths are resolved against the directory of the executing assembly. File names must be unique because all files are copied to the same directory.</param>
    /// <exception cref="LPRunException">Keeps the original exception as <see cref="P:System.Exception.InnerException"/>.</exception>
    /// <example>
    /// This shows how to install the LINQPad driver with the driver dependencies JSON:
    /// <code>
    /// Driver.InstallWithDepsJson(
    ///     // The directory to copy driver files to.
    ///     "CsvLINQPadDriver",
    ///     // The LINQPad driver file name.
    ///     "CsvLINQPadDriver.dll",
    ///     // The test folder path.
    ///     "Tests"
    /// );
    /// </code>
    /// </example>
    public static void InstallWithDepsJson(string driverDir, string driverFileName, string testsFolderPath, params string[] files) =>
        Install(driverDir, [..files, driverFileName, GetDepsJsonRelativePath(driverFileName, testsFolderPath)]);

    /// <summary>
    /// Installs the LINQPad driver with the driver dependencies JSON and related driver files.
    /// </summary>
    /// <param name="driverDir">The directory to copy driver <paramref name="files"/> to.</param>
    /// <param name="driverFileName">The driver file name.</param>
    /// <param name="getDepsJsonFileFullPath">The function that returns the absolute driver build folder path (the folder containing the driver dependencies JSON file) based on the test build folder path.</param>
    /// <param name="files">The LINQPad driver files. Relative paths are resolved against the directory of the executing assembly. File names must be unique because all files are copied to the same directory.</param>
    /// <exception cref="LPRunException">Keeps the original exception as <see cref="P:System.Exception.InnerException"/>.</exception>
    /// <example>
    /// This shows how to install the LINQPad driver with the driver dependencies JSON using a custom path transformation:
    /// <code>
    /// Driver.InstallWithDepsJson(
    ///     // The directory to copy driver files to.
    ///     "CsvLINQPadDriver",
    ///     // The LINQPad driver file name.
    ///     "CsvLINQPadDriver.dll",
    ///     // The function that returns the absolute driver build folder path by removing the "Tests" folder from the test build folder path.
    ///     baseDir => string.Join(Path.DirectorySeparatorChar, baseDir.Split(Path.DirectorySeparatorChar).Where(static folder => !folder.Equals("Tests", StringComparison.OrdinalIgnoreCase)))
    /// );
    /// </code>
    /// </example>
    public static void InstallWithDepsJson(string driverDir, string driverFileName, Func<string, string> getDepsJsonFileFullPath, params string[] files) =>
        Install(driverDir, [..files, driverFileName, GetDepsJsonRelativePath(driverFileName, getDepsJsonFileFullPath)]);

    /// <summary>
    /// Ensures that the driver is not installed via NuGet. Throws an <see cref="LPRunException"/> otherwise.
    /// </summary>
    /// <param name="driverDir">The driver directory. File search patterns are allowed, which might be useful for finding signed drivers.</param>
    /// <exception cref="LPRunException">Thrown when the driver has been installed via NuGet.</exception>
    /// <example>
    /// This shows how to verify that the driver is not installed via NuGet:
    /// <code>
    /// Driver.EnsureNotInstalledViaNuGet("CsvLINQPadDriver*");
    /// </code>
    /// </example>
    public static void EnsureNotInstalledViaNuGet(string driverDir)
    {
        Wrap(CheckForDriverDir);

        void CheckForDriverDir()
        {
            try
            {
                var path = $@"{GetFolderPath(LocalApplicationData)}\LINQPad\NuGet.Drivers";

                if (GetDirectories(path, driverDir).Any())
                {
                    throw new LPRunException($@"A driver matching ""{driverDir}"" has been installed via NuGet under ""{path}"". LPRun will use it instead of the local one. Please uninstall the driver via LINQPad or delete it manually. You can also remove the call to {nameof(EnsureNotInstalledViaNuGet)} if this is intended.");
                }
            }
            catch (DirectoryNotFoundException)
            {
                // The LINQPad NuGet drivers folder does not exist.
            }
        }
    }
}
