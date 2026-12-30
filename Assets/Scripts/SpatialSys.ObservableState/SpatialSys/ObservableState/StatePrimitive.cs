using System.Linq;
using System;
using System.Collections.Generic;
using SimpleJSON;

namespace SpatialSys.ObservableState
{
	public sealed class StatePrimitive<T> : StateObjectBase, IStatePrimitive, IStateObject, IDerivableState
	{
		private T _value;

		private byte _syncRate;

		private PrimitiveOperators.Operators<T> _operators;

		private ObserverDelegate _derivedStateObserver;

		public override int childCount => 0;

		public override IEnumerable<IStateObject> childStateObjects => Enumerable.Empty<IStateObject>();

		public override bool isLeafObject => true;

		public override bool isIndexedCollection => false;

		public T value
		{
			get
			{
				return _value;
			}
			set
			{
				if (_operators.equals(_value, value))
				{
					return;
				}
				_value = value;
				stateChangedSelf = true;
				root.context.RegisterSetOperation<T>(this, value, valueTypeID);
			}
		}

		public Type valueType { get; } = typeof(T);

		public int valueTypeID { get; private set; }

		public byte syncRate
		{
			get
			{
				return _syncRate;
			}
			set
			{
				if (_syncRate == value)
				{
					return;
				}
				_syncRate = value;
				root.context.RegisterSetSyncRateOperation(this, value);
			}
		}

		public override bool isDerivedState => _derivedStateObserver != null;

		public static implicit operator T(StatePrimitive<T> value)
		{
			return value.value;
		}

		public StatePrimitive()
		{
		}

		public StatePrimitive(IStateObject parent, string stateName) : base(parent, stateName)
		{
		}

		internal override void InternalInitialize(IStateObject parent, string stateName, bool serialize)
		{
			Type type = typeof(T);
			if (!type.IsValueType && type != typeof(string))
			{
				throw new ArgumentException("StatePrimitive can only be used with value types (used " + type.FullName + ")");
			}
			PrimitiveOperators.TryGet(out _operators);
			if (_operators == null)
			{
				_operators = new PrimitiveOperators.Operators<T>
				{
					equals = (T a, T b) => object.Equals(a, b)
				};
			}
			base.InternalInitialize(parent, stateName, serialize);
			valueTypeID = root.typeIDManifest.GetIDForType(valueType);
		}

		public override void InternalDispose()
		{
			base.InternalDispose();
			if (isDerivedState)
			{
				root.context.DeregisterObserver(_derivedStateObserver);
			}
		}

		public override void ApplyOperation(IStateOperation operation)
		{
			switch (operation.opType)
			{
				case OperationType.Set:
					value = (operation as StateOperation<T>).param1;
					break;
				case OperationType.Dispose:
					break;
				case OperationType.SetSyncRate:
					syncRate = (operation as StateOperation<byte>).param1;
					break;
				case OperationType.MathAdd:
					Add((operation as StateOperation<T>).param1);
					break;
				case OperationType.MathMultiply:
					Multiply((operation as StateOperation<T>).param1);
					break;
				default:
					throw new InvalidOperationException(string.Format("Unsupported operation type '{0}' for {1} on {2}", operation.opType, "StatePrimitive", stateNameFull));
			}
		}

		public IStateOperation AllocateSetOperationWithCurrentValue(StateOperationPool pool)
		{
			return pool.AllocateInstance(this, OperationType.Set, _value, valueTypeID);
		}

		public object GetValue()
		{
			return _value;
		}

		public void SetValue(object value)
		{
			this.value = (T)value;
		}

		public void Add(T value)
		{
			if (_operators.add == null)
			{
				InvalidOperationException ex = new InvalidOperationException(string.Format("Cannot apply operation {0} to type {1}; You may need to register one with PrimitiveOperators.Register<T>(..)", OperationType.MathAdd, typeof(T).FullName));
				ex.Data["stateName"] = stateNameFull;
				throw ex;
			}
			if (_syncRate != 0)
			{
				InvalidOperationException ex2 = new InvalidOperationException("Math operations are not supported when sync rate is not 0");
				ex2.Data["stateName"] = stateNameFull;
				throw ex2;
			}
			T result = _operators.add(_value, value);
			if (_operators.equals(_value, result))
			{
				return;
			}
			_value = result;
			stateChangedSelf = true;
			root.context.RegisterMathAddOperation(this, value, valueTypeID);
		}

		public void Multiply(T value)
		{
			if (_operators.multiply == null)
			{
				InvalidOperationException ex = new InvalidOperationException(string.Format("Cannot apply operation {0} to type {1}; You may need to register one with PrimitiveOperators.Register<T>(..)", OperationType.MathMultiply, typeof(T).FullName));
				ex.Data["stateName"] = stateNameFull;
				throw ex;
			}
			if (_syncRate != 0)
			{
				InvalidOperationException ex2 = new InvalidOperationException("Math operations are not supported when sync rate is not 0");
				ex2.Data["stateName"] = stateNameFull;
				throw ex2;
			}
			T result = _operators.multiply(_value, value);
			if (_operators.equals(_value, result))
			{
				return;
			}
			_value = result;
			stateChangedSelf = true;
			root.context.RegisterMathMultiplyOperation(this, value, valueTypeID);
		}

		public override JSONNode ToJSON(Predicate<IStateObject> filter = null, bool includeSyncRate = true)
		{
			try
			{
				JSONNode json = serialization.PrimitiveToJSON(_value);
				if (_syncRate == 0 || !includeSyncRate)
				{
					return json;
				}
				JSONObject result = new JSONObject();
				result.Add("value", json);
				result.Add("syncRate", new JSONNumber(_syncRate));
				return result;
			}
			catch (Exception inner)
			{
				throw new StateSerializationException("Failed to serialize stateNameFull=" + stateNameFull + " Type=" + typeof(T).FullName, inner);
			}
		}

		public override void FromJSON(JSONNode json)
		{
			if (isDerivedState)
			{
				return;
			}
			try
			{
				if (json.IsObject)
				{
					value = serialization.PrimitiveFromJSON<T>(json["value"]);
					_syncRate = (byte)json["syncRate"].AsInt;
				}
				else
				{
					value = serialization.PrimitiveFromJSON<T>(json);
				}
			}
			catch (Exception inner)
			{
				throw new StateSerializationException("Failed to deserialize stateNameFull=" + stateNameFull + " Type=" + typeof(T).FullName, inner);
			}
		}

		public override string ToString()
		{
			if (isSensitiveData)
			{
				return GetType().Name + "[value=REDACTED]";
			}
			return string.Format("{0}[value={1}]", GetType().Name, _value);
		}

		public override bool TryFindChild(object childObjectKey, out IStateObject result)
		{
			result = null;
			return false;
		}

		public override void Reset(bool recursively = true)
		{
			value = default(T);
			syncRate = 0;
		}

		public override void CopyTo(IStateObject other)
		{
			if (other.isDerivedState)
			{
				return;
			}
			StatePrimitive<T> otherPrimitive = (StatePrimitive<T>)other;
			otherPrimitive.value = _value;
			otherPrimitive.syncRate = _syncRate;
		}

		private void RegisterDerivedState(ObserverDelegate observer, ObservationScope scope, IStateObject[] state)
		{
			if (_derivedStateObserver != null)
			{
				throw new Exception(stateNameFull + " is already registered as derived state.");
			}
			_derivedStateObserver = observer;
			root.context.RegisterDerivedStateObserver(this, _derivedStateObserver, scope, state);
		}

		public void RegisterDerivedState(ObserverDelegate observer, params IStateObject[] state)
		{
			RegisterDerivedState(observer, ObservationScope.All, state);
		}

		public void RegisterDerivedStateSelf(ObserverDelegate observer, params IStateObject[] state)
		{
			RegisterDerivedState(observer, ObservationScope.Self, state);
		}

		public void RegisterDerivedStateChildren(ObserverDelegate observer, params IStateObject[] state)
		{
			RegisterDerivedState(observer, ObservationScope.Children, state);
		}
	}
}
