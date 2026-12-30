using System;
using System.Collections.Generic;

namespace SpatialSys.ObservableState
{
	public class NoOpTypeIDManifest : IStateTypeIDManifest
	{
		public IReadOnlyList<Type> registeredTypes { get; } = new List<Type>();

		public int numRegisteredTypes => 0;

		public void RegisterType(Type type)
		{
		}

		public bool TryGetIDForType(Type type, out int id)
		{
			id = -1;
			return false;
		}

		public int GetIDForType(Type type)
		{
			return -1;
		}

		public Type GetTypeByID(int typeID)
		{
			return null;
		}
	}
}
