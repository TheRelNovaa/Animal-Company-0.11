namespace SpatialSys.CommandLib
{
	public class WaitUntilCommand : Command
	{
		private float _elapsedTime;

		private CommandConditionEval _commandDelegate;

		public WaitUntilCommand(CommandConditionEval commandDelegate)
			: this("WaitUntilCommand", commandDelegate)
		{
		}

		public WaitUntilCommand(string identifier, CommandConditionEval commandDelegate)
			: base(identifier)
		{
			_elapsedTime = 0f;
			_commandDelegate = commandDelegate;
		}

		protected override bool UpdateInternal(float deltaTime)
		{
			_elapsedTime += deltaTime;
			return _commandDelegate(_elapsedTime);
		}

		public override string ToString()
		{
			return string.Format("{0}[identifier={1}, delegate={2}, elapsedTime={3}]", "WaitUntilCommand", identifier, _commandDelegate.Method.Name, _elapsedTime);
		}
	}
}
