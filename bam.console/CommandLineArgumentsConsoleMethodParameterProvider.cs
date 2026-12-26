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
    /// Gets one value per parameter, in order, by looking up each parameter's name in the parsed arguments.  A parameter
    /// whose argument wasn't given gets its declared default value when it has one, null when its type allows null,
    /// and its type's default otherwise, so the values that were given always land on the parameters they name
    /// (bam.console#14).
    /// </summary>
    /// <param name="methodInfo">The method whose parameters should be resolved from command line arguments.</param>
    /// <returns>An array with one value for each of the method's parameters.</returns>
    public object[]? GetMethodParameters(MethodInfo methodInfo)
    {
        ArgumentNullException.ThrowIfNull(methodInfo);
        IParsedArguments arguments = _arguments ?? BamConsoleContext.Current.Arguments;
        ParameterInfo[] parameters = methodInfo.GetParameters();
        object?[] results = new object?[parameters.Length];
        for (int i = 0; i < parameters.Length; i++)
        {
            ParameterInfo parameterInfo = parameters[i];
            if (parameterInfo.Name != null && arguments.Contains(parameterInfo.Name))
            {
                results[i] = arguments[parameterInfo.Name];
            }
            else
            {
                results[i] = Missing(parameterInfo);
            }
        }

        return results!;
    }

    private static object? Missing(ParameterInfo parameterInfo)
    {
        if (parameterInfo.HasDefaultValue)
        {
            return parameterInfo.DefaultValue;
        }

        Type type = parameterInfo.ParameterType;
        return type.IsValueType && Nullable.GetUnderlyingType(type) is null ? Activator.CreateInstance(type) : null;
    }
}
