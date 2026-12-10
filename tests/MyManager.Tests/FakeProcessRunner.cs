using MyManager;

namespace MyManager.Tests;

internal sealed class FakeProcessRunner : IProcessRunner
{
    private readonly Func<string, IReadOnlyList<string>, bool, ProcessResult> _handler;

    public FakeProcessRunner(Func<string, IReadOnlyList<string>, bool, ProcessResult> handler)
    {
        _handler = handler;
    }

    public List<Invocation> Invocations { get; } = new();

    public Task<ProcessResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        bool captureOutput,
        TimeSpan timeout)
    {
        Invocations.Add(new Invocation(fileName, arguments.ToArray(), captureOutput, timeout));
        return Task.FromResult(_handler(fileName, arguments, captureOutput));
    }

    internal sealed record Invocation(
        string FileName,
        IReadOnlyList<string> Arguments,
        bool CaptureOutput,
        TimeSpan Timeout);
}
