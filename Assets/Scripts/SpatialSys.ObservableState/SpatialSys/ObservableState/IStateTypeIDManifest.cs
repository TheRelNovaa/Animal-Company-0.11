using System;
using System.Collections.Generic;

namespace SpatialSys.ObservableState
{
	public interface IStateTypeIDManifest
	{
		int numRegisteredTypes { get; }

		IReadOnlyList<Type> registeredTypes { get; }

		void RegisterType(Type type);

		bool TryGetIDForType(Type type, out int id);

		int GetIDForType(Type type);

		Type GetTypeByID(int typeID);
	}
}
