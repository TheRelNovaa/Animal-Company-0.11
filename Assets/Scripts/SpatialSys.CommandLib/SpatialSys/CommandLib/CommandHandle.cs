using System;

namespace SpatialSys.CommandLib
{
	public class CommandHandle
	{
		private static CommandHandle _DEFAULT = new CommandHandle(null);

		private WeakReference<Command> _commandRef;

		public static CommandHandle Default => _DEFAULT;

		public Command command => _commandRef.TryGetTarget(out Command target) ? target : null;

		public bool hasStarted => command == null || command.hasStarted;

		public bool hasFinalized => command == null || command.hasFinalized;

		public CommandHandle(Command command)
		{
			_commandRef = new WeakReference<Command>(command);
		}

		public void Cancel()
		{
			command?.Cancel();
		}
	}
}
