namespace AnimalCompany
{
	public static class AnimalLabCartActions
	{
		public class UpdateUserInventoryAction : BaseAction
		{
			private string[] _ownedItems;

			public UpdateUserInventoryAction(string[] ownedItems)
			{
				_ownedItems = ownedItems;
			}

			public override void Execute(AppState state)
			{
				App.state.user.inventory.FromApiModel(_ownedItems);
			}
		}

		public class UpdateUserWalletAction : BaseAction
		{
			private int _softCurrency;

			private int _hardCurrency;

			public UpdateUserWalletAction(int softCurrency, int hardCurrency)
			{
				_softCurrency = softCurrency;
				_hardCurrency = hardCurrency;
			}

			public override void Execute(AppState state)
			{
				state.user.wallet.softCurrency.value = _softCurrency;
				state.user.wallet.hardCurrency.value = _hardCurrency;
			}
		}

		public class CopyDraftSnapshotToLocalAvatarAction : BaseAction
		{
			private UserAvatarState _draftAvatar;

			public CopyDraftSnapshotToLocalAvatarAction(UserAvatarState draftAvatar)
			{
				_draftAvatar = draftAvatar;
			}

			public override void Execute(AppState state)
			{
				_draftAvatar.CopyTo(state.user.avatar);
			}
		}
	}
}
