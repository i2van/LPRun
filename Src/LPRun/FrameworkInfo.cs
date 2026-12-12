using System;
using System.Runtime.InteropServices;

using static System.Runtime.InteropServices.RuntimeInformation;

// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global

namespace LPRun;

/// <summary>
/// Provides a collection of .NET runtime information properties.
/// </summary>
public static class FrameworkInfo
{
    /// <summary>
    /// Indicates whether the runtime is the classic .NET Framework.
    /// </summary>
    /// <returns><see langword="true" /> if the runtime is the classic .NET Framework; otherwise, <see langword="false" />.</returns>
    public static bool IsNetFramework { get; }

    /// <summary>
    /// Indicates whether the runtime is modern .NET.
    /// </summary>
    /// <returns><see langword="true" /> if the runtime is modern .NET; otherwise, <see langword="false" />.</returns>
    public static bool IsNet { get; }

    /// <summary>
    /// Indicates whether the runtime is .NET Core.
    /// </summary>
    /// <returns><see langword="true" /> if the runtime is .NET Core; otherwise, <see langword="false" />.</returns>
    public static bool IsNetCore { get; }

    /// <summary>
    /// Indicates whether the runtime is .NET Native.
    /// </summary>
    /// <returns><see langword="true" /> if the runtime is .NET Native; otherwise, <see langword="false" />.</returns>
    public static bool IsNetNative { get; }

    /// <summary>
    /// Indicates whether the CPU architecture is supported.
    /// </summary>
    /// <returns><see langword="true" /> if the CPU architecture is supported; otherwise, <see langword="false" />.</returns>
    public static bool IsSupportedCpu { get; }

    /// <summary>
    /// Indicates whether the OS is supported.
    /// </summary>
    /// <returns><see langword="true" /> if the OS is supported; otherwise, <see langword="false" />.</returns>
    public static bool IsSupportedOs { get; }

    /// <summary>
    /// Indicates whether the platform is ARM.
    /// </summary>
    /// <returns><see langword="true" /> if the platform is ARM; otherwise, <see langword="false" />.</returns>
    public static bool IsArm { get; }

    /// <summary>
    /// Indicates whether the process is 64-bit.
    /// </summary>
    /// <returns><see langword="true" /> if the process is 64-bit; otherwise, <see langword="false" />.</returns>
    public static bool Is64Bit { get; }

    /// <summary>
    /// Gets the .NET version.
    /// </summary>
    /// <returns>The .NET version.</returns>
    public static Version Version { get; }

    static FrameworkInfo()
    {
        IsNetFramework = Is(".NET Framework");
        IsNetCore      = Is(".NET Core");
        IsNetNative    = Is(".NET Native");
        IsNet          = Is(".NET"); // Should be last.
        Is64Bit        = Environment.Is64BitProcess;
        IsArm          = ProcessArchitecture is Architecture.Arm64 && Is64Bit;
        IsSupportedCpu = ProcessArchitecture is Architecture.X86 or Architecture.X64 || IsArm;
        IsSupportedOs  = IsOSPlatform(OSPlatform.Windows);

        Version = Environment.Version;

        static bool Is(string what) =>
            FrameworkDescription.StartsWith(what);
    }
}
