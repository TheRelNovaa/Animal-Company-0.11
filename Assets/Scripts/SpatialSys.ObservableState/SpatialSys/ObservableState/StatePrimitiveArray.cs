using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using SimpleJSON;

namespace SpatialSys.ObservableState
{
	public sealed class StatePrimitiveArray<T> : StateObjectBase, IStatePrimitiveArray, IStatePrimitive, IStateObject, IReadOnlyCollection<T>, IEnumerable<T>, IEnumerable where T : IEquatable<T>
	{
		public class Enumerator : IEnumerator<T>, IEnumerator, IDisposable
		{
			private StatePrimitiveArray<T> _arr;

			private int _position;

			object IEnumerator.Current => Current;

			T IEnumerator<T>.Current => Current;

			public T Current => _arr[_position];

			public Enumerator(StatePrimitiveArray<T> array)
			{
				_arr = array;
				_position = -1;
			}

			public bool MoveNext()
			{
				_position++;
				return _position < _arr.Length;
			}

			public void Reset()
			{
				_position = -1;
			}

			public void Dispose()
			{
				_arr = null;
			}
		}

		private static T[] EMPTY_ARRAY = new T[0];

		private List<T> _value = new List<T>();

		private byte _syncRate;

		public override int childCount => 0;

		public override IEnumerable<IStateObject> childStateObjects => Enumerable.Empty<IStateObject>();

		public override bool isLeafObject => true;

		public override bool isIndexedCollection => false;

		public override bool isDerivedState => false;

		public IReadOnlyList<T> value
		{
			get
			{
				return _value;
			}
			set
			{
				SetValueInternal(value);
			}
		}

		public Type valueType { get; } = typeof(T);

		public int valueTypeID { get; private set; }

		public byte syncRate
		{
			get
			{
				return _syncRate;
			}
			set
			{
				if (_syncRate == value)
				{
					return;
				}
				_syncRate = value;
				root.context.RegisterSetSyncRateOperation(this, value);
			}
		}

		public T this[int index] => _value[index];

		public int Length => _value.Count;

		object IStatePrimitiveArray.this[int index] => _value[index];

		int IReadOnlyCollection<T>.Count => _value.Count;

		public StatePrimitiveArray()
		{
		}

		public StatePrimitiveArray(IStateObject parent, string stateName) : base(parent, stateName)
		{
		}

		internal override void InternalInitialize(IStateObject parent, string stateName, bool serialize)
		{
			Type type = typeof(T);
			if (!type.IsValueType && type != typeof(string))
			{
				throw new ArgumentException("StatePrimitiveArray can only be used with value types (used " + type.FullName + ")");
			}
			base.InternalInitialize(parent, stateName, serialize);
			valueTypeID = root.typeIDManifest.GetIDForType(typeof(IReadOnlyList<T>));
		}

		public override void ApplyOperation(IStateOperation operation)
		{
			switch (operation.opType)
			{
				case OperationType.Set:
					value = (operation as StateOperation<IReadOnlyList<T>>).param1;
					break;
				case OperationType.Dispose:
					break;
				case OperationType.SetSyncRate:
					syncRate = (operation as StateOperation<byte>).param1;
					break;
				default:
					throw new InvalidOperationException(string.Format("Unsupported operation type '{0}' for {1} on {2}", operation.opType, "StatePrimitiveArray", stateNameFull));
			}
		}

		public IStateOperation AllocateSetOperationWithCurrentValue(StateOperationPool pool)
		{
			return pool.AllocateInstance<IReadOnlyList<T>>(this, OperationType.Set, _value, valueTypeID);
		}

		private void SetValueInternal(IReadOnlyList<T> newValue)
		{
			if (newValue == null)
			{
				newValue = EMPTY_ARRAY;
			}
			if (newValue.Count == 0 && _value.Count == 0)
			{
				return;
			}
			bool changed = newValue.Count != _value.Count;
			if (newValue.Count < _value.Count)
			{
				_value.RemoveRange(newValue.Count, _value.Count - newValue.Count);
			}
			for (int i = 0; i < newValue.Count; i++)
			{
				if (i < _value.Count)
				{
					changed |= !_value[i].Equals(newValue[i]);
					_value[i] = newValue[i];
				}
				else
				{
					_value.Add(newValue[i]);
				}
			}
			if (changed)
			{
				stateChangedSelf = true;
				root.context.RegisterSetOperation<T>(this, (IReadOnlyList<T>)_value, valueTypeID);
			}
		}

		object IStatePrimitive.GetValue()
		{
			return _value;
		}

		void IStatePrimitive.SetValue(object value)
		{
			this.value = value == null ? EMPTY_ARRAY : (IReadOnlyList<T>)value;
		}

		object IStatePrimitiveArray.GetValueAsArray()
		{
			return _value.ToArray();
		}

		public override JSONNode ToJSON(Predicate<IStateObject> filter = null, bool includeSyncRate = true)
		{
			try
			{
				JSONArray json = new JSONArray();
				Func<T, JSONNode> converter = serialization.GetPrimitiveToJSONConverter<T>();
				foreach (T item in _value)
				{
					json.Add(converter(item));
				}
				if (_syncRate == 0 || !includeSyncRate)
				{
					return json;
				}
				JSONObject result = new JSONObject();
				result.Add("value", json);
				result.Add("syncRate", new JSONNumber(_syncRate));
				return result;
			}
			catch (Exception inner)
			{
				throw new StateSerializationException("Failed to serialize stateNameFull=" + stateNameFull + " Type=" + typeof(T).FullName, inner);
			}
		}

		public override void FromJSON(JSONNode json)
		{
			try
			{
				if (json.IsObject)
				{
					JSONNode valueNode = json["value"];
					_syncRate = (byte)json["syncRate"].AsInt;
					json = valueNode;
				}
				Func<JSONNode, T> converter = serialization.GetPrimitiveFromJSONConverter<T>();
				T[] array = new T[json.Count];
				int index = 0;
				foreach (KeyValuePair<string, JSONNode> entry in json)
				{
					array[index++] = converter(entry.Value);
				}
				value = array;
				stateChangedSelf = true;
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
				return GetType().Name + "[value=REDACTED]";
			}
			return GetType().Name + "[value=[" + string.Join(",", _value) + "]]";
		}

		public string ContentsToString(object value)
		{
			return "[" + string.Join(",", (IReadOnlyList<T>)value) + "]";
		}

		public string ContentsToString()
		{
			return "[" + string.Join(",", _value) + "]";
		}

		public override bool TryFindChild(object childObjectKey, out IStateObject result)
		{
			result = null;
			return false;
		}

		public override void Reset(bool recursively = true)
		{
			syncRate = 0;
			value = EMPTY_ARRAY;
		}

		public bool ValueEquals(IStatePrimitiveArray other)
		{
			if (other is StatePrimitiveArray<T> otherArray && Length == otherArray.Length)
			{
				for (int i = 0; i < Length; i++)
				{
					if (!_value[i].Equals(otherArray[i]))
					{
						return false;
					}
				}
				return true;
			}
			return false;
		}

		IEnumerator<T> IEnumerable<T>.GetEnumerator()
		{
			return new Enumerator(this);
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return new Enumerator(this);
		}

		public override void CopyTo(IStateObject other)
		{
			((StatePrimitiveArray<T>)other).value = value;
		}
	}
}
