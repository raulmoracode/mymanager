using Spectre.Console;

namespace MyManager;

/// <summary>Console output for the CLI, styled with Spectre.Console. Errors stay on stderr.</summary>
internal static class Ui
{
    private static readonly IAnsiConsole ErrorConsole = AnsiConsole.Create(new AnsiConsoleSettings
    {
        Out = new AnsiConsoleOutput(Console.Error),
    });

    public static void Info(string message) =>
        AnsiConsole.MarkupLine($"[grey]{Markup.Escape(message)}[/]");

    public static void Success(string message) =>
        AnsiConsole.MarkupLine($"[green]{Markup.Escape(message)}[/]");

    public static void Note(string message) =>
        AnsiConsole.MarkupLine($"[blue]note:[/] {Markup.Escape(message)}");

    public static void Warning(string message) =>
        AnsiConsole.MarkupLine($"[yellow]warning:[/] {Markup.Escape(message)}");

    public static void Error(string message) =>
        ErrorConsole.MarkupLine($"[red]error:[/] {Markup.Escape(message)}");

    /// <summary>Writes an external tool's diagnostic to stderr without reinterpreting it.</summary>
    public static void ExternalError(string message) =>
        ErrorConsole.MarkupLine(Markup.Escape(message));

    public static void Result(bool succeeded) =>
        AnsiConsole.MarkupLine(succeeded ? "      [green]ok[/]" : "      [red]failed[/]");
}
