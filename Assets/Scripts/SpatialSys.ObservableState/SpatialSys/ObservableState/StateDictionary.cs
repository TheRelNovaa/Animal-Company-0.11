using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using SimpleJSON;

namespace SpatialSys.ObservableState
{
	public sealed class StateDictionary<TKey, TValue> : StateObjectBase, IEnumerable<KeyValuePair<TKey, TValue>>, IEnumerable, IStateKeyedCollection<TKey>, IStateDictionary, IStateObject, IStateDictionary<TKey> where TValue : IStateObject
	{
		private Func<TValue> _valueInstanceActivator = () => Activator.CreateInstance<TValue>();

		private Dictionary<TKey, TValue> _dict = new Dictionary<TKey, TValue>();

		public override int childCount => _dict.Count;

		public override IEnumerable<IStateObject> childStateObjects
		{
			get
			{
				foreach (TValue value in _dict.Values)
				{
					yield return value;
				}
			}
		}

		public override bool isLeafObject => false;

		public override bool isIndexedCollection => true;

		public override bool isDerivedState => false;

		public TValue this[TKey key] => _dict[key];

		public Dictionary<TKey, TValue>.ValueCollection Values => _dict.Values;

		public Dictionary<TKey, TValue>.KeyCollection Keys => _dict.Keys;

		public int Count => _dict.Count;

		public Type keyType { get; } = typeof(TKey);

		public int keyTypeID { get; private set; }

		public Type valueType { get; } = typeof(TValue);

		ICollection IStateDictionary.keys => _dict.Keys;

		ICollection IStateDictionary.values => _dict.Values;

		public IStateObject this[object key] => _dict[(TKey)key];

		IStateObject IStateDictionary<TKey>.this[TKey key] => _dict[key];

		public StateDictionary()
		{
		}

		public StateDictionary(IStateObject parent, string stateName) : base(parent, stateName)
		{
		}

		internal override void InternalInitialize(IStateObject parent, string stateName, bool serialize)
		{
			base.InternalInitialize(parent, stateName, serialize);
			keyTypeID = root.typeIDManifest.GetIDForType(keyType);
		}

		public void SetValueInstanceActivator(Func<TValue> valueActivator)
		{
			_valueInstanceActivator = valueActivator;
		}

		public override void ApplyOperation(IStateOperation operation)
		{
			switch (operation.opType)
			{
				case OperationType.Dispose:
					break;
				case OperationType.Remove:
					Remove((operation as StateOperation<TKey>).param1);
					break;
				case OperationType.Add:
				{
					TKey key = (operation as StateOperation<TKey>).param1;
					if (!ContainsKey(key))
					{
						Add(key);
					}
					break;
				}
				default:
					throw new InvalidOperationException(string.Format("Unsupported operation type '{0}' for {1}", operation.opType, "StateDictionary"));
			}
		}

		public TValue Add(TKey key)
		{
			_dict.Add(key, default(TValue));
			stateChangedSelf = true;
			TValue value = _valueInstanceActivator();
			string name = keyType.IsEnum ? ((Enum)(object)key).ToString("D") : key.ToString();
			_dict[key] = value;
			if (value is IStateDictionaryKeyedObject<TKey> keyedObject)
			{
				keyedObject.OnKeyAssigned(key);
			}
			(value as StateObjectBase).InternalInitialize(this, name, serialize);
			(value as StateObjectBase).InternalPostInitialize();
			root.context.RegisterAddOperation(this, key, keyTypeID);
			return value;
		}

		public void Clear()
		{
			int count = _dict.Count;
			Dictionary<TKey, TValue> copy = new Dictionary<TKey, TValue>(_dict);
			_dict.Clear();
			stateChangedSelf |= count > 0;
			foreach (KeyValuePair<TKey, TValue> item in copy)
			{
				root.context.RegisterRemoveOperation(this, item.Key, keyTypeID);
				(item.Value as StateObjectBase).InternalDispose();
			}
		}

		public bool ContainsKey(TKey key)
		{
			return _dict.ContainsKey(key);
		}

		public bool ContainsValue(TValue value)
		{
			return _dict.ContainsValue(value);
		}

		public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
		{
			return _dict.GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return _dict.GetEnumerator();
		}

		public bool Remove(TKey key)
		{
			if (!_dict.TryGetValue(key, out TValue value))
			{
				return false;
			}
			_dict.Remove(key);
			stateChangedSelf = true;
			root.context.RegisterRemoveOperation(this, key, keyTypeID);
			(value as StateObjectBase).InternalDispose();
			return true;
		}

		public void RemoveAll(Predicate<KeyValuePair<TKey, TValue>> predicate)
		{
			HashSet<TKey> keys = null;
			foreach (KeyValuePair<TKey, TValue> item in _dict)
			{
				if (predicate(item))
				{
					if (keys == null)
					{
						keys = new HashSet<TKey>();
					}
					keys.Add(item.Key);
				}
			}
			if (keys == null)
			{
				return;
			}
			foreach (TKey key in keys)
			{
				Remove(key);
			}
		}

		public bool TryGetValue(TKey key, out TValue value)
		{
			return _dict.TryGetValue(key, out value);
		}

		public TValue GetOrAddValue(TKey key)
		{
			if (!TryGetValue(key, out TValue value))
			{
				value = Add(key);
			}
			return value;
		}

		public override JSONNode ToJSON(Predicate<IStateObject> filter = null, bool includeSyncRate = true)
		{
			Func<TKey, JSONNode> converter = serialization.GetPrimitiveToJSONConverter<TKey>();
			JSONObject json = new JSONObject();
			IEnumerable<KeyValuePair<TKey, TValue>> items = _dict;
			if (filter != null)
			{
				items = items.Where((KeyValuePair<TKey, TValue> x) => filter(x.Value));
			}
			foreach (KeyValuePair<TKey, TValue> item in items)
			{
				json.Add(converter(item.Key), item.Value.ToJSON(filter, includeSyncRate));
			}
			return json;
		}

		public override void FromJSON(JSONNode json)
		{
			if (!json.IsObject)
			{
				throw new InvalidCastException("JSON Object expected");
			}
			HashSet<TKey> keys = new HashSet<TKey>();
			Func<JSONNode, TKey> converter = serialization.GetPrimitiveFromJSONConverter<TKey>();
			foreach (KeyValuePair<string, JSONNode> item in json)
			{
				TKey key = converter(item.Key);
				keys.Add(key);
				if (!_dict.TryGetValue(key, out TValue value))
				{
					value = Add(key);
				}
				value.FromJSON(item.Value);
			}
			TKey[] removed = _dict.Keys.Where((TKey k) => !keys.Contains(k)).ToArray();
			foreach (TKey key2 in removed)
			{
				Remove(key2);
			}
		}

		public override bool TryFindChild(object childObjectKey, out IStateObject result)
		{
			return TryFindChild((TKey)childObjectKey, out result);
		}

		public bool TryFindChild(TKey key, out IStateObject child)
		{
			bool found = _dict.TryGetValue(key, out TValue value);
			child = value;
			return found;
		}

		public override void Reset(bool recursively = true)
		{
			Clear();
		}

		public override void CopyTo(IStateObject other)
		{
			StateDictionary<TKey, TValue> otherDict = (StateDictionary<TKey, TValue>)other;
			TKey[] removed = otherDict._dict.Keys.Where((TKey k) => !_dict.ContainsKey(k)).ToArray();
			foreach (TKey key in removed)
			{
				otherDict.Remove(key);
			}
			foreach (TKey key2 in _dict.Keys)
			{
				if (!otherDict.ContainsKey(key2))
				{
					otherDict.Add(key2);
				}
			}
			foreach (KeyValuePair<TKey, TValue> item in _dict)
			{
				item.Value.CopyTo(otherDict[item.Key]);
			}
		}

		public IStateObject Add(object key)
		{
			return Add((TKey)key);
		}

		public bool ContainsKey(object key)
		{
			return ContainsKey((TKey)key);
		}

		public void Remove(object key)
		{
			Remove((TKey)key);
		}

		IStateObject IStateDictionary<TKey>.Add(TKey key)
		{
			return Add(key);
		}

		public bool TryGetValue(object key, out IStateObject value)
		{
			bool found = TryGetValue((TKey)key, out TValue result);
			value = result;
			return found;
		}
	}
}
