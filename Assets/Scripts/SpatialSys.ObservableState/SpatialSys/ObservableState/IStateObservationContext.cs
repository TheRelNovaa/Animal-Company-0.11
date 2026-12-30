using System.Collections.Generic;

namespace SpatialSys.ObservableState
{
	public interface IStateObservationContext
	{
		bool allowChanges { get; set; }

		List<IStateOperation> observedOperations { get; }

		void RegisterObserver(ObserverDelegate observer, ObservationScope scope, params IStateObject[] state);

		void RegisterKeyObserver(ObserverDelegate observer, object key, ObservationScope scope, params IStateDictionary[] dictionaries);

		void RegisterDerivedStateObserver(IStateObject derivedState, ObserverDelegate observer, ObservationScope scope, params IStateObject[] state);

		void RegisterDerivedStateKeyObserver(IStateObject derivedState, ObserverDelegate observer, object key, ObservationScope scope, params IStateObject[] state);

		void DeregisterObserver(ObserverDelegate observer);

		void RegisterSetOperation<T>(IStatePrimitive prim, T value, int valueTypeID);

		void RegisterSetOperation<T>(IStatePrimitive prim, IReadOnlyList<T> value, int valueTypeID);

		void RegisterSetSyncRateOperation(IStatePrimitive prim, byte syncRate);

		void RegisterMathAddOperation<T>(IStatePrimitive prim, T value, int valueTypeID);

		void RegisterMathMultiplyOperation<T>(IStatePrimitive prim, T value, int valueTypeID);

		void RegisterAddOperation<TKey>(IStateDictionary dict, TKey key, int keyTypeID);

		void RegisterAddOperation<T>(IStatePrimitiveSet set, T value, int valueTypeID);

		void RegisterRemoveOperation<TKey>(IStateDictionary dict, TKey key, int keyTypeID);

		void RegisterRemoveOperation<T>(IStatePrimitiveSet set, T value, int valueTypeID);

		void RegisterInsertOperation(IStateList list, int index);

		void RegisterDeleteOperation(IStateList list, int index);

		void RegisterDisposeOperation(IStateObject state);

		void NotifyObserversAndReset(bool logObservers = true, bool rethrowObserverExceptions = false);

		void ClearObservedChanges();
	}
}
