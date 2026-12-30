using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using SimpleJSON;

namespace SpatialSys.ObservableState
{
	public sealed class StateList<T> : StateObjectBase, IEnumerable, IEnumerable<T>, IStateKeyedCollection<int>, IStateList, IStateObject where T : IStateObject
	{
		private List<T> _items = new List<T>();

		public override int childCount => _items.Count;

		public override IEnumerable<IStateObject> childStateObjects
		{
			get
			{
				foreach (T item in _items)
				{
					yield return item;
				}
			}
		}

		public override bool isLeafObject => false;

		public override bool isIndexedCollection => true;

		public override bool isDerivedState => false;

		public T this[int index] => _items[index];

		public int Count => _items.Count;

		public int Capacity
		{
			get
			{
				return _items.Capacity;
			}
			set
			{
				_items.Capacity = value;
			}
		}

		IStateObject IStateList.this[int index] => _items[index];

		public StateList()
		{
		}

		public StateList(IStateObject parent, string stateName) : base(parent, stateName)
		{
		}

		public override void ApplyOperation(IStateOperation operation)
		{
			switch (operation.opType)
			{
				case OperationType.Dispose:
					break;
				case OperationType.Delete:
					RemoveAt((operation as StateOperation<int>).param1);
					break;
				case OperationType.Insert:
					Insert((operation as StateOperation<int>).param1);
					break;
				default:
					throw new InvalidOperationException(string.Format("Unsupported operation type '{0}' for {1}", operation.opType, "StateList"));
			}
		}

		public T Add()
		{
			return Insert(_items.Count);
		}

		public void AddMany(int count)
		{
			int index = _items.Count;
			for (int i = 0; i < count; i++)
			{
				Insert(index++);
			}
		}

		public void InsertMany(int index, int count)
		{
			for (int i = 0; i < count; i++)
			{
				Insert(index++);
			}
		}

		public T Insert(int index)
		{
			T item = Activator.CreateInstance<T>();
			_items.Insert(index, item);
			stateChangedSelf = true;
			(item as StateObjectBase).InternalInitialize(this, index.ToString(), serialize);
			(item as StateObjectBase).InternalPostInitialize();
			root.context.RegisterInsertOperation(this, index);
			return item;
		}

		public int BinarySearch(T item, IComparer<T> comparer)
		{
			return _items.BinarySearch(item, comparer);
		}

		public int BinarySearch(int index, int count, T item, IComparer<T> comparer)
		{
			return _items.BinarySearch(index, count, item, comparer);
		}

		public void Clear()
		{
			while (_items.Count > 0)
			{
				RemoveAt(_items.Count - 1);
			}
		}

		public bool Contains(T item)
		{
			return _items.Contains(item);
		}

		public bool Exists(Predicate<T> match)
		{
			return _items.Exists(match);
		}

		public T Find(Predicate<T> match)
		{
			return _items.Find(match);
		}

		public List<T> FindAll(Predicate<T> match)
		{
			return _items.FindAll(match);
		}

		public int FindIndex(int startIndex, int count, Predicate<T> match)
		{
			return _items.FindIndex(startIndex, count, match);
		}

		public int FindIndex(int startIndex, Predicate<T> match)
		{
			return _items.FindIndex(startIndex, match);
		}

		public int FindIndex(Predicate<T> match)
		{
			return _items.FindIndex(match);
		}

		public T FindLast(Predicate<T> match)
		{
			return _items.FindLast(match);
		}

		public int FindLastIndex(int startIndex, int count, Predicate<T> match)
		{
			return _items.FindLastIndex(startIndex, count, match);
		}

		public int FindLastIndex(int startIndex, Predicate<T> match)
		{
			return _items.FindLastIndex(startIndex, match);
		}

		public int FindLastIndex(Predicate<T> match)
		{
			return _items.FindLastIndex(match);
		}

		public void ForEach(Action<T> action)
		{
			_items.ForEach(action);
		}

		IEnumerator<T> IEnumerable<T>.GetEnumerator()
		{
			return _items.GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return _items.GetEnumerator();
		}

		public List<T> GetRange(int index, int count)
		{
			return _items.GetRange(index, count);
		}

		public int IndexOf(T item, int index, int count)
		{
			return _items.IndexOf(item, index, count);
		}

		public int IndexOf(T item, int index)
		{
			return _items.IndexOf(item, index);
		}

		public int IndexOf(T item)
		{
			return _items.IndexOf(item);
		}

		public int LastIndexOf(T item)
		{
			return _items.LastIndexOf(item);
		}

		public int LastIndexOf(T item, int index)
		{
			return _items.LastIndexOf(item, index);
		}

		public int LastIndexOf(T item, int index, int count)
		{
			return _items.LastIndexOf(item, index, count);
		}

		public bool Remove(T item)
		{
			int index = _items.IndexOf(item);
			if (index == -1)
			{
				return false;
			}
			_items.RemoveAt(index);
			stateChangedSelf = true;
			root.context.RegisterDeleteOperation(this, index);
			(item as StateObjectBase).InternalDispose();
			return true;
		}

		public int RemoveAll(Predicate<T> match)
		{
			int removed = 0;
			for (int i = _items.Count - 1; i >= 0; i--)
			{
				if (match(_items[i]))
				{
					RemoveAt(i);
					removed++;
				}
			}
			return removed;
		}

		public void RemoveAt(int index)
		{
			T item = _items[index];
			_items.RemoveAt(index);
			stateChangedSelf = true;
			root.context.RegisterDeleteOperation(this, index);
			(item as StateObjectBase).InternalDispose();
		}

		public void RemoveRange(int index, int count)
		{
			for (int i = count - 1; i >= 0; i--)
			{
				RemoveAt(index + i);
			}
		}

		public T[] ToArray()
		{
			return _items.ToArray();
		}

		public V[] ToArrayFromPrimitiveValues<V>()
		{
			return _items.Select((T x) => (V)(x as IStatePrimitive).GetValue()).ToArray();
		}

		public override JSONNode ToJSON(Predicate<IStateObject> filter = null, bool includeSyncRate = true)
		{
			JSONArray json = new JSONArray();
			IEnumerable<T> items = _items;
			if (filter != null)
			{
				items = items.Where((T x) => filter(x));
			}
			foreach (T item in items)
			{
				json.Add(item.ToJSON(filter, includeSyncRate));
			}
			return json;
		}

		public override void FromJSON(JSONNode json)
		{
			if (!json.IsArray)
			{
				throw new InvalidCastException("JSON Array expected");
			}
			if (json.Count < _items.Count)
			{
				RemoveRange(json.Count, _items.Count - json.Count);
			}
			int index = 0;
			foreach (KeyValuePair<string, JSONNode> entry in json)
			{
				T item = index < _items.Count ? _items[index] : Add();
				item.FromJSON(entry.Value);
				index++;
			}
		}

		public override bool TryFindChild(object childObjectKey, out IStateObject result)
		{
			return TryFindChild((int)childObjectKey, out result);
		}

		public bool TryFindChild(int key, out IStateObject result)
		{
			if (key >= 0 && key < _items.Count)
			{
				result = _items[key];
				return true;
			}
			result = null;
			return false;
		}

		public override void Reset(bool recursively = true)
		{
			Clear();
		}

		public override void CopyTo(IStateObject other)
		{
			StateList<T> otherList = (StateList<T>)other;
			if (_items.Count == 0)
			{
				otherList.Clear();
				return;
			}
			if (otherList.Count > _items.Count)
			{
				otherList.RemoveRange(_items.Count, otherList.Count - _items.Count);
			}
			else if (otherList.Count < _items.Count)
			{
				otherList.AddMany(_items.Count - otherList.Count);
			}
			for (int i = 0; i < _items.Count; i++)
			{
				_items[i].CopyTo(otherList._items[i]);
			}
		}

		private bool ListStoresPrimsAndCanAssignValue(object value)
		{
			return !(value is IStatePrimitive) && typeof(IStatePrimitive).IsAssignableFrom(typeof(T));
		}

		IStateObject IStateList.Add()
		{
			return Add();
		}

		void IStateList.AddMany(int count)
		{
			AddMany(count);
		}

		public bool Contains(object value)
		{
			if (ListStoresPrimsAndCanAssignValue(value))
			{
				return _items.Exists((T x) => object.Equals((x as IStatePrimitive).GetValue(), value));
			}
			return Contains((T)value);
		}

		IStateObject IStateList.Insert(int index)
		{
			return Insert(index);
		}

		void IStateList.InsertMany(int index, int count)
		{
			InsertMany(index, count);
		}

		public void Remove(object value)
		{
			if (ListStoresPrimsAndCanAssignValue(value))
			{
				int index = _items.FindIndex((T x) => object.Equals((x as IStatePrimitive).GetValue(), value));
				if (index >= 0)
				{
					RemoveAt(index);
				}
			}
			else
			{
				Remove((T)value);
			}
		}
	}
}
