using System.Diagnostics;
using System.Reflection;
using Bam.Logging;
using Bam.Test;

namespace Bam.Console.Tests.TestClasses;

/// <summary>
/// The exit code a command-line switch leaves (bam.console#5): a command that throws makes the run fail, so the process
/// exits 1 instead of reporting success.
/// </summary>
[UnitTestMenu("SwitchExitCodeShould", "sec")]
public class SwitchExitCodeShould : UnitTestMenuContainer
{
    [UnitTest]
    public void FailTheRunWhenASwitchsCommandThrows()
    {
        When.A<SwitchExitCodeShould>("runs a switch whose command throws, one that runs cleanly, both together, and one that names no command",
            () => this,
            _ =>
            {
                using QuietLogger logger = new QuietLogger();
                Assembly assembly = typeof(SwitchExitCodeShould).Assembly;
                SwitchCommands.Ran = 0;
                ConsoleSwitchRun throwing = BamConsoleContext.RunSwitches(assembly, logger, Parse("--switchThatThrowsForTests"));
                ConsoleSwitchRun clean = BamConsoleContext.RunSwitches(assembly, logger, Parse("--switchThatRunsForTests"));
                int ranAlone = SwitchCommands.Ran;
                ConsoleSwitchRun both = BamConsoleContext.RunSwitches(assembly, logger, Parse("--switchThatThrowsForTests", "--switchThatRunsForTests"));
                int ranWithFailure = SwitchCommands.Ran - ranAlone;
                ConsoleSwitchRun none = BamConsoleContext.RunSwitches(assembly, logger, Parse("--noCommandHasThisName"));
                return new SwitchOutcome(throwing, clean, both, none, ranAlone, ranWithFailure);
            })
            .TheTest
            .ShouldPass<SwitchOutcome>((because, outcome) =>
            {
                because.ItsTrue($"a command that throws fails the run, exit code 1 ({outcome.Throwing})", outcome.Throwing is { Executed: true, Failed: true, ExitCode: 1 });
                because.ItsTrue($"a clean command exits 0 ({outcome.Clean})", outcome.Clean is { Executed: true, Failed: false, ExitCode: 0 } && outcome.RanAlone == 1);
                because.ItsTrue($"with both, the clean one still runs and the run still fails ({outcome.Both})", outcome.Both is { Executed: true, Failed: true, ExitCode: 1 } && outcome.RanWithFailure == 1);
                because.ItsTrue($"a switch that names no command runs nothing ({outcome.None})", outcome.None is { Executed: false, Failed: false });
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void ExitWithTheRunsCodeFromTheProcess()
    {
        When.A<SwitchExitCodeShould>("starts this test host as a process with a switch whose command throws, one that runs cleanly, and both",
            () => this,
            _ => new ProcessOutcome(
                ExitCodeOf("--switchThatThrowsForTests"),
                ExitCodeOf("--switchThatRunsForTests"),
                ExitCodeOf("--switchThatThrowsForTests --switchThatRunsForTests")))
            .TheTest
            .ShouldPass<ProcessOutcome>((because, outcome) =>
            {
                because.ItsTrue($"a command that throws exits 1 ({outcome.Throwing})", outcome.Throwing == 1);
                because.ItsTrue($"a clean command exits 0 ({outcome.Clean})", outcome.Clean == 0);
                because.ItsTrue($"a throwing command among others still exits 1 ({outcome.Both})", outcome.Both == 1);
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    // Runs this test assembly's own host (Program -> BamConsoleContext.StaticMain -> the shared ExitAfterSwitches) and
    // returns its exit code, or -1 when it doesn't finish in time.
    private static int ExitCodeOf(string switches)
    {
        ProcessStartInfo start = new ProcessStartInfo("dotnet", $"\"{typeof(SwitchExitCodeShould).Assembly.Location}\" {switches}")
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
            return -1;
        }

        Task.WaitAll(output, error);
        return process.ExitCode;
    }

    private static ParsedArguments Parse(params string[] args)
    {
        ArgumentFormatOptions options = new ArgumentFormatOptions("--", '=');
        return new ParsedArguments(options, args, ArgumentInfo.FromArgs(options, args));
    }

    private sealed record ProcessOutcome(int Throwing, int Clean, int Both);

    private sealed record SwitchOutcome(ConsoleSwitchRun Throwing, ConsoleSwitchRun Clean, ConsoleSwitchRun Both, ConsoleSwitchRun None, int RanAlone, int RanWithFailure);

    private sealed class QuietLogger : Logger, IDisposable
    {
        public override void CommitLogEvent(LogEvent logEvent)
        {
        }

        public void Dispose() => StopLoggingThread();
    }
}

/// <summary>Commands for <see cref="SwitchExitCodeShould"/>; their names are unlikely to match any other test's switch.</summary>
public class SwitchCommands
{
    public static int Ran;

    [ConsoleCommand]
    public void SwitchThatThrowsForTests()
    {
        throw new InvalidOperationException("This command fails on purpose.");
    }

    [ConsoleCommand]
    public void SwitchThatRunsForTests()
    {
        Ran++;
    }
}
