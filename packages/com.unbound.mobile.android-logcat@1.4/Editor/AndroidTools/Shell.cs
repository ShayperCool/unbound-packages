// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Diagnostics;
using System.Text;

namespace Unity.Android.Logcat
{
    internal struct ShellResult
    {
        internal int ExitCode;
        internal string StdOut;
        internal string StdErr;

        internal bool Succeeded => ExitCode == 0;
    }

    internal static class Shell
    {
        internal static ShellResult RunProcess(string fileName, string arguments, string workingDirectory = null, int timeoutMs = 60000)
        {
            var result = new ShellResult
            {
                ExitCode = -1,
                StdOut = string.Empty,
                StdErr = string.Empty
            };

            if (string.IsNullOrEmpty(fileName))
            {
                result.StdErr = "Executable path is empty.";
                return result;
            }

            var stdoutBuilder = new StringBuilder();
            var stderrBuilder = new StringBuilder();
            var stdoutLock = new object();
            var stderrLock = new object();

            using (var process = new Process())
            {
                process.StartInfo = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments ?? string.Empty,
                    WorkingDirectory = string.IsNullOrEmpty(workingDirectory) ? Environment.CurrentDirectory : workingDirectory,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };

                process.OutputDataReceived += (_, e) =>
                {
                    if (e.Data != null)
                    {
                        lock (stdoutLock)
                            stdoutBuilder.AppendLine(e.Data);
                    }
                };
                process.ErrorDataReceived += (_, e) =>
                {
                    if (e.Data != null)
                    {
                        lock (stderrLock)
                            stderrBuilder.AppendLine(e.Data);
                    }
                };

                try
                {
                    if (!process.Start())
                    {
                        result.StdErr = $"Failed to start process '{fileName}'.";
                        return result;
                    }

                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();

                    if (timeoutMs > 0)
                    {
                        if (!process.WaitForExit(timeoutMs))
                        {
                            try
                            {
                                process.Kill();
                                process.WaitForExit(1000);
                            }
                            catch (Exception ex)
                            {
                                AndroidLogcatInternalLog.Log($"Failed to kill timed-out process '{fileName}': {ex.Message}");
                            }

                            result.ExitCode = -1;
                            lock (stdoutLock)
                                result.StdOut = stdoutBuilder.ToString().TrimEnd('\r', '\n');
                            result.StdErr = $"Process '{fileName}' timed out after {timeoutMs} ms.";
                            return result;
                        }
                        // Ensure asynchronous output streams finish flushing.
                        process.WaitForExit();
                    }
                    else
                    {
                        process.WaitForExit();
                    }

                    result.ExitCode = process.ExitCode;
                    lock (stdoutLock)
                        result.StdOut = stdoutBuilder.ToString().TrimEnd('\r', '\n');
                    lock (stderrLock)
                        result.StdErr = stderrBuilder.ToString().TrimEnd('\r', '\n');
                }
                catch (Exception ex)
                {
                    result.ExitCode = -1;
                    result.StdErr = ex.Message;
                    AndroidLogcatInternalLog.Log($"Process execution error ({fileName}): {ex.Message}");
                }
            }

            return result;
        }

        internal static Process StartStreamingProcess(
            string fileName,
            string arguments,
            DataReceivedEventHandler outputHandler,
            DataReceivedEventHandler errorHandler)
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments ?? string.Empty,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                },
                EnableRaisingEvents = true
            };

            if (outputHandler != null)
                process.OutputDataReceived += outputHandler;
            if (errorHandler != null)
                process.ErrorDataReceived += errorHandler;

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            return process;
        }
    }
}
