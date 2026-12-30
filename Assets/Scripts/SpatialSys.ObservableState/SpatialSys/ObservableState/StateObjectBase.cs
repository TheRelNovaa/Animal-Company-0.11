using System;
using System.Collections.Generic;
using SimpleJSON;

namespace SpatialSys.ObservableState
{
	public abstract class StateObjectBase : IStateObject
	{
		private bool _isSensitiveData;

		private static char[] PATH_SPLIT_SEPARATOR = new char[1] { '/' };

		private static readonly Stack<IStateObject> _jsonStateStack = new Stack<IStateObject>();

		public string stateName { get; private set; }

		public string stateNameFull { get; private set; }

		public bool stateChangedSelf { get; set; }

		public IStateObject parentStateObject { get; private set; }

		public abstract int childCount { get; }

		public abstract IEnumerable<IStateObject> childStateObjects { get; }

		public IStateRoot root { get; protected set; }

		public virtual IStateSerialization serialization => root?.serialization;

		public bool disposed { get; private set; }

		public abstract bool isLeafObject { get; }

		public abstract bool isIndexedCollection { get; }

		public abstract bool isDerivedState { get; }

		public bool serialize { get; private set; }

		public bool isSensitiveData
		{
			get
			{
				if (parentStateObject != null && parentStateObject.isSensitiveData)
				{
					return true;
				}
				return _isSensitiveData;
			}
			set
			{
				_isSensitiveData = value;
			}
		}

		protected StateObjectBase()
		{
		}

		protected StateObjectBase(IStateObject parent, string stateName)
		{
			InternalInitialize(parent, stateName, true);
		}

		internal virtual void InternalInitialize(IStateObject parent, string stateName, bool serialize)
		{
			parentStateObject = parent;
			this.stateName = stateName;
			root = parent is IStateRoot stateRoot ? stateRoot : parent?.root;
			stateNameFull = parentStateObject == null ? stateName : parent.stateNameFull + "/" + stateName;
			this.serialize = serialize;
		}

		internal virtual void InternalPostInitialize()
		{
			PostInitialize();
			foreach (IStateObject child in childStateObjects)
			{
				(child as StateObjectBase).InternalPostInitialize();
			}
			if (!isDerivedState)
			{
				Reset(false);
			}
		}

		protected virtual void PostInitialize()
		{
		}

		public virtual void InternalDispose()
		{
			disposed = true;
			root.context.RegisterDisposeOperation(this);
			foreach (IStateObject child in childStateObjects)
			{
				(child as StateObjectBase).InternalDispose();
			}
			parentStateObject = null;
		}

		public abstract void ApplyOperation(IStateOperation operation);

		public JSONNode ToJSON(IList<IStateObject> filterStates, bool includeSyncRate = true)
		{
			if (filterStates != null && filterStates.Count > 0)
			{
				JSONObject result = new JSONObject();
				int count = filterStates.Count;
				for (int i = 0; i < count; i++)
				{
					IStateObject state = filterStates[i];
					lock (_jsonStateStack)
					{
						_jsonStateStack.Clear();
						IStateObject current = state;
						while (current != null)
						{
							current = current.parentStateObject;
							if (current == this)
							{
								break;
							}
							_jsonStateStack.Push(current);
						}
						if (current == null)
						{
							continue;
						}
						JSONNode node = result;
						int depth = _jsonStateStack.Count;
						for (int j = 0; j < depth; j++)
						{
							node = node[_jsonStateStack.Pop().stateName];
						}
						node[state.stateName] = state.ToJSON((Predicate<IStateObject>)null, includeSyncRate);
					}
				}
				return result;
			}
			return ToJSON((Predicate<IStateObject>)null, includeSyncRate);
		}

		public abstract JSONNode ToJSON(Predicate<IStateObject> filter = null, bool includeSyncRate = true);

		public abstract void FromJSON(JSONNode json);

		public bool HasStateChangedDownstream()
		{
			if (childCount == 0)
			{
				return false;
			}
			foreach (IStateObject child in childStateObjects)
			{
				if (child.stateChangedSelf || (child as StateObjectBase).HasStateChangedDownstream())
				{
					return true;
				}
			}
			return false;
		}

		public bool HasStateChangedUpstream()
		{
			for (IStateObject current = parentStateObject; current != null; current = current.parentStateObject)
			{
				if (current.stateChangedSelf)
				{
					return true;
				}
			}
			return false;
		}

		public bool IsChildOf(IStateObject parent)
		{
			for (IStateObject current = this; current != null; current = current.parentStateObject)
			{
				if (current == parent)
				{
					return true;
				}
			}
			return false;
		}

		public bool TryFindChildByPath(string relativePath, out IStateObject result)
		{
			string[] parts = relativePath.Split(PATH_SPLIT_SEPARATOR, StringSplitOptions.RemoveEmptyEntries);
			IStateObject current = this;
			for (int i = parts[0] == stateName ? 1 : 0; i < parts.Length; i++)
			{
				current = FindChild(current, parts[i]);
				if (current == null)
				{
					break;
				}
			}
			result = current;
			return current != null;
		}

		private IStateObject FindChild(IStateObject stateObject, string stateName)
		{
			foreach (IStateObject child in stateObject.childStateObjects)
			{
				if (child.stateName == stateName)
				{
					return child;
				}
			}
			return null;
		}

		public abstract bool TryFindChild(object childObjectKey, out IStateObject result);

		public abstract void Reset(bool recursively = true);

		public abstract void CopyTo(IStateObject other);
	}
}
