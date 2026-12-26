using System.Reflection;
using Bam.Test;

namespace Bam.Console.Tests.TestClasses;

[UnitTestMenu("CommandLineArgumentsConsoleMethodParameterProvider should", "clmpp")]
public class CommandLineArgumentsConsoleMethodParameterProviderShould : UnitTestMenuContainer
{
    private static readonly ArgumentFormatOptions DoubleDashEquals = new("--", '=');

    [UnitTest]
    public void KeepEachGivenValueOnTheParameterItNames()
    {
        When.A<BindingScenario>("binds given arguments to the parameters they name when optional ones are left out (bam.console#14)", (scenario) =>
            {
                object?[] full = Bind(nameof(Commands.Call), "--tool=directory_list", "--args=path=notes", "--server=https://mcp.test/mcp");
                object?[] noArgs = Bind(nameof(Commands.Call), "--tool=directory_list", "--server=https://mcp.test/mcp");
                object?[] onlyTool = Bind(nameof(Commands.Call), "--tool=directory_list");
                object?[] none = Bind(nameof(Commands.Tools));
                return new BindingOutcome(full, noArgs, onlyTool, none);
            })
            .TheTest
            .ShouldPass<BindingOutcome>((because, outcome) =>
            {
                because.ItsTrue("a full set binds in order", outcome.Full.Length == 3 && (string?)outcome.Full[0] == "directory_list" && (string?)outcome.Full[1] == "path=notes" && (string?)outcome.Full[2] == "https://mcp.test/mcp");
                because.ItsTrue("a left-out optional argument in the middle is null and the rest stay put", outcome.NoArgs.Length == 3 && (string?)outcome.NoArgs[0] == "directory_list" && outcome.NoArgs[1] is null && (string?)outcome.NoArgs[2] == "https://mcp.test/mcp");
                because.ItsTrue("only the required argument given", outcome.OnlyTool.Length == 3 && (string?)outcome.OnlyTool[0] == "directory_list" && outcome.OnlyTool[1] is null && outcome.OnlyTool[2] is null);
                because.ItsTrue("an optional-only method with nothing given gets one null per parameter", outcome.None.Length == 1 && outcome.None[0] is null);
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void UseWhatTheSignatureSaysForLeftOutArguments()
    {
        When.A<BindingScenario>("gives a left-out argument its declared default, null when declared nullable, false for a bool", (scenario) =>
            {
                object?[] values = Bind(nameof(Commands.Defaults));
                MethodInfo method = typeof(Commands).GetMethod(nameof(Commands.Defaults))!;
                string invoked = (string)method.Invoke(new Commands(), values)!;
                return new DefaultsOutcome(values, invoked);
            })
            .TheTest
            .ShouldPass<DefaultsOutcome>((because, outcome) =>
            {
                because.ItsTrue("one value per parameter", outcome.Values.Length == 6);
                because.ItsTrue("a bool flag is false", outcome.Values[0] is bool force && !force);
                because.ItsTrue("a nullable reference type is null", outcome.Values[1] is null);
                because.ItsTrue("a nullable value type is null", outcome.Values[2] is null);
                because.ItsTrue("a declared default is used", (string?)outcome.Values[3] == "mcp:read");
                because.ItsTrue("a declared null default is null", outcome.Values[4] is null);
                because.ItsTrue($"a nullable enum's declared default is the enum value ({outcome.Values[5]?.GetType().Name})", outcome.Values[5] is Shade shade && shade == Shade.Dark);
                because.ItsTrue($"and the method can be invoked with them ({outcome.Invoked})", outcome.Invoked == "False|||mcp:read||Dark");
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void RefuseACallMissingARequiredArgument()
    {
        When.A<BindingScenario>("refuses a call whose required arguments are left out, naming them, typo or not", (scenario) =>
            {
                string missing = Refusal(nameof(Commands.Required));
                string typo = Refusal(nameof(Commands.Required), "--tagret=dev", "--count=3");
                return new RefusalOutcome(missing, typo);
            })
            .TheTest
            .ShouldPass<RefusalOutcome>((because, outcome) =>
            {
                because.ItsTrue($"both required arguments are named ({outcome.Missing})", outcome.Missing == "Required needs the target argument, the count argument.");
                because.ItsTrue($"a typo leaves the real one missing ({outcome.Typo})", outcome.Typo.Contains("the target argument", StringComparison.Ordinal));
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest(RunSynchronously = true)]
    public void BindThroughConsoleMethodFromTheRegistry()
    {
        When.A<BindingScenario>("binds through ConsoleMethod.Invoke with the provider the registry gives", (scenario) =>
            {
                IParsedArguments saved = BamConsoleContext.Current.Arguments;
                try
                {
                    string[] args = new[] { "--server=https://mcp.test/mcp", "--tool=file_read" };
                    BamConsoleContext.Current.Arguments = new ParsedArguments(DoubleDashEquals, args, ArgumentInfo.FromArgs(DoubleDashEquals, args));
                    Commands commands = new Commands();
                    MethodInfo method = typeof(Commands).GetMethod(nameof(Commands.Call))!;
                    ConsoleMethod consoleMethod = new ConsoleMethod(method, new ConsoleCommandAttribute("call"), commands);
                    string invoked = (string)consoleMethod.Invoke()!;
                    return new RegistryOutcome(consoleMethod.ParameterProvider?.GetType().Name ?? "none", invoked);
                }
                finally
                {
                    BamConsoleContext.Current.Arguments = saved;
                }
            })
            .TheTest
            .ShouldPass<RegistryOutcome>((because, outcome) =>
            {
                because.ItsTrue($"the registry gives this provider ({outcome.Provider})", outcome.Provider == nameof(CommandLineArgumentsConsoleMethodParameterProvider));
                because.ItsTrue($"and the call binds by name ({outcome.Invoked})", outcome.Invoked == "file_read||https://mcp.test/mcp");
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    private static object?[] Bind(string methodName, params string[] args)
    {
        ParsedArguments arguments = new ParsedArguments(DoubleDashEquals, args, ArgumentInfo.FromArgs(DoubleDashEquals, args));
        MethodInfo method = typeof(Commands).GetMethod(methodName)!;
        return new CommandLineArgumentsConsoleMethodParameterProvider(arguments).GetMethodParameters(method)!;
    }

    private static string Refusal(string methodName, params string[] args)
    {
        try
        {
            Bind(methodName, args);
            return "bound";
        }
        catch (ArgumentException ex)
        {
            return ex.Message;
        }
    }

    public sealed class BindingScenario
    {
    }

    public enum Shade
    {
        Light,
        Dark
    }

    public sealed class Commands
    {
        public string Call(string tool, string? args, string? server)
        {
            return $"{tool}|{args}|{server}";
        }

        public void Tools(string? server)
        {
        }

        public void Required(string target, int count)
        {
        }

        public string Defaults(bool force, string? name, int? limit, string scope = "mcp:read", int? depth = null, Shade? shade = Shade.Dark)
        {
            return $"{force}|{name}|{limit}|{scope}|{depth}|{shade}";
        }
    }

    private sealed record BindingOutcome(object?[] Full, object?[] NoArgs, object?[] OnlyTool, object?[] None);

    private sealed record DefaultsOutcome(object?[] Values, string Invoked);

    private sealed record RefusalOutcome(string Missing, string Typo);

    private sealed record RegistryOutcome(string Provider, string Invoked);
}
