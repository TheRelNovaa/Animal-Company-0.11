using System.Collections;
using System.Collections.Generic;

namespace SpatialSys.CommandLib
{
	public class CommandQueue : IEnumerable<Command>, IEnumerable
	{
		private Queue<Command> _queue = new Queue<Command>();

		public bool paused { get; set; }

		public int count => _queue.Count;

		public CommandHandle Enqueue(Command command)
		{
			_queue.Enqueue(command);
			return new CommandHandle(command);
		}

		public void Enqueue(params Command[] commands)
		{
			foreach (Command command in commands)
			{
				if (command != null)
				{
					_queue.Enqueue(command);
				}
			}
		}

		public void Clear()
		{
			foreach (Command command in _queue)
			{
				command.Cancel();
			}
			_queue.Clear();
		}

		public bool Update(float deltaTime)
		{
			if (paused)
			{
				return false;
			}
			while (_queue.Count > 0 && _queue.Peek().Update(deltaTime))
			{
				_queue.Dequeue();
			}
			return _queue.Count == 0;
		}

		public IEnumerator<Command> GetEnumerator()
		{
			return _queue.GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}
	}
}
