using UnityEngine;
using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AnimalCompany.API;
using SpatialSys.CommandLib;
using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public static class AnimalLabCartCommands
	{
		private class PruchaseAndSpawnDraftAvatarCommand : CustomCoroutineCommand
		{
			public override IEnumerator<Command> ExecuteAsync()
			{
				TempStateRoot<UserAvatarState> draftSnapshot = new TempStateRoot<UserAvatarState>();
				App.state.user.draftAvatar.CopyTo(draftSnapshot.state);
				HashSet<AvatarItemState> cartItems = AvatarItemUtil.GetItemsToPurchaseForDraftAvatar();
				if (!AvatarItemUtil.ValidateCart(cartItems))
				{
					Log.Error(LogChannel.AvatarSystem, "Attempted to purchase avatar items, but the cart has invalid items (products).");
					yield break;
				}
				if (cartItems.Count > 0)
				{
					string[] itemIDs = cartItems.Select(item => item.id.value).ToArray();
					TaskCommand<AnimalCompanyAPI.PurchaseAvatarItemsResponse> purchaseCmd = Commands.Task(token => App.api.PurchaseAvatarItemsAsync(App.apiSession, itemIDs, token));
					yield return purchaseCmd;
					if (!purchaseCmd.result.succeeded)
					{
						Log.Error(LogChannel.API, $"API request to purchase avatar items failed: {purchaseCmd.result.errorCode}");
						yield break;
					}
					SFXManager.PlaySFXAsRPC("ProductPurchaseSuccess", GorillaLocomotion.Player.Instance.transform.position, 1f);
					App.ExecuteActionOrDelay(new AnimalLabCartActions.UpdateUserInventoryAction(purchaseCmd.result.inventoryAvatarItems));
					App.ExecuteActionOrDelay(new AnimalLabCartActions.UpdateUserWalletAction(purchaseCmd.result.wallet.softCurrency, purchaseCmd.result.wallet.hardCurrency));
				}
				TaskCommand<AnimalCompanyAPI.UpdateAvatarResponse> updateCmd = Commands.Task(token => App.api.UpdateAvatarAsync(App.apiSession, draftSnapshot.state.ToApiModel(), token));
				yield return updateCmd;
				if (!updateCmd.result.succeeded)
				{
					Log.Error(LogChannel.AvatarSystem, $"Failed to update avatar on API after purchase. The purchase was succesful, but the api couldnt validate the avatar update: {updateCmd.result.errorCode}");
					App.ExecuteActionOrDelay(new CopyEquippedAvatarToDraftAction());
					if (TeleportTarget.TryGetTeleportTarget(TeleTarget.Lab_RespawnTube, out Transform failTarget))
					{
						GorillaLocomotion.Player.Instance.playerController.Respawn(failTarget.position);
					}
					yield break;
				}
				App.ExecuteActionOrDelay(new AnimalLabCartActions.CopyDraftSnapshotToLocalAvatarAction(draftSnapshot.state));
				NetworkVFX.PlayVFX(NetworkVFXType.MeatExplosion_1, GorillaLocomotion.Player.Instance.transform.position, Quaternion.identity);
				if (TeleportTarget.TryGetTeleportTarget(TeleTarget.Lab_RespawnTube, out Transform target))
				{
					GorillaLocomotion.Player.Instance.playerController.Respawn(target.position);
				}
				Log.Debug(LogChannel.AvatarSystem, "Animal Lab spawn successful.");
				Analytics.Track("Succesful Avatar Spawn");
				if (cartItems.Count > 0)
				{
					Analytics.Track("Succesful Avatar Purchase", new Dictionary<string, object> { { "itemIDs", string.Join(",", cartItems.Select(item => item.id.value)) } });
				}
			}
		}

		public static Command PurchaseAndSpawnDraftAvatar()
		{
			return new PruchaseAndSpawnDraftAvatarCommand();
		}
	}
}
