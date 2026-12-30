using System.Collections.Generic;
using System;
using Nakama.TinyJson;
using AnimalCompany.API;
using Nakama;

namespace AnimalCompany
{
	public class UpdateUserAccountAction : BaseAction
	{
		private IApiAccount _account;

		public UpdateUserAccountAction(IApiAccount account)
		{
			_account = account;
		}

		public override void Execute(AppState state)
		{
			state.user.platformUserID.value = _account.CustomId;
			state.user.userID.value = _account.User.Id;
			state.user.username.value = _account.User.Username;
			state.user.displayName.value = _account.User.DisplayName;
			if (string.IsNullOrEmpty(_account.User.DisplayName))
			{
				state.user.displayName.value = _account.User.Username;
			}
			state.user.profilePictureURL.value = _account.User.AvatarUrl;
			if (!string.IsNullOrEmpty(_account.User.Metadata))
			{
				try
				{
					state.user.isDeveloper.value = _account.User.Metadata.FromJson<ApiUserMetadata>().isDeveloper;
				}
				catch (Exception ex)
				{
					Log.Error("Failed to parse user metadata", ex, new Dictionary<string, object>
					{
						{ "userID", _account.User.Id },
						{ "metadata", _account.User.Metadata }
					});
				}
			}
			if (!string.IsNullOrEmpty(_account.Wallet))
			{
				try
				{
					ApiUserWallet wallet = _account.Wallet.FromJson<ApiUserWallet>();
					state.user.wallet.softCurrency.value = wallet.softCurrency;
					state.user.wallet.hardCurrency.value = wallet.hardCurrency;
				}
				catch (Exception ex)
				{
					Log.Error("Failed to parse user wallet", ex, new Dictionary<string, object>
					{
						{ "userID", _account.User.Id },
						{ "wallet", _account.Wallet }
					});
				}
			}
		}
	}
}
