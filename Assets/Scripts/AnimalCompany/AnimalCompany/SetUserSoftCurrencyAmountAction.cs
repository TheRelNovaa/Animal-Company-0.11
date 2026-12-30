namespace AnimalCompany
{
	public class SetUserSoftCurrencyAmountAction : BaseAction
	{
		private int _amount;

		public SetUserSoftCurrencyAmountAction(int amount)
		{
			_amount = amount;
		}

		public override void Execute(AppState state)
		{
			state.user.wallet.softCurrency.value = _amount;
		}
	}
}
