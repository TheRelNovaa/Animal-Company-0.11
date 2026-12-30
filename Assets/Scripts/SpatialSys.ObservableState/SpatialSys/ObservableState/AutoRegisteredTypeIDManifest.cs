using System.Reflection;
using System;
using System.Collections.Generic;

namespace SpatialSys.ObservableState
{
	public class AutoRegisteredTypeIDManifest : IStateTypeIDManifest
	{
		private List<Type> _typeByID;

		private Dictionary<Type, int> _idByType;

		public int numRegisteredTypes => _typeByID.Count;

		public IReadOnlyList<Type> registeredTypes => _typeByID;

		public AutoRegisteredTypeIDManifest(Type rootStateObjectType)
		{
			if (!typeof(StateObject).IsAssignableFrom(rootStateObjectType))
			{
				throw new ArgumentException("AutoRegisteredTypeIDManifest: `rootStateObjectType` must be an implementation of StateObject");
			}
			HashSet<Type> typesFound = new HashSet<Type>();
			SearchRecursiveForPrimitiveTypes(typesFound, rootStateObjectType);
			_typeByID = new List<Type>(typesFound.Count);
			_idByType = new Dictionary<Type, int>(typesFound.Count);
			foreach (Type type in typesFound)
			{
				RegisterType(type);
			}
		}

		private void SearchRecursiveForPrimitiveTypes(HashSet<Type> typesFound, Type type)
		{
			if (typeof(IStatePrimitiveArray).IsAssignableFrom(type))
			{
				Type elementType = type.GetGenericArguments()[0];
				typesFound.Add(elementType);
				typesFound.Add(typeof(IReadOnlyList<>).MakeGenericType(elementType));
			}
			else if (typeof(IStatePrimitive).IsAssignableFrom(type) || typeof(IStatePrimitiveSet).IsAssignableFrom(type))
			{
				typesFound.Add(type.GetGenericArguments()[0]);
			}
			else if (typeof(IStateDictionary).IsAssignableFrom(type))
			{
				Type[] arguments = type.GetGenericArguments();
				typesFound.Add(arguments[0]);
				SearchRecursiveForPrimitiveTypes(typesFound, arguments[1]);
			}
			else if (typeof(IStateList).IsAssignableFrom(type))
			{
				SearchRecursiveForPrimitiveTypes(typesFound, type.GetGenericArguments()[0]);
			}
			else if (typeof(StateObject).IsAssignableFrom(type))
			{
				foreach (PropertyInfo property in StateObject.GetChildStatePropertyInfo(type))
				{
					SearchRecursiveForPrimitiveTypes(typesFound, property.PropertyType);
				}
			}
		}

		public void RegisterType(Type type)
		{
			if (_idByType.ContainsKey(type))
			{
				return;
			}
			_idByType[type] = _typeByID.Count;
			_typeByID.Add(type);
		}

		public bool TryGetIDForType(Type type, out int id)
		{
			return _idByType.TryGetValue(type, out id);
		}

		public int GetIDForType(Type type)
		{
			return _idByType[type];
		}

		public Type GetTypeByID(int typeID)
		{
			return _typeByID[typeID];
		}
	}
}
