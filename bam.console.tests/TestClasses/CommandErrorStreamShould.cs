using System.Diagnostics;
using System.Reflection;
using Bam.Shell;
using Bam.Test;

namespace Bam.Console.Tests.TestClasses;

/// <summary>
/// Stream routing for failed commands (bam.console#17): failed commands and exceptions write to stderr and leave stdout
/// untouched, while successful command output continues to write to stdout.
/// </summary>
[UnitTestMenu("CommandErrorStreamShould", "ces")]
public class CommandErrorStreamShould : UnitTestMenuContainer
{
    [UnitTest]
    public void RouteExceptionReporterOutputToStderrOnly()
    {
        When.A<ConsoleExceptionReporter>("reports a failed command exception while stdout and stderr are captured",
            () => new ConsoleExceptionReporter(),
            reporter => CaptureStreams(() =>
            {
                Exception thrown = MakeThrownException("Refused to overwrite existing signing key.");
                reporter.ReportException("desk key create failed.", thrown);
            }))
            .TheTest
            .ShouldPass<CapturedStreams>((because, streams) =>
            {
                because.ItsTrue($"nothing was written to stdout ({streams.Stdout})", streams.Stdout.Length == 0);
                because.ItsTrue("the failure context reaches stderr", streams.Stderr.Contains("desk key create failed.", StringComparison.Ordinal));
                because.ItsTrue("the exception message reaches stderr", streams.Stderr.Contains("Refused to overwrite existing signing key.", StringComparison.Ordinal));
                because.ItsTrue("the stack trace reaches stderr", streams.Stderr.Contains(nameof(MakeThrownException), StringComparison.Ordinal));
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void RouteFailedInputAndMenuResultsToStderrAndKeepSuccessOnStdout()
    {
        When.A<ConsoleInputCommandResultRenderer>("renders failed and successful input-command and menu-item results",
            () => new ConsoleInputCommandResultRenderer(),
            inputRenderer =>
            {
                ConsoleMenuItemRunResultRenderer menuRenderer = new ConsoleMenuItemRunResultRenderer();
                Exception thrown = MakeThrownException("Key already exists for lane client.");

                CapturedStreams failedInput = CaptureStreams(() =>
                {
                    InputCommandResult failure = new InputCommandResult
                    {
                        InputName = "key create",
                        Exception = thrown
                    };
                    inputRenderer.RenderInputCommandResult(failure);
                });

                CapturedStreams succeededInput = CaptureStreams(() =>
                {
                    InputCommandResult success = new InputCommandResult
                    {
                        InputName = "key show",
                        InvocationResult = "{\"lane\":\"client\"}"
                    };
                    inputRenderer.RenderInputCommandResult(success);
                });

                CapturedStreams failedMenu = CaptureStreams(() =>
                {
                    StubMenuItemRunResult failure = new StubMenuItemRunResult(
                        new StubMenuItem("desk key create"),
                        false,
                        thrown);
                    menuRenderer.RenderMenuItemRunResult(failure);
                });

                CapturedStreams succeededMenu = CaptureStreams(() =>
                {
                    StubMenuItemRunResult success = new StubMenuItemRunResult(
                        new StubMenuItem("desk key show"),
                        true,
                        null);
                    menuRenderer.RenderMenuItemRunResult(success);
                });

                return new RendererStreamsOutcome(failedInput, succeededInput, failedMenu, succeededMenu);
            })
            .TheTest
            .ShouldPass<RendererStreamsOutcome>((because, outcome) =>
            {
                because.ItsTrue($"a failed input command writes nothing to stdout ({outcome.FailedInput.Stdout})",
                    outcome.FailedInput.Stdout.Length == 0);
                because.ItsTrue("a failed input command writes its banner, message, and exception to stderr",
                    outcome.FailedInput.Stderr.Contains("'key create'", StringComparison.Ordinal)
                    && outcome.FailedInput.Stderr.Contains("failed", StringComparison.Ordinal)
                    && outcome.FailedInput.Stderr.Contains("Key already exists for lane client.", StringComparison.Ordinal));
                because.ItsTrue("a successful input command still writes to stdout and nothing to stderr",
                    outcome.SucceededInput.Stdout.Contains("'key show'", StringComparison.Ordinal)
                    && outcome.SucceededInput.Stdout.Contains("succeeded", StringComparison.Ordinal)
                    && outcome.SucceededInput.Stderr.Length == 0);
                because.ItsTrue($"a failed menu item writes nothing to stdout ({outcome.FailedMenu.Stdout})",
                    outcome.FailedMenu.Stdout.Length == 0);
                because.ItsTrue("a failed menu item writes failure and exception details to stderr",
                    outcome.FailedMenu.Stderr.Contains("desk key create failed", StringComparison.Ordinal)
                    && outcome.FailedMenu.Stderr.Contains("Key already exists for lane client.", StringComparison.Ordinal));
                because.ItsTrue("a successful menu item still writes to stdout and nothing to stderr",
                    outcome.SucceededMenu.Stdout.Contains("desk key show succeeded", StringComparison.Ordinal)
                    && outcome.SucceededMenu.Stderr.Length == 0);
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void KeepStdoutEmptyAndExitNonZeroWhenProcessCommandThrows()
    {
        When.A<CommandErrorStreamShould>("runs the test host process with a throwing switch",
            () => this,
            _ => RunProcess("--switchThatThrowsForTests"))
            .TheTest
            .ShouldPass<ProcessStreamsOutcome>((because, outcome) =>
            {
                because.ItsTrue($"the process exits 1 ({outcome.ExitCode})", outcome.ExitCode == 1);
                because.ItsTrue($"nothing was written to stdout ({outcome.Stdout})", outcome.Stdout.Length == 0);
                because.ItsTrue($"the error message reached stderr ({outcome.Stderr})",
                    outcome.Stderr.Contains("This command fails on purpose.", StringComparison.Ordinal));
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    private static Exception MakeThrownException(string message)
    {
        try
        {
            throw new InvalidOperationException(message);
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    private static CapturedStreams CaptureStreams(Action action)
    {
        TextWriter originalOut = System.Console.Out;
        TextWriter originalError = System.Console.Error;
        using StringWriter capturedOut = new StringWriter();
        using StringWriter capturedError = new StringWriter();
        try
        {
            System.Console.SetOut(capturedOut);
            System.Console.SetError(capturedError);
            action();
            capturedOut.Flush();
            capturedError.Flush();
            return new CapturedStreams(capturedOut.ToString(), capturedError.ToString());
        }
        finally
        {
            System.Console.SetOut(originalOut);
            System.Console.SetError(originalError);
        }
    }

    private static ProcessStreamsOutcome RunProcess(string switches)
    {
        ProcessStartInfo start = new ProcessStartInfo("dotnet", $"\"{typeof(CommandErrorStreamShould).Assembly.Location}\" {switches}")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            WorkingDirectory = AppContext.BaseDirectory,
        };
        start.Environment["BAM_ARG_STYLE"] = "Posix";
        using Process process = Process.Start(start)!;
        process.StandardInput.Close();
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(TimeSpan.FromSeconds(60)))
        {
            process.Kill(true);
            return new ProcessStreamsOutcome(-1, string.Empty, "Timed out");
        }

        Task.WaitAll(output, error);
        return new ProcessStreamsOutcome(process.ExitCode, output.Result, error.Result);
    }

    private sealed record CapturedStreams(string Stdout, string Stderr);

    private sealed record RendererStreamsOutcome(
        CapturedStreams FailedInput,
        CapturedStreams SucceededInput,
        CapturedStreams FailedMenu,
        CapturedStreams SucceededMenu);

    private sealed record ProcessStreamsOutcome(int ExitCode, string Stdout, string Stderr);

    private sealed class StubMenuItem : IMenuItem
    {
        public StubMenuItem(string displayName)
        {
            Instance = this;
            DisplayName = displayName;
            Selector = displayName;
            AttributeType = typeof(MenuItemAttribute);
            MethodInfo = typeof(StubMenuItem).GetMethod(nameof(NoOp), BindingFlags.Static | BindingFlags.NonPublic)!;
        }

        public object Instance { get; set; }
        public Attribute? Attribute { get; set; }
        public Type? AttributeType { get; set; }
        public bool Selected { get; set; }
        public string Selector { get; }
        public string DisplayName { get; }
        public MethodInfo MethodInfo { get; }

        private static void NoOp()
        {
        }
    }

    private sealed class StubMenuItemRunResult : IMenuItemRunResult
    {
        public StubMenuItemRunResult(IMenuItem menuItem, bool success, Exception? exception)
        {
            MenuItem = menuItem;
            Success = success;
            Exception = exception;
            Message = exception?.Message;
        }

        public object? Result { get; }
        public IMenuInput? MenuInput => null;
        public IMenuItem? MenuItem { get; }
        public bool Success { get; }
        public string? Message { get; }
        public Exception? Exception { get; }
    }
}
