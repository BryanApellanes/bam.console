namespace Bam.Console;

/// <summary>What running the command-line switches did (bam.console#5).</summary>
/// <param name="Executed">Whether any switch named a command that ran.</param>
/// <param name="Failed">Whether any of those commands threw.</param>
public sealed record ConsoleSwitchRun(bool Executed, bool Failed)
{
    /// <summary>The process exit code: 1 when a command threw, otherwise 0.</summary>
    public int ExitCode => Failed ? 1 : 0;
}
