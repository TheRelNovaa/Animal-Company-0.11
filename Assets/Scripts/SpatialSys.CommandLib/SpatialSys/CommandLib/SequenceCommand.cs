using System.Linq;
using System.Collections.Generic;

namespace SpatialSys.CommandLib
{
	public class SequenceCommand : Command
	{
		private Queue<Command> _queue;

		internal override IEnumerable<Command> _childCommands => _queue;

		public SequenceCommand(params Command[] commands)
			: this("SequenceCommand", commands)
		{
		}

		public SequenceCommand(string identifier, params Command[] commands)
			: base(identifier)
		{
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

		protected override bool UpdateInternal(float deltaTime)
		{
			while (_queue.Count > 0 && _queue.Peek().Update(deltaTime))
			{
				_queue.Dequeue();
			}
			return _queue.Count == 0;
		}

		public override void Cancel()
		{
			if (!hasFinalized)
			{
				_queue.Peek().Cancel();
			}
			base.Cancel();
		}

		public override string ToString()
		{
			return "SequenceCommand[identifier=" + identifier + ", queue=[" + string.Join(", ", _queue.Select(c => c.ToString())) + "]]";
		}
	}
}
