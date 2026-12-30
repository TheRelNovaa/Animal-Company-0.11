using System.Collections.Generic;

namespace SpatialSys.ObservableState
{
	public class NoOpObservationContext : IStateObservationContext
	{
		public bool allowChanges { get; set; }

		public List<IStateOperation> observedOperations => new List<IStateOperation>();

		public void RegisterObserver(ObserverDelegate observer, ObservationScope scope, params IStateObject[] state)
		{
		}

		public void RegisterKeyObserver(ObserverDelegate observer, object key, ObservationScope scope, params IStateDictionary[] dictionaries)
		{
		}

		public void RegisterDerivedStateObserver(IStateObject derivedState, ObserverDelegate observer, ObservationScope scope, params IStateObject[] state)
		{
		}

		public void RegisterDerivedStateKeyObserver(IStateObject derivedState, ObserverDelegate observer, object key, ObservationScope scope, params IStateObject[] state)
		{
		}

		public void DeregisterObserver(ObserverDelegate observer)
		{
		}

		public void RegisterSetOperation<T>(IStatePrimitive prim, T value, int valueTypeID)
		{
		}

		public void RegisterSetOperation<T>(IStatePrimitive prim, IReadOnlyList<T> value, int valueTypeID)
		{
		}

		public void RegisterSetSyncRateOperation(IStatePrimitive prim, byte syncRate)
		{
		}

		public void RegisterMathAddOperation<T>(IStatePrimitive prim, T value, int valueTypeID)
		{
		}

		public void RegisterMathMultiplyOperation<T>(IStatePrimitive prim, T value, int valueTypeID)
		{
		}

		public void RegisterAddOperation<TKey>(IStateDictionary dict, TKey key, int keyTypeID)
		{
		}

		public void RegisterAddOperation<T>(IStatePrimitiveSet set, T value, int valueTypeID)
		{
		}

		public void RegisterRemoveOperation<TKey>(IStateDictionary dict, TKey key, int keyTypeID)
		{
		}

		public void RegisterRemoveOperation<T>(IStatePrimitiveSet set, T value, int valueTypeID)
		{
		}

		public void RegisterInsertOperation(IStateList list, int index)
		{
		}

		public void RegisterDeleteOperation(IStateList list, int index)
		{
		}

		public void RegisterDisposeOperation(IStateObject state)
		{
		}

		public void NotifyObserversAndReset(bool logObservers = true, bool rethrowObserverExceptions = false)
		{
		}

		public void ClearObservedChanges()
		{
		}
	}
}
