using System;
using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public class AppStartupCompletedAction : BaseSetAction<bool>
	{
		public AppStartupCompletedAction(bool value)
			: base(state => state.startupCompleted, value)
		{
		}
	}
}
