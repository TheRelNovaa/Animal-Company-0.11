using System;
using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public class SetUserDailyRewardEligibilityAction : BaseSetAction<bool>
	{
		public SetUserDailyRewardEligibilityAction(bool value)
			: base(s => s.user.canClaimDailyReward, value)
		{
		}
	}
}
