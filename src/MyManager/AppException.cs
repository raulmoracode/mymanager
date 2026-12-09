namespace MyManager;

/// <summary>An expected failure with a console-friendly message and a documented exit code.</summary>
internal sealed class AppException : Exception
{
    public AppException(string message, int exitCode)
        : base(message)
    {
        ExitCode = exitCode;
    }

    public int ExitCode { get; }
}

internal static class ExitCodes
{
    public const int Success = 0;
    public const int Usage = 1;
    public const int Failure = 2;
    public const int EnvironmentError = 3;
}
