using System.Text.Json;
using System.Text.RegularExpressions;
using DynamicExpresso;

namespace DynamicExpressoWebShell.Services;

public sealed class WebShell
{
	public const int HistoryLimit = 50;
	public const int ExpressionLimit = 200;
	public static string Version => typeof(Interpreter).Assembly.GetName().Version!.ToString(3);

	private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
	private readonly CommandsHistory _commands = new();
	private readonly Interpreter _interpreter;
	private readonly HashSet<string> _reservedNames;

	public WebShell()
	{
		_interpreter = new Interpreter().SetVariable("Commands", _commands);
		_reservedNames = _interpreter.Identifiers.Select(i => i.Name)
			.Concat(_interpreter.ReferencedTypes.Select(t => t.Name))
			.Concat(LanguageConstants.ReservedKeywords)
			.ToHashSet();
	}

	public (bool Success, string Result) Eval(string expression)
	{
		if (string.IsNullOrWhiteSpace(expression))
			return (false, "Enter an expression.");
		if (expression.Length > ExpressionLimit)
			return (false, $"Use at most {ExpressionLimit} characters.");

		_commands.Record(expression);
		try
		{
			// Only intercept a leading name = expression, not == or =>.
			var assignment = Regex.Match(expression, @"^\s*([A-Za-z_][A-Za-z_0-9]*)\s*=(?![=>])");
			var name = assignment.Groups[1].Value;
			if (assignment.Success && _reservedNames.Contains(name))
				return (false, $"'{name}' is reserved.");

			var source = expression[assignment.Length..];
			if (string.IsNullOrWhiteSpace(source))
				return (false, "Enter a value after '='.");

			var value = _interpreter.Eval(source);
			if (assignment.Success)
				_interpreter.SetVariable(name, value);

			return (true, FormatResult(value));
		}
		catch (Exception error)
		{
			return (false, error.Message);
		}
	}

	private static string FormatResult(object? value)
	{
		try
		{
			var json = JsonSerializer.Serialize(value, JsonOptions);
			return json.Length > 32768 ? json[..32768] + "… (truncated)" : json;
		}
		catch (Exception error) when (error is NotSupportedException or JsonException or ArgumentException)
		{
			return $"[{value?.GetType().Name}: JSON preview unavailable]";
		}
	}
}
