using System.Reflection;

namespace Bam.Console;

/// <summary>
/// Provides method parameters by matching method parameter names to command line arguments, from the current
/// <see cref="BamConsoleContext"/> or from arguments given to the constructor.
/// </summary>
public class CommandLineArgumentsConsoleMethodParameterProvider : IConsoleMethodParameterProvider
{
    private readonly IParsedArguments? _arguments;

    /// <summary>
    /// Makes a provider that reads the current <see cref="BamConsoleContext"/>'s parsed arguments.
    /// </summary>
    public CommandLineArgumentsConsoleMethodParameterProvider()
    {
    }

    /// <summary>
    /// Makes a provider that reads the given parsed arguments.
    /// </summary>
    /// <param name="arguments">The parsed arguments.</param>
    public CommandLineArgumentsConsoleMethodParameterProvider(IParsedArguments arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        _arguments = arguments;
    }

    /// <summary>
    /// Gets one value per parameter, in order, by looking up each parameter's name in the parsed arguments, so the values
    /// that were given always land on the parameters they name (bam.console#14).  A parameter whose argument wasn't given
    /// gets its declared default, null when it's declared nullable (<c>T?</c>, <c>string?</c>), or false for a bool; any
    /// other left-out parameter is required.
    /// </summary>
    /// <param name="methodInfo">The method whose parameters should be resolved from command line arguments.</param>
    /// <returns>An array with one value for each of the method's parameters.</returns>
    /// <exception cref="ArgumentException">A required argument was left out.</exception>
    public object[]? GetMethodParameters(MethodInfo methodInfo)
    {
        ArgumentNullException.ThrowIfNull(methodInfo);
        IParsedArguments arguments = _arguments ?? BamConsoleContext.Current.Arguments;
        ParameterInfo[] parameters = methodInfo.GetParameters();
        object?[] results = new object?[parameters.Length];
        List<string> required = new List<string>();
        for (int i = 0; i < parameters.Length; i++)
        {
            ParameterInfo parameterInfo = parameters[i];
            if (parameterInfo.Name != null && arguments.Contains(parameterInfo.Name))
            {
                results[i] = arguments[parameterInfo.Name];
            }
            else if (TryGetLeftOutValue(parameterInfo, out object? value))
            {
                results[i] = value;
            }
            else
            {
                required.Add(parameterInfo.Name ?? $"#{i + 1}");
            }
        }

        if (required.Count > 0)
        {
            throw new ArgumentException($"{methodInfo.Name} needs {string.Join(", ", required.Select(name => "the " + name + " argument"))}.");
        }

        return results!;
    }

    // A left-out option is optional only when the signature says so: a declared default, a nullable type
    // (T? or string?), or a bool flag (false).  Anything else is required.  The twin of this rule is
    // bam.command's FileBrokeredCommandArgumentProvider; keep the two alike.
    private static bool TryGetLeftOutValue(ParameterInfo parameter, out object? value)
    {
        Type type = parameter.ParameterType;
        Type? underlying = Nullable.GetUnderlyingType(type);
        if (parameter.HasDefaultValue)
        {
            value = parameter.DefaultValue;
            Type target = underlying ?? type;
            if (value != null && target.IsEnum && !target.IsInstanceOfType(value))
            {
                // A nullable enum's declared default comes back as its underlying number.
                value = Enum.ToObject(target, value);
            }

            return true;
        }

        value = null;
        if (underlying != null)
        {
            return true;
        }

        if (type == typeof(bool))
        {
            value = false;
            return true;
        }

        return !type.IsValueType && new NullabilityInfoContext().Create(parameter).WriteState == NullabilityState.Nullable;
    }
}
