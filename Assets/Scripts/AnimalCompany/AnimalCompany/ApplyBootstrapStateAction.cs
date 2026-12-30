using AnimalCompany.API;

namespace AnimalCompany
{
	public class ApplyBootstrapStateAction : BaseAction
	{
		private AnimalCompanyAPI.ClientBootstrapResponse _bootstrapResponse;

		public ApplyBootstrapStateAction(AnimalCompanyAPI.ClientBootstrapResponse bootstrapResponse)
		{
			_bootstrapResponse = bootstrapResponse;
		}

		public override void Execute(AppState state)
		{
			state.softCurrencyResetTime.value = _bootstrapResponse.softCurrencyResetTime;
			new SetUserDailyRewardEligibilityAction(_bootstrapResponse.eligibleForDailyReward).Execute(state);
		}
	}
}
