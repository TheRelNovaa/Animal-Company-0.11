namespace SpatialSys.CommandLib
{
	public class ConditionalCommand : Command
	{
		private CommandCondition _condition;

		private Command _trueCommand;

		private Command _falseCommand;

		private Command _selectedCommand;

		public ConditionalCommand(CommandCondition condition, Command trueCommand, Command falseCommand)
			: this(condition.Method.Name, condition, trueCommand, falseCommand)
		{
		}

		public ConditionalCommand(string identifier, CommandCondition condition, Command trueCommand, Command falseCommand)
			: base(identifier)
		{
			_condition = condition;
			_trueCommand = trueCommand;
			_falseCommand = falseCommand;
			if (trueCommand != null)
			{
				trueCommand._parentCommand = this;
			}
			if (falseCommand != null)
			{
				falseCommand._parentCommand = this;
			}
		}

		protected override void Start()
		{
			_selectedCommand = _condition() ? _trueCommand : _falseCommand;
		}

		protected override bool UpdateInternal(float deltaTime)
		{
			return _selectedCommand == null || _selectedCommand.Update(deltaTime);
		}

		public override string ToString()
		{
			return string.Format("{0}[identifier={1}, conditionDelegate={2}, trueCommand={3}, falseCommand={4}]", "ConditionalCommand", identifier, _condition.Method.Name, _trueCommand, _falseCommand);
		}
	}
}
