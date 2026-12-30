using System.Linq;
using System.Collections.Generic;

namespace SpatialSys.CommandLib
{
	public class RequireCommand : Command
	{
		private CommandCondition _condition;

		private bool _conditionResult;

		private Queue<Command> _queue;

		internal override IEnumerable<Command> _childCommands => _queue;

		public RequireCommand(CommandCondition condition, params Command[] commands)
			: this(condition.Method.Name, condition, commands)
		{
		}

		public RequireCommand(string identifier, CommandCondition condition, params Command[] commands)
			: base(identifier)
		{
			_condition = condition;
			_queue = new Queue<Command>();
			foreach (Command command in commands)
			{
				if (command != null)
				{
					command._parentCommand = this;
					_queue.Enqueue(command);
				}
			}
		}

		protected override void Start()
		{
			_conditionResult = _condition();
		}

		protected override bool UpdateInternal(float deltaTime)
		{
			if (!_conditionResult)
			{
				return true;
			}
			while (_queue.Count > 0 && _queue.Peek().Update(deltaTime))
			{
				_queue.Dequeue();
			}
			return _queue.Count <= 0;
		}

		public override string ToString()
		{
			return "RequireCommand[identifier=" + identifier + ", condition=" + _condition.Method.Name + ", queue=[" + string.Join(", ", _queue.Select(c => c.ToString().ToArray())) + "]]";
		}
	}
}
