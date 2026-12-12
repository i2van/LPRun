using System;

// ReSharper disable UnusedMember.Global

namespace LPRun;

/// <summary>
/// Defines LPRun command-line options.
/// </summary>
/// <seealso href="https://www.linqpad.net/lprun.aspx">LINQPad Command-Line and Scripting</seealso>
public static class Options
{
    /// <summary>
    /// Defines LPRun command-line compilation options.
    /// </summary>
    public static class Compilation
    {
        /// <summary>
        /// Enables compiler optimizations. This incurs the usual trade-off: slightly faster execution with compute-intensive code in exchange for less accurate error reporting.
        /// </summary>
        public const string Optimize        = "-optimize";

        /// <summary>
        /// Outputs compiler warnings. Warnings are written to stderr (<see cref="Console.Error"/>).
        /// </summary>
        /// <remarks>As warnings are written to stderr, LPRun execution will fail if there are any.</remarks>
        public const string OutputWarnings  = "-warn";

        /// <summary>
        /// Tells LPRun to check that the query compiles without actually running anything.
        /// </summary>
        public const string CompileOnly      = "-compileonly";
    }

    /// <summary>
    /// Defines NuGet options.
    /// </summary>
    public static class NuGet
    {
        /// <summary>
        /// Forces NuGet packages to be downloaded (updated).
        /// </summary>
        /// <remarks>
        /// LPRun will automatically download the required NuGet packages and dependencies upon first execution.
        /// </remarks>
        public const string ForceDownload    = "-nunuget";
    }

    /// <summary>
    /// Defines the script language options.
    /// </summary>
    public static class Lang
    {
        private const string Switch          = "-lang=";

        /// <summary>
        /// The script is a C# expression.
        /// </summary>
        public const string Expression       = $"{Switch}Expression";

        /// <summary>
        /// The script consists of C# statements.
        /// </summary>
        public const string Statements       = $"{Switch}Statements";

        /// <summary>
        /// The script is a C# program.
        /// </summary>
        public const string Program          = $"{Switch}Program";

        /// <summary>
        /// The script is a VB expression.
        /// </summary>
        public const string VBExpression     = $"{Switch}VBExpression";

        /// <summary>
        /// The script consists of VB statements.
        /// </summary>
        public const string VBStatements     = $"{Switch}VBStatements";

        /// <summary>
        /// The script is a VB program.
        /// </summary>
        public const string VBProgram        = $"{Switch}VBProgram";

        /// <summary>
        /// The script is an F# expression.
        /// </summary>
        public const string FSharpExpression = $"{Switch}FSharpExpression";

        /// <summary>
        /// The script is an F# program.
        /// </summary>
        public const string FSharpProgram    = $"{Switch}FSharpProgram";

        /// <summary>
        /// The script is SQL.
        /// </summary>
        public const string SQL              = $"{Switch}SQL";

        /// <summary>
        /// The script is ESQL.
        /// </summary>
        public const string ESQL             = $"{Switch}ESQL";
    }
}
