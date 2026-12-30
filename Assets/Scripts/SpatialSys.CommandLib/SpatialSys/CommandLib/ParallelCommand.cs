using System.Linq;
using System.Collections.Generic;

namespace SpatialSys.CommandLib
{
	public class ParallelCommand : Command
	{
		private LinkedList<Command> _commands;

		internal override IEnumerable<Command> _childCommands => _commands;

		public ParallelCommand(params Command[] commands)
			: this("ParallelCommand", commands)
		{
		}

		public ParallelCommand(string identifier, params Command[] commands)
			: base(identifier)
		{
			_commands = new LinkedList<Command>();
			foreach (Command command in commands)
			{
				if (command != null)
				{
					command._parentCommand = this;
					_commands.AddLast(command);
				}
			}
		}

		protected override bool UpdateInternal(float deltaTime)
		{
			LinkedListNode<Command> node = _commands.First;
			while (node != null)
			{
				LinkedListNode<Command> next = node.Next;
				if (node.Value.Update(deltaTime))
				{
					_commands.Remove(node);
				}
				node = next;
			}
			return _commands.First == null;
		}

		public override void Cancel()
		{
			if (!hasFinalized)
			{
				foreach (Command command in _commands)
				{
					command.Cancel();
				}
			}
			base.Cancel();
		}

		public override string ToString()
		{
			return "ParallelCommand[identifier=" + identifier + ", commands=[" + string.Join(", ", _commands.Select(c => c.ToString())) + "]]";
		}
	}
}
