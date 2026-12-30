using System;
using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public class SetApiSocketConnectedAction : BaseSetAction<bool>
	{
		public SetApiSocketConnectedAction(bool value)
			: base(state => state.apiSocketConnected, value)
		{
		}
	}
}
