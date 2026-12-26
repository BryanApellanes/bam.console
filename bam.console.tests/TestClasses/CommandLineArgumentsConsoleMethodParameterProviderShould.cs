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
        When.A<BindingScenario>("binds given options to the parameters they name when others are left out (bam.console#14)", (scenario) =>
            {
                object?[] full = Bind(nameof(Commands.Call), "--tool=directory_list", "--args=path=notes", "--server=https://mcp.test/mcp");
                object?[] noTool = Bind(nameof(Commands.Call), "--args=path=notes", "--server=https://mcp.test/mcp");
                object?[] onlyServer = Bind(nameof(Commands.Call), "--server=https://mcp.test/mcp");
                object?[] none = Bind(nameof(Commands.Tools));
                return new BindingOutcome(full, noTool, onlyServer, none);
            })
            .TheTest
            .ShouldPass<BindingOutcome>((because, outcome) =>
            {
                because.ItsTrue("a full set binds in order", outcome.Full.Length == 3 && (string?)outcome.Full[0] == "directory_list" && (string?)outcome.Full[1] == "path=notes" && (string?)outcome.Full[2] == "https://mcp.test/mcp");
                because.ItsTrue("a left-out first option is null and the rest stay put", outcome.NoTool.Length == 3 && outcome.NoTool[0] is null && (string?)outcome.NoTool[1] == "path=notes" && (string?)outcome.NoTool[2] == "https://mcp.test/mcp");
                because.ItsTrue("only the last option given still lands last", outcome.OnlyServer.Length == 3 && outcome.OnlyServer[0] is null && outcome.OnlyServer[1] is null && (string?)outcome.OnlyServer[2] == "https://mcp.test/mcp");
                because.ItsTrue("a command with no options given gets one null per parameter", outcome.None.Length == 1 && outcome.None[0] is null);
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void UseDeclaredDefaultsAndTypeDefaultsForLeftOutOptions()
    {
        When.A<BindingScenario>("gives a left-out option its declared default, null for a nullable type, and the type's default otherwise", (scenario) =>
            {
                object?[] values = Bind(nameof(Commands.Defaults));
                MethodInfo method = typeof(Commands).GetMethod(nameof(Commands.Defaults))!;
                string invoked = (string)method.Invoke(new Commands(), values)!;
                return new DefaultsOutcome(values, invoked);
            })
            .TheTest
            .ShouldPass<DefaultsOutcome>((because, outcome) =>
            {
                because.ItsTrue("one value per parameter", outcome.Values.Length == 5);
                because.ItsTrue("a value type with no default gets its type's default", outcome.Values[0] is int number && number == 0);
                because.ItsTrue("a reference type with no default is null", outcome.Values[1] is null);
                because.ItsTrue("a nullable value type with no default is null", outcome.Values[2] is null);
                because.ItsTrue("a declared default is used", (string?)outcome.Values[3] == "mcp:read");
                because.ItsTrue("a declared null default is null", outcome.Values[4] is null);
                because.ItsTrue($"and the method can be invoked with them ({outcome.Invoked})", outcome.Invoked == "0|||mcp:read|");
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

    public sealed class BindingScenario
    {
    }

    public sealed class Commands
    {
        public void Call(string tool, string args, string server)
        {
        }

        public void Tools(string server)
        {
        }

        public string Defaults(int count, string? name, int? limit, string scope = "mcp:read", int? depth = null)
        {
            return $"{count}|{name}|{limit}|{scope}|{depth}";
        }
    }

    private sealed record BindingOutcome(object?[] Full, object?[] NoTool, object?[] OnlyServer, object?[] None);

    private sealed record DefaultsOutcome(object?[] Values, string Invoked);
}
