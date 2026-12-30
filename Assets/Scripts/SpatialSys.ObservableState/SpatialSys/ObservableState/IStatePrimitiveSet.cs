using System;
using System.Collections;

namespace SpatialSys.ObservableState
{
	public interface IStatePrimitiveSet : IStateObject, IEnumerable
	{
		Type elementType { get; }

		int elementTypeID { get; }

		void Add(object value);

		void Clear();

		bool Contains(object value);

		void Remove(object value);
	}
}
