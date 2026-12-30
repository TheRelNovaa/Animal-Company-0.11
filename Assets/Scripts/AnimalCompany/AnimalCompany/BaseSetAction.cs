using System;
using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public abstract class BaseSetAction<T> : BaseAction
	{
		private Func<AppState, StatePrimitive<T>> _filter;

		private T _value;

		public BaseSetAction(Func<AppState, StatePrimitive<T>> filter, T value)
		{
			_filter = filter;
			_value = value;
		}

		public override void Execute(AppState state)
		{
			_filter(state).value = _value;
		}

		public override string ToString()
		{
			return string.Format("{0}[value={1}]", GetTypeNameStripped(GetType()), _value);
		}
	}
}
