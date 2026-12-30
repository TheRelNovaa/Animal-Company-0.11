using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using SimpleJSON;

namespace SpatialSys.ObservableState
{
	public sealed class StatePrimitiveSet<T> : StateObjectBase, IEnumerable<T>, IEnumerable, IStatePrimitiveSet, IStateObject
	{
		private HashSet<T> _items = new HashSet<T>();

		public override int childCount => _items.Count;

		public override IEnumerable<IStateObject> childStateObjects => Enumerable.Empty<IStateObject>();

		public override bool isLeafObject => true;

		public override bool isIndexedCollection => false;

		public override bool isDerivedState => false;

		public int Count => _items.Count;

		public Type elementType { get; } = typeof(T);

		public int elementTypeID { get; private set; }

		public StatePrimitiveSet()
		{
		}

		public StatePrimitiveSet(IStateObject parent, string stateName) : base(parent, stateName)
		{
		}

		internal override void InternalInitialize(IStateObject parent, string stateName, bool serialize)
		{
			if (!typeof(T).IsValueType && typeof(T) != typeof(string))
			{
				throw new ArgumentException("StatePrimitiveSet can only be used with value types (used " + typeof(T).FullName + ")");
			}
			base.InternalInitialize(parent, stateName, serialize);
			elementTypeID = root.typeIDManifest.GetIDForType(elementType);
		}

		public override void ApplyOperation(IStateOperation operation)
		{
			switch (operation.opType)
			{
				case OperationType.Dispose:
					break;
				case OperationType.Remove:
					Remove((operation as StateOperation<T>).param1);
					break;
				case OperationType.Add:
					Add((operation as StateOperation<T>).param1);
					break;
				default:
					throw new InvalidOperationException(string.Format("Unsupported operation type '{0}' for {1}", operation.opType, "StatePrimitiveSet"));
			}
		}

		public bool Add(T item)
		{
			bool added = _items.Add(item);
			if (added)
			{
				stateChangedSelf = true;
				root.context.RegisterAddOperation(this, item, elementTypeID);
			}
			return added;
		}

		public bool AssignValues(IReadOnlyList<T> values)
		{
			if (values == null || values.Count == 0)
			{
				Clear();
				return true;
			}
			T[] removed = _items.Except(values).ToArray();
			foreach (T item in removed)
			{
				Remove(item);
			}
			bool changed = removed.Length != 0;
			foreach (T value in values)
			{
				changed |= Add(value);
			}
			return changed;
		}

		public void Clear()
		{
			int count = _items.Count;
			HashSet<T> copy = new HashSet<T>(_items);
			_items.Clear();
			stateChangedSelf |= count > 0;
			foreach (T item in copy)
			{
				root.context.RegisterRemoveOperation(this, item, elementTypeID);
			}
		}

		public bool Contains(T item)
		{
			return _items.Contains(item);
		}

		IEnumerator<T> IEnumerable<T>.GetEnumerator()
		{
			return _items.GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return _items.GetEnumerator();
		}

		public bool IsProperSubsetOf(IEnumerable<T> other)
		{
			return _items.IsProperSubsetOf(other);
		}

		public bool IsProperSupersetOf(IEnumerable<T> other)
		{
			return _items.IsProperSupersetOf(other);
		}

		public bool IsSubsetOf(IEnumerable<T> other)
		{
			return _items.IsSubsetOf(other);
		}

		public bool IsSupersetOf(IEnumerable<T> other)
		{
			return _items.IsSupersetOf(other);
		}

		public bool Overlaps(IEnumerable<T> other)
		{
			return _items.Overlaps(other);
		}

		public bool Remove(T item)
		{
			bool removed = _items.Remove(item);
			if (removed)
			{
				stateChangedSelf = true;
				root.context.RegisterRemoveOperation(this, item, elementTypeID);
			}
			return removed;
		}

		public int RemoveWhere(Predicate<T> match)
		{
			HashSet<T> removed = new HashSet<T>(_items.Where((T x) => match(x)));
			foreach (T item in removed)
			{
				_items.Remove(item);
				stateChangedSelf = true;
				root.context.RegisterRemoveOperation(this, item, elementTypeID);
			}
			return removed.Count;
		}

		public T[] ToArray()
		{
			return _items.ToArray();
		}

		public override JSONNode ToJSON(Predicate<IStateObject> filter = null, bool includeSyncRate = true)
		{
			try
			{
				JSONArray json = new JSONArray();
				Func<T, JSONNode> converter = serialization.GetPrimitiveToJSONConverter<T>();
				foreach (T item in _items)
				{
					json.Add(converter(item));
				}
				return json;
			}
			catch (Exception inner)
			{
				throw new StateSerializationException("Failed to serialize stateNameFull=" + stateNameFull + " Type=" + typeof(T).FullName, inner);
			}
		}

		public override void FromJSON(JSONNode json)
		{
			if (!json.IsArray)
			{
				throw new StateSerializationException("Failed to deserialize: JSONArray expected (stateNameFull=" + stateNameFull + " Type=" + typeof(T).FullName + ")");
			}
			try
			{
				HashSet<T> removed = new HashSet<T>(_items);
				Func<JSONNode, T> converter = serialization.GetPrimitiveFromJSONConverter<T>();
				foreach (KeyValuePair<string, JSONNode> entry in json)
				{
					T item = converter(entry.Value);
					removed.Remove(item);
					Add(item);
				}
				foreach (T item2 in removed)
				{
					Remove(item2);
				}
			}
			catch (Exception inner)
			{
				throw new StateSerializationException("Failed to deserialize stateNameFull=" + stateNameFull + " Type=" + typeof(T).FullName, inner);
			}
		}

		public override string ToString()
		{
			if (isSensitiveData)
			{
				return GetType().Name + "[items=REDACTED]";
			}
			return GetType().Name + "[items=[" + string.Join(",", _items) + "]]";
		}

		public override bool TryFindChild(object childObjectKey, out IStateObject result)
		{
			result = null;
			return false;
		}

		public override void Reset(bool recursively = true)
		{
			Clear();
		}

		public override void CopyTo(IStateObject other)
		{
			StatePrimitiveSet<T> otherSet = (StatePrimitiveSet<T>)other;
			T[] removed = otherSet.Except(_items).ToArray();
			foreach (T item in removed)
			{
				otherSet.Remove(item);
			}
			foreach (T item2 in _items)
			{
				otherSet.Add(item2);
			}
		}

		public void Add(object value)
		{
			Add((T)value);
		}

		public bool Contains(object value)
		{
			return Contains((T)value);
		}

		public void Remove(object value)
		{
			Remove((T)value);
		}

		public string ValuesToString()
		{
			return string.Join(",", _items);
		}
	}
}
