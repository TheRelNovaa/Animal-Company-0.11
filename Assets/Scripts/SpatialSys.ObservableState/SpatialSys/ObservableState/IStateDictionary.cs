using System;
using System.Collections;

namespace SpatialSys.ObservableState
{
	public interface IStateDictionary : IStateObject
	{
		IStateObject this[object key] { get; }

		ICollection keys { get; }

		ICollection values { get; }

		Type keyType { get; }

		int keyTypeID { get; }

		Type valueType { get; }

		IStateObject Add(object key);

		void Clear();

		bool ContainsKey(object key);

		void Remove(object key);

		bool TryGetValue(object key, out IStateObject value);
	}
	public interface IStateDictionary<TKey> : IStateDictionary, IStateObject
	{
		IStateObject this[TKey key] { get; }

		IStateObject Add(TKey key);

		bool ContainsKey(TKey key);
	}
}
