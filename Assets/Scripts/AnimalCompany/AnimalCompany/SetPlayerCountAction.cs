using System;
using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public class SetPlayerCountAction : BaseSetAction<int>
	{
		public SetPlayerCountAction(int playerCount)
			: base(s => s.netSession.playerCount, playerCount)
		{
		}
	}
}
