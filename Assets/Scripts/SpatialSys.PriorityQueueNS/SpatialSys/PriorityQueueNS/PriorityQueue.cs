using System.Collections;
using System.Collections.Generic;

namespace SpatialSys.PriorityQueueNS
{
	public class PriorityQueue<T> : IEnumerable<T>, IEnumerable where T : class
	{
		private SortedList<int, Queue<T>> _queues = new SortedList<int, Queue<T>>();

		private int _count;

		public int Count => _count;

		public bool IsEmpty => _count == 0;

		public void Enqueue(T item, int priority)
		{
			if (!_queues.ContainsKey(priority))
			{
				_queues.Add(priority, new Queue<T>());
			}
			_queues[priority].Enqueue(item);
			_count++;
		}

		public T Dequeue()
		{
			if (_count == 0)
			{
				return null;
			}
			int priority = _queues.Keys[_queues.Count - 1];
			Queue<T> queue = _queues.Values[_queues.Count - 1];
			T item = queue.Dequeue();
			_count--;
			if (queue.Count == 0)
			{
				_queues.Remove(priority);
			}
			return item;
		}

		public T Peek()
		{
			if (_count == 0)
			{
				return null;
			}
			return _queues.Values[_queues.Count - 1].Peek();
		}

		public void Clear()
		{
			foreach (Queue<T> queue in _queues.Values)
			{
				queue.Clear();
			}
			_queues.Clear();
			_count = 0;
		}

		public IEnumerator<T> GetEnumerator()
		{
			Queue<T> items = new Queue<T>();
			foreach (Queue<T> queue in _queues.Values)
			{
				foreach (T item in queue)
				{
					items.Enqueue(item);
				}
			}
			return items.GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}
	}
}
