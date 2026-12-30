using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using SimpleJSON;

namespace SpatialSys.ObservableState
{
	public abstract class StateObject : StateObjectBase
	{
		protected Dictionary<string, IStateObject> _childStateProperties;

		public override int childCount => _childStateProperties.Count;

		public override IEnumerable<IStateObject> childStateObjects
		{
			get
			{
				foreach (IStateObject child in _childStateProperties.Values)
				{
					yield return child;
				}
			}
		}

		public override bool isLeafObject => false;

		public override bool isIndexedCollection => false;

		public override bool isDerivedState => false;

		protected StateObject()
		{
		}

		protected StateObject(IStateObject parent, string stateName)
		{
			InternalInitialize(parent, stateName, true);
		}

		internal override void InternalInitialize(IStateObject parent, string stateName, bool serialize)
		{
			base.InternalInitialize(parent, stateName, serialize);
			_childStateProperties = GetChildStatePropertyInfo(GetType()).Select(p =>
			{
				IStateObject child = (IStateObject)Activator.CreateInstance(p.PropertyType);
				(child as StateObjectBase).InternalInitialize(this, p.Name, serialize && p.CustomAttributes.All(x => x.AttributeType != typeof(NonSerializedStateAttribute)));
				p.SetValue(this, child);
				return (p.Name, child);
			}).ToDictionary(p => p.Item1, p => p.Item2);
		}

		public override void ApplyOperation(IStateOperation operation)
		{
			if (operation.opType != OperationType.Dispose)
			{
				throw new InvalidOperationException(string.Format("Unsupported operation type '{0}' for {1}", operation.opType, GetType().FullName));
			}
		}

		public override JSONNode ToJSON(Predicate<IStateObject> filter = null, bool includeSyncRate = true)
		{
			JSONObject json = new JSONObject();
			IEnumerable<IStateObject> children = _childStateProperties.Values;
			if (filter != null)
			{
				children = children.Where(x => filter(x));
			}
			foreach (IStateObject child in children)
			{
				json.Add(child.stateName, child.ToJSON(filter, includeSyncRate));
			}
			return json;
		}

		public override void FromJSON(JSONNode json)
		{
			if (!json.IsObject)
			{
				throw new InvalidCastException("JSON Object expected");
			}
			foreach (KeyValuePair<string, JSONNode> entry in json)
			{
				if (_childStateProperties.TryGetValue(entry.Key, out IStateObject child))
				{
					child.FromJSON(entry.Value);
				}
			}
			foreach (KeyValuePair<string, IStateObject> entry in _childStateProperties.Where(x => !x.Value.isDerivedState && !json.Linq.Any(y => x.Key == y.Key)))
			{
				entry.Value.Reset(true);
			}
		}

		public override bool TryFindChild(object childObjectKey, out IStateObject result)
		{
			return _childStateProperties.TryGetValue((string)childObjectKey, out result);
		}

		public override void Reset(bool recursively = true)
		{
			IEnumerable<IStateObject> children = recursively
				? childStateObjects.Where(x => !x.isDerivedState)
				: childStateObjects.Where(x => (x.isLeafObject || x.isIndexedCollection) && !x.isDerivedState);
			foreach (IStateObject child in children)
			{
				child.Reset(recursively);
			}
		}

		public override void CopyTo(IStateObject other)
		{
			foreach (KeyValuePair<string, IStateObject> entry in _childStateProperties)
			{
				if (other.TryFindChild(entry.Key, out IStateObject child))
				{
					entry.Value.CopyTo(child);
				}
			}
		}

		public static IEnumerable<PropertyInfo> GetChildStatePropertyInfo(Type stateObjectType)
		{
			if (!typeof(StateObject).IsAssignableFrom(stateObjectType))
			{
				throw new Exception("Type " + stateObjectType.Name + " is not derived from " + typeof(StateObject).Name);
			}
			return stateObjectType.GetTypeInfo().DeclaredProperties.Where(p => p.SetMethod != null && typeof(IStateObject).IsAssignableFrom(p.PropertyType) && p.Name != "parentStateObject");
		}
	}
}
