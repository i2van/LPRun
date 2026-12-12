using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using static LPRun.Context;
using static LPRun.LPRunException;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Global

namespace LPRun;

/// <summary>
/// Provides methods for executing the LINQPad script.
/// </summary>
public static class Runner
{
    private static readonly string[] IgnoredErrorMessages =
    [
        "Downloading package",
        "Downloading NuGet package",
        "Restoring package"
    ];

    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan RetryTimeout   = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan KillTimeout    = TimeSpan.FromSeconds(5);

    /// <summary>
    /// The LINQPad script execution result.
    /// </summary>
    /// <param name="Output">The standard output captured during LINQPad script execution.</param>
    /// <param name="Error">The standard error text captured during LINQPad script execution, excluding package download and restore progress messages.</param>
    /// <param name="ExitCode">The LINQPad script execution exit code.</param>
    public sealed record Result(string Output, string Error, int ExitCode)
    {
        /// <summary>
        /// Indicates whether the operation completed successfully.
        /// </summary>
        public bool Success => string.IsNullOrWhiteSpace(Error) && ExitCode == 0;
    }

    /// <summary>
    /// The maximum number of attempts, including the first, and the delay between attempts.
    /// </summary>
    /// <param name="Times">The maximum number of attempts to execute the operation, including the first one. The default is 1 (no retries).</param>
    /// <param name="Timeout">The delay between attempts. The default is 3 seconds.</param>
    public sealed record RetryOnError(int? Times = null, TimeSpan? Timeout = null);

    /// <summary>
    /// Executes the LINQPad script using LPRun with an optional timeout and LPRun command-line options.
    /// </summary>
    /// <param name="linqFile">The LINQPad script file to execute.</param>
    /// <param name="waitForExit">The LINQPad script execution timeout. The default is 1 minute. Use <see cref="Timeout.InfiniteTimeSpan"/> to wait indefinitely.</param>
    /// <param name="retryOnError">The maximum number of attempts, including the first, and the delay between attempts.</param>
    /// <param name="commandLineOptions">The additional <a href="https://www.linqpad.net/lprun.aspx">LPRun command-line</a> options. See the <see cref="Options"/> class for details.</param>
    /// <returns>The LINQPad script execution <see cref="Result"/>.</returns>
    /// <exception cref="LPRunException">Keeps the original exception as <see cref="P:System.Exception.InnerException"/>.</exception>
    /// <seealso href="https://www.linqpad.net/lprun.aspx">LINQPad Command-Line and Scripting</seealso>
    public static Result Execute(string linqFile, TimeSpan? waitForExit = null, RetryOnError? retryOnError = null, params string[] commandLineOptions) =>
        ExecuteInternalAsync(true, linqFile, waitForExit, retryOnError, commandLineOptions).GetAwaiter().GetResult();

    /// <summary>
    /// Executes the LINQPad script using LPRun with an optional timeout and LPRun command-line options.
    /// </summary>
    /// <param name="linqFile">The LINQPad script file to execute.</param>
    /// <param name="waitForExit">The LINQPad script execution timeout. The default is 1 minute. Use <see cref="Timeout.InfiniteTimeSpan"/> to wait indefinitely.</param>
    /// <param name="retryOnError">The maximum number of attempts, including the first, and the delay between attempts.</param>
    /// <param name="commandLineOptions">The additional <a href="https://www.linqpad.net/lprun.aspx">LPRun command-line</a> options. See the <see cref="Options"/> class for details.</param>
    /// <returns>A task that represents the asynchronous LINQPad script execution <see cref="Result"/>.</returns>
    /// <exception cref="LPRunException">Keeps the original exception as <see cref="P:System.Exception.InnerException"/>.</exception>
    /// <seealso href="https://www.linqpad.net/lprun.aspx">LINQPad Command-Line and Scripting</seealso>
    public static Task<Result> ExecuteAsync(string linqFile, TimeSpan? waitForExit = null, RetryOnError? retryOnError = null, params string[] commandLineOptions) =>
        ExecuteInternalAsync(false, linqFile, waitForExit, retryOnError, commandLineOptions);

    private static Task<Result> ExecuteInternalAsync(bool asSync, string linqFile, TimeSpan? waitForExit, RetryOnError? retryOnError, params string[] commandLineOptions)
    {
        return RetryAsync(() => WrapAsync(ExecuteAsyncLocal));

        async Task<Result> RetryAsync(Func<Task<Result>> func)
        {
            var times   = retryOnError?.Times   ?? 1;
            var timeout = retryOnError?.Timeout ?? RetryTimeout;

            Wrap(ValidateRetryOnError);

            while (true)
            {
                var result = await func().ConfigureAwait(false);

                if (result.Success || --times <= 0)
                {
                    return result;
                }

                await Sleep().ConfigureAwait(false);
            }

            void ValidateRetryOnError()
            {
                if (times < 1)
                {
                    throw new ArgumentOutOfRangeException(nameof(retryOnError), times, "The number of attempts must be greater than zero.");
                }

                if (timeout < TimeSpan.Zero || timeout.TotalMilliseconds > int.MaxValue)
                {
                    throw new ArgumentOutOfRangeException(nameof(retryOnError), timeout, $"The delay between attempts must be between zero and {int.MaxValue} milliseconds.");
                }
            }

            async Task Sleep()
            {
                if (asSync)
                {
                    Thread.Sleep(timeout);
                }
                else
                {
                    await Task.Delay(timeout).ConfigureAwait(false);
                }
            }
        }

        async Task<Result> ExecuteAsyncLocal()
        {
            var timeout = waitForExit ?? DefaultTimeout;

            if (timeout != Timeout.InfiniteTimeSpan && (timeout < TimeSpan.Zero || timeout.TotalMilliseconds > int.MaxValue))
            {
                throw new ArgumentOutOfRangeException(nameof(waitForExit), timeout, $"The timeout must be between zero and {int.MaxValue} milliseconds, or {nameof(Timeout)}.{nameof(Timeout.InfiniteTimeSpan)}.");
            }

            var output = new StringBuilder();
            var error  = new StringBuilder();

            var exited       = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var outputClosed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var errorClosed  = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            using var process = new Process
            {
                StartInfo = new ProcessStartInfo(Exe, GetArguments())
                {
                    UseShellExecute        = false,
                    CreateNoWindow         = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError  = true
                },
                EnableRaisingEvents = true
            };

            process.Exited             += delegate { exited.TrySetResult(true); };
            process.OutputDataReceived += OutputDataReceivedHandler;
            process.ErrorDataReceived  += ErrorDataReceivedHandler;

            process.Start();

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            // Waits for the process to exit and for the redirected output and error streams to be fully read within the same timeout.
            if (await WaitAsync(Task.WhenAll(exited.Task, outputClosed.Task, errorClosed.Task), timeout).ConfigureAwait(false))
            {
                return new Result(output.ToString(), error.ToString(), process.ExitCode);
            }

            process.CancelOutputRead();
            process.CancelErrorRead();

            try
            {
#if NET5_0_OR_GREATER
                process.Kill(entireProcessTree: true);
#else
                process.Kill();
#endif
            }
            catch (Exception e) when (e is InvalidOperationException or Win32Exception or AggregateException)
            {
                // Best effort: the process may have already exited or may not be accessible.
            }

            await WaitAsync(exited.Task, KillTimeout).ConfigureAwait(false);

            throw new TimeoutException($"LPRun timed out after {timeout}.");

            // LPRun options must precede the script path; arguments after it are passed to the script.
            string GetArguments() =>
                $@"-fx={FrameworkInfo.Version.Major}.{FrameworkInfo.Version.Minor} {string.Join(' ', commandLineOptions)} ""{GetFullPath(linqFile)}""";

            void OutputDataReceivedHandler(object _, DataReceivedEventArgs e)
            {
                if (e.Data is null)
                {
                    outputClosed.TrySetResult(true);
                    return;
                }

                output.AppendLine(e.Data);
            }

            void ErrorDataReceivedHandler(object _, DataReceivedEventArgs e)
            {
                var data = e.Data;

                if (data is null)
                {
                    errorClosed.TrySetResult(true);
                    return;
                }

                if (Array.TrueForAll(IgnoredErrorMessages, message => !data.StartsWith(message, StringComparison.Ordinal)))
                {
                    error.AppendLine(data);
                }
            }

            async Task<bool> WaitAsync(Task task, TimeSpan waitTimeout)
            {
                if (asSync)
                {
                    return task.Wait(waitTimeout);
                }

                using var cancellationTokenSource = new CancellationTokenSource();

                var completedTask = await Task.WhenAny(task, Task.Delay(waitTimeout, cancellationTokenSource.Token)).ConfigureAwait(false);

                cancellationTokenSource.Cancel();

                return completedTask == task;
            }
        }
    }
}
