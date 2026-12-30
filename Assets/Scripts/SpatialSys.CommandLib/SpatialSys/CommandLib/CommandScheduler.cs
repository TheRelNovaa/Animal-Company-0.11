using System.Collections;
using System.Collections.Generic;

namespace SpatialSys.CommandLib
{
	public class CommandScheduler : IEnumerable<Command>, IEnumerable
	{
		private LinkedList<Command> _commands = new LinkedList<Command>();

		public bool paused { get; set; }

		public int count { get; private set; }

		public CommandHandle Add(Command command)
		{
			if (command != null)
			{
				_commands.AddLast(command);
				count++;
			}
			return new CommandHandle(command);
		}

		public void Update(float deltaTime)
		{
			if (paused)
			{
				return;
			}
			LinkedListNode<Command> next = _commands.First;
			while (next != null)
			{
				LinkedListNode<Command> node = next;
				next = node.Next;
				if (node.Value.Update(deltaTime))
				{
					_commands.Remove(node);
					count--;
				}
			}
		}

		public IEnumerator<Command> GetEnumerator()
		{
			return _commands.GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}
	}
}
