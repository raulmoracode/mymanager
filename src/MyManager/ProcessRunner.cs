using System.ComponentModel;
using System.Diagnostics;

namespace MyManager;

internal sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError);

internal interface IProcessRunner
{
    Task<ProcessResult> RunAsync(string fileName, IReadOnlyList<string> arguments, bool captureOutput);
}

internal sealed class ProcessRunner : IProcessRunner
{
    /// <summary>
    /// Runs an external tool to completion. When <paramref name="captureOutput"/> is false the
    /// child inherits this console, so progress output streams live to the user.
    /// </summary>
    public async Task<ProcessResult> RunAsync(string fileName, IReadOnlyList<string> arguments, bool captureOutput)
    {
        var startInfo = new ProcessStartInfo(fileName)
        {
            UseShellExecute = false,
            CreateNoWindow = captureOutput,
            RedirectStandardOutput = captureOutput,
            RedirectStandardError = captureOutput,
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = startInfo };
        try
        {
            process.Start();
        }
        catch (Win32Exception ex)
        {
            throw new AppException($"could not start '{fileName}': {ex.Message}", ExitCodes.EnvironmentError);
        }

        if (!captureOutput)
        {
            await process.WaitForExitAsync();
            return new ProcessResult(process.ExitCode, string.Empty, string.Empty);
        }

        // Start draining both pipes before waiting, otherwise a full pipe can block the child.
        var standardOutput = process.StandardOutput.ReadToEndAsync();
        var standardError = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        return new ProcessResult(process.ExitCode, await standardOutput, await standardError);
    }
}
