using System;

namespace SpatialSys.ObservableState
{
	public interface IStatePrimitive : IStateObject
	{
		Type valueType { get; }

		int valueTypeID { get; }

		byte syncRate { get; set; }

		object GetValue();

		void SetValue(object value);

		IStateOperation AllocateSetOperationWithCurrentValue(StateOperationPool pool);
	}
}
