using System;
using System.Collections.Generic;

namespace SpatialSys.ObservableState.Utilities
{
	public class DictionaryObserverHelper<TKey, TValue> where TValue : IStateObject
	{
		public delegate void KeyObserverDelegate(TKey key, StateChangedEventArgs args);

		private StateDictionary<TKey, TValue> _dict;

		private Func<TValue, IStateObject[]> _stateSelector;

		private KeyObserverDelegate _keyObserver;

		private Dictionary<TKey, ObserverDelegate> _entryObservers = new Dictionary<TKey, ObserverDelegate>();

		public DictionaryObserverHelper(StateDictionary<TKey, TValue> dict, Func<TValue, IStateObject> stateSelector, KeyObserverDelegate observer) : this(dict, (TValue x) => new IStateObject[1] { stateSelector(x) }, observer)
		{
		}

		public DictionaryObserverHelper(StateDictionary<TKey, TValue> dict, KeyObserverDelegate observer) : this(dict, (TValue x) => new IStateObject[1] { x }, observer)
		{
		}

		public DictionaryObserverHelper(StateDictionary<TKey, TValue> dict, Func<TValue, IStateObject[]> stateSelector, KeyObserverDelegate observer)
		{
			_dict = dict;
			_stateSelector = stateSelector;
			_keyObserver = observer;
			_dict.root.context.RegisterObserver(HandleObservedDictionaryChanged, ObservationScope.Self, _dict);
		}

		public void Deregister()
		{
			foreach (ObserverDelegate observer in _entryObservers.Values)
			{
				_dict.root.context.DeregisterObserver(observer);
			}
			_dict.root.context.DeregisterObserver(HandleObservedDictionaryChanged);
		}

		private void HandleObservedDictionaryChanged(StateChangedEventArgs args)
		{
			if (args.initialize)
			{
				foreach (TKey key in _dict.Keys)
				{
					AddObserverIfNecessary(key);
				}
				return;
			}
			foreach (IStateOperation operation in args.operations)
			{
				if (operation.opType == OperationType.Add)
				{
					AddObserverIfNecessary(((StateOperation<TKey>)operation).param1);
				}
				else if (operation.opType == OperationType.Remove)
				{
					RemoveObserverIfNecessary(((StateOperation<TKey>)operation).param1);
				}
			}
		}

		private void AddObserverIfNecessary(TKey key)
		{
			if (_entryObservers.ContainsKey(key))
			{
				return;
			}
			if (_dict.TryGetValue(key, out TValue value))
			{
				ObserverDelegate observer = delegate(StateChangedEventArgs args)
				{
					_keyObserver(key, args);
				};
				_entryObservers.Add(key, observer);
				_dict.root.context.RegisterObserver(observer, ObservationScope.All, _stateSelector(value));
			}
		}

		private void RemoveObserverIfNecessary(TKey key)
		{
			if (!_entryObservers.TryGetValue(key, out ObserverDelegate observer))
			{
				return;
			}
			_entryObservers.Remove(key);
			_dict.root.context.DeregisterObserver(observer);
			observer(new StateChangedEventArgs(false, new IStateOperation[1]
			{
				new StateOperation<TKey>(_dict, OperationType.Remove, key, _dict.keyTypeID)
			}));
		}
	}
}
