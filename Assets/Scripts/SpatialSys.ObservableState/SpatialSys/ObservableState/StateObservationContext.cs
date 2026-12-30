using System.Linq;
using System;
using System.Collections.Generic;
using System.Text;

namespace SpatialSys.ObservableState
{
	public class StateObservationContext : IStateObservationContext
	{
		private class ObserverData
		{
			public ObservationScope scope;

			public long order;

			public bool isKeyObserver;

			public object key;

			public bool isDerivedStateObserver;

			public IStateObject derivedState;

			public ObserverDelegate observerMethod { get; private set; }

			public HashSet<IStateObject> observedState { get; private set; } = new HashSet<IStateObject>();

			public HashSet<IStateObject> inheritedObservedState { get; private set; } = new HashSet<IStateObject>();

			public List<IStateOperation> pendingOperations { get; private set; } = new List<IStateOperation>();

			public bool disposed { get; private set; }

			public ObserverData(ObserverDelegate observerMethod)
			{
				this.observerMethod = observerMethod;
			}

			public void Dispose()
			{
				disposed = true;
			}
		}

		private class ObserverDataOrderComparer : IComparer<ObserverData>
		{
			public int Compare(ObserverData x, ObserverData y)
			{
				return x.order.CompareTo(y.order);
			}
		}

		public static int MAX_LOG_LENGTH = 9000;

		private HashSet<IStateObject> _changedState = new HashSet<IStateObject>();

		private Dictionary<IStateObject, HashSet<ObserverData>> _objectObserverLookup = new Dictionary<IStateObject, HashSet<ObserverData>>();

		private Dictionary<ObserverDelegate, ObserverData> _observerDataLookup = new Dictionary<ObserverDelegate, ObserverData>();

		private long _observerRegisterOrder;

		private SortedSet<ObserverData> _pendingObservers = new SortedSet<ObserverData>(new ObserverDataOrderComparer());

		private IReadOnlyList<IStateOperation> _initializeOperations = new List<IStateOperation>();

		private StateOperationPool _operationPool;

		private int _byteTypeID;

		private int _intTypeID;

		private bool _allowChangesToDerivedState;

		private Queue<SortedSet<ObserverData>> _pendingDerivedStateObserverBufferPool = new Queue<SortedSet<ObserverData>>();

		private ILogger _logger;

		private StringBuilder _logStringBuilder = new StringBuilder();

		public bool allowChanges { get; set; }

		public List<IStateOperation> observedOperations { get; } = new List<IStateOperation>();

		public StateObservationContext() : this(new NoOpTypeIDManifest())
		{
		}

		public StateObservationContext(IStateTypeIDManifest typeIDManifest) : this(typeIDManifest, null)
		{
		}

		public StateObservationContext(IStateTypeIDManifest typeIDManifest, ILogger logger)
		{
			_operationPool = new StateOperationPool(typeIDManifest);
			typeIDManifest.RegisterType(typeof(byte));
			typeIDManifest.RegisterType(typeof(int));
			_byteTypeID = typeIDManifest.GetIDForType(typeof(byte));
			_intTypeID = typeIDManifest.GetIDForType(typeof(int));
			_logger = logger;
		}

		public void RegisterObserver(ObserverDelegate observer, ObservationScope scope, params IStateObject[] state)
		{
			RegisterObserver(observer, false, null, scope, state);
		}

		public void RegisterKeyObserver(ObserverDelegate observer, object key, ObservationScope scope, params IStateDictionary[] dictionaries)
		{
			RegisterObserver(observer, true, key, scope, dictionaries);
		}

		public void RegisterDerivedStateObserver(IStateObject derivedState, ObserverDelegate observer, ObservationScope scope, params IStateObject[] state)
		{
			RegisterObserver(observer, false, null, scope, state, true, derivedState);
		}

		public void RegisterDerivedStateKeyObserver(IStateObject derivedState, ObserverDelegate observer, object key, ObservationScope scope, params IStateObject[] state)
		{
			RegisterObserver(observer, true, key, scope, state, true, derivedState);
		}

		private void RegisterObserver(ObserverDelegate observer, bool isKeyObserver, object key, ObservationScope scope, IStateObject[] state, bool isDerivedStateObserver = false, IStateObject derivedState = null)
		{
			if (_observerDataLookup.ContainsKey(observer))
			{
				string method = observer.Method.ReflectedType.FullName + "." + observer.Method.Name;
				Exception ex = new Exception("Observer delegates can only be registered once. Method: " + method);
				ex.Data["ObserverMethod"] = method;
				ex.Data["ObservedState"] = string.Join(", ", state.Where((IStateObject s) => s != null).Select((IStateObject s) => s.stateNameFull));
				_logger?.Error(ex);
				throw ex;
			}
			if (_observerRegisterOrder == long.MaxValue)
			{
				_observerRegisterOrder = 0L;
				foreach (ObserverData item in _observerDataLookup.Values.OrderBy((ObserverData x) => x.order).ToList())
				{
					item.order = _observerRegisterOrder++;
				}
				List<ObserverData> pending = new List<ObserverData>(_pendingObservers);
				_pendingObservers.Clear();
				foreach (ObserverData item2 in pending)
				{
					_pendingObservers.Add(item2);
				}
			}
			ObserverData data = new ObserverData(observer);
			data.scope = scope;
			data.order = _observerRegisterOrder++;
			data.isKeyObserver = isKeyObserver;
			data.key = key;
			data.isDerivedStateObserver = isDerivedStateObserver;
			data.derivedState = derivedState;
			_observerDataLookup.Add(observer, data);
			foreach (IStateObject item3 in state)
			{
				if (item3 != null)
				{
					AddObserverToScope(item3, data, scope, false);
				}
			}
			if (isDerivedStateObserver)
			{
				bool previousAllowChanges = allowChanges;
				bool previousAllowDerived = _allowChangesToDerivedState;
				allowChanges = false;
				_allowChangesToDerivedState = true;
				observer(new StateChangedEventArgs(true, _initializeOperations));
				allowChanges = previousAllowChanges;
				_allowChangesToDerivedState = previousAllowDerived;
			}
			else
			{
				observer(new StateChangedEventArgs(true, _initializeOperations));
			}
		}

		private void AddObserverToScope(IStateObject state, ObserverData observer, ObservationScope scope, bool inherited)
		{
			(inherited ? observer.inheritedObservedState : observer.observedState).Add(state);
			if (!_objectObserverLookup.TryGetValue(state, out HashSet<ObserverData> observers))
			{
				observers = new HashSet<ObserverData>();
				_objectObserverLookup.Add(state, observers);
			}
			observers.Add(observer);
			if (observer.isKeyObserver && observer.observedState.Contains(state))
			{
				if (((IStateDictionary)state).TryGetValue(observer.key, out IStateObject value))
				{
					AddObserverToScope(value, observer, observer.scope, true);
				}
				return;
			}
			if (scope == ObservationScope.Self)
			{
				return;
			}
			ObservationScope childScope = scope == ObservationScope.Children ? ObservationScope.Self : scope;
			foreach (IStateObject child in state.childStateObjects)
			{
				AddObserverToScope(child, observer, childScope, true);
			}
		}

		public void DeregisterObserver(ObserverDelegate observer)
		{
			if (!_observerDataLookup.TryGetValue(observer, out ObserverData data))
			{
				return;
			}
			foreach (IStateObject state in data.observedState)
			{
				_objectObserverLookup[state].Remove(data);
			}
			foreach (IStateObject state2 in data.inheritedObservedState)
			{
				_objectObserverLookup[state2].Remove(data);
			}
			data.Dispose();
			_observerDataLookup.Remove(observer);
		}

		public void RegisterSetOperation<T>(IStatePrimitive prim, T value, int valueTypeID)
		{
			RegisterChange(prim, OperationType.Set, value, valueTypeID);
		}

		public void RegisterSetOperation<T>(IStatePrimitive prim, IReadOnlyList<T> value, int valueTypeID)
		{
			RegisterChange(prim, OperationType.Set, value, valueTypeID);
		}

		public void RegisterSetSyncRateOperation(IStatePrimitive prim, byte syncRate)
		{
			RegisterChange(prim, OperationType.SetSyncRate, syncRate, _byteTypeID);
		}

		public void RegisterMathAddOperation<T>(IStatePrimitive prim, T value, int valueTypeID)
		{
			RegisterChange(prim, OperationType.MathAdd, value, valueTypeID);
		}

		public void RegisterMathMultiplyOperation<T>(IStatePrimitive prim, T value, int valueTypeID)
		{
			RegisterChange(prim, OperationType.MathMultiply, value, valueTypeID);
		}

		public void RegisterAddOperation<TKey>(IStateDictionary dict, TKey key, int keyTypeID)
		{
			RegisterChange(dict, OperationType.Add, key, keyTypeID);
		}

		public void RegisterAddOperation<TKey>(IStatePrimitiveSet set, TKey value, int valueTypeID)
		{
			RegisterChange(set, OperationType.Add, value, valueTypeID);
		}

		public void RegisterRemoveOperation<TKey>(IStateDictionary dict, TKey key, int keyTypeID)
		{
			RegisterChange(dict, OperationType.Remove, key, keyTypeID);
		}

		public void RegisterRemoveOperation<TKey>(IStatePrimitiveSet set, TKey value, int valueTypeID)
		{
			RegisterChange(set, OperationType.Remove, value, valueTypeID);
		}

		public void RegisterInsertOperation(IStateList list, int index)
		{
			RegisterChange(list, OperationType.Insert, index, _intTypeID);
		}

		public void RegisterDeleteOperation(IStateList list, int index)
		{
			RegisterChange(list, OperationType.Delete, index, _intTypeID);
		}

		public void RegisterDisposeOperation(IStateObject state)
		{
			RegisterChange(state, OperationType.Dispose, 0, _intTypeID);
		}

		private void RegisterChange<T>(IStateObject state, OperationType opType, T param1, int param1TypeID)
		{
			if (!allowChanges && !state.isDerivedState)
			{
				throw new InvalidOperationException("Changes to state are only allowed through when allowChanges is set to true. State: " + state.stateNameFull);
			}
			if (state.isDerivedState && opType != OperationType.Dispose && !_allowChangesToDerivedState)
			{
				throw new InvalidOperationException("Changes cannot be made directly to derived state. State: " + state.stateNameFull);
			}
			if ((opType == OperationType.Insert && state is IStateList) || (opType == OperationType.Add && state is IStateDictionary))
			{
				RegisterObserversForNewState(state, param1);
			}
			_changedState.Add(state);
			IStateOperation operation = _operationPool.AllocateInstance(state, opType, param1, param1TypeID);
			observedOperations.Add(operation);
			if (!_objectObserverLookup.TryGetValue(state, out HashSet<ObserverData> observers))
			{
				return;
			}
			SortedSet<ObserverData> derivedObservers = null;
			foreach (ObserverData observer in observers)
			{
				if (observer.isKeyObserver && observer.observedState.Contains(state) && !object.Equals(observer.key, param1))
				{
					continue;
				}
				if (observer.isDerivedStateObserver)
				{
					if (derivedObservers == null)
					{
						derivedObservers = AllocateDerivedStateObserverBuffer();
					}
					derivedObservers.Add(observer);
				}
				else
				{
					observer.pendingOperations.Add(operation);
					_pendingObservers.Add(observer);
				}
			}
			if (derivedObservers != null)
			{
				bool previousAllowChanges = allowChanges;
				bool previousAllowDerived = _allowChangesToDerivedState;
				allowChanges = false;
				_allowChangesToDerivedState = true;
				IStateOperation[] operations = new IStateOperation[1] { operation };
				foreach (ObserverData observer2 in derivedObservers)
				{
					if (!observer2.disposed)
					{
						observer2.observerMethod(new StateChangedEventArgs(false, operations));
					}
				}
				_allowChangesToDerivedState = previousAllowDerived;
				allowChanges = previousAllowChanges;
				DeallocateDerivedStateObserverBuffer(derivedObservers);
			}
			if (opType == OperationType.Dispose)
			{
				foreach (ObserverData observer3 in observers)
				{
					observer3.observedState.Remove(state);
					observer3.inheritedObservedState.Remove(state);
				}
				_objectObserverLookup.Remove(state);
			}
		}

		private SortedSet<ObserverData> AllocateDerivedStateObserverBuffer()
		{
			if (_pendingDerivedStateObserverBufferPool.Count == 0)
			{
				return new SortedSet<ObserverData>(new ObserverDataOrderComparer());
			}
			return _pendingDerivedStateObserverBufferPool.Dequeue();
		}

		private void DeallocateDerivedStateObserverBuffer(SortedSet<ObserverData> derivedStateObserverBuffer)
		{
			derivedStateObserverBuffer.Clear();
			_pendingDerivedStateObserverBufferPool.Enqueue(derivedStateObserverBuffer);
		}

		private void RegisterObserversForNewState<T>(IStateObject parentState, T param1)
		{
			IStateKeyedCollection<T> collection = parentState as IStateKeyedCollection<T>;
			if (collection == null)
			{
				throw new InvalidOperationException(string.Format("{0} should only be called for additions to KeyedCollections. State: {1}, Key: {2}", "RegisterObserversForNewState", parentState.stateNameFull, param1));
			}
			if (!collection.TryFindChild(param1, out IStateObject child))
			{
				return;
			}
			if (!_objectObserverLookup.TryGetValue(parentState, out HashSet<ObserverData> observers))
			{
				return;
			}
			foreach (ObserverData observer in observers)
			{
				if (observer.disposed)
				{
					continue;
				}
				if (observer.isKeyObserver && observer.observedState.Contains(parentState))
				{
					if (object.Equals(param1, observer.key))
					{
						AddObserverToScope(child, observer, observer.scope, true);
					}
				}
				else if (observer.scope == ObservationScope.All || (observer.scope == ObservationScope.Children && observer.observedState.Contains(parentState)))
				{
					AddObserverToScope(child, observer, observer.scope == ObservationScope.All ? ObservationScope.All : ObservationScope.Self, true);
				}
			}
		}

		public void NotifyObserversAndReset(bool logObservers = true, bool rethrowObserverExceptions = false)
		{
			if (_pendingObservers.Count > 0)
			{
				if (logObservers && _logger != null && _logger.IsEnabled(LogLevel.Debug))
				{
					_logStringBuilder.Clear();
					_logStringBuilder.Append(string.Format("StateObservationContext: Notifying Operation Observers ({0} or more)", _pendingObservers.Count));
					foreach (ObserverData pendingObserver in _pendingObservers)
					{
						_logStringBuilder.Append("\n - " + pendingObserver.observerMethod.Method.ReflectedType.FullName + "." + pendingObserver.observerMethod.Method.Name);
						if (_logStringBuilder.Length > MAX_LOG_LENGTH)
						{
							_logStringBuilder.Append("\n(TRUNCATED)");
							break;
						}
					}
					_logger?.Debug(_logStringBuilder.ToString());
				}
				foreach (ObserverData pendingObserver2 in _pendingObservers)
				{
					if (pendingObserver2.disposed)
					{
						continue;
					}
					try
					{
						pendingObserver2.observerMethod(new StateChangedEventArgs(false, pendingObserver2.pendingOperations));
					}
					catch (Exception ex)
					{
						_logger?.Error("An exception occurred during an observer call", ex, new Dictionary<string, object>
						{
							{ "ObserverMethod", pendingObserver2.observerMethod.Method.ReflectedType.FullName + "." + pendingObserver2.observerMethod.Method.Name },
							{ "ObservedState", string.Join(", ", pendingObserver2.observedState.Select((IStateObject s) => s.stateNameFull)) }
						});
						if (rethrowObserverExceptions)
						{
							throw ex;
						}
					}
				}
			}
			ClearObservedChanges();
		}

		public void ClearObservedChanges()
		{
			foreach (IStateObject state in _changedState)
			{
				state.stateChangedSelf = false;
			}
			foreach (ObserverData observer in _pendingObservers)
			{
				observer.pendingOperations.Clear();
				if (observer.observedState.Count == 0)
				{
					DeregisterObserver(observer.observerMethod);
				}
			}
			_changedState.Clear();
			observedOperations.Clear();
			_pendingObservers.Clear();
			_operationPool.DeallocateAll();
		}
	}
}
