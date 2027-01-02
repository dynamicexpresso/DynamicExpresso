namespace DynamicExpressoWebShell.Services;

public record CommandEvent(string Expression, DateTime Time);

public sealed class CommandsHistory
{
	private readonly Queue<CommandEvent> _commands = new();

	public long Count { get; private set; }

	internal void Record(string expression)
	{
		Count++;
		if (_commands.Count == WebShell.HistoryLimit)
			_commands.Dequeue();

		_commands.Enqueue(new CommandEvent(expression, DateTime.UtcNow));
	}

	public CommandEvent[] GetLastCommands() => _commands.ToArray();

	public void Clear() => _commands.Clear();
}
