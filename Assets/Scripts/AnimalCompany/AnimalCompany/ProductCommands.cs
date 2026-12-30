using UnityEngine;
using SimpleJSON;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AnimalCompany.API;
using Nakama;
using Oculus.Platform;
using Oculus.Platform.Models;
using SpatialSys.CommandLib;

namespace AnimalCompany
{
	public static class ProductCommands
	{
		private class PurchaseProductCommand : CustomCoroutineCommand
		{
			private string _productID;

			public bool success { get; private set; }

			public PurchaseProductError errorCode { get; private set; }

			public PurchaseProductCommand(string productID)
			{
				_productID = productID;
			}

			public override IEnumerator<Command> ExecuteAsync()
			{
				Log.Info(LogChannel.IAP, "Purchasing product: " + _productID);
				Analytics.Track("PurchaseProductStarted", new Dictionary<string, object> { { "ProductID", _productID } });
				Purchase purchase = null;
				bool launchCheckoutFlowCompleted = false;
				IAP.LaunchCheckoutFlow(_productID).OnComplete(result =>
				{
					if (result.IsError)
					{
						JSONNode json = JSON.Parse(result.GetError()?.Message);
						if (json != null && json["category"].Value == "user_canceled")
						{
							Analytics.Track("PurchaseProductCancelled", new Dictionary<string, object> { { "ProductID", _productID } });
							errorCode = PurchaseProductError.MetaQuestCheckoutCanceled;
							Log.Info(LogChannel.IAP, "Checkout flow canceled by user", new Dictionary<string, object> { { "productID", _productID } });
							Cancel();
						}
						errorCode = PurchaseProductError.MetaQuestCheckoutFlowFailed;
						Log.Error(LogChannel.IAP, $"Failed to launch checkout flow; isError={result.IsError} msgType={result.Type}", new Dictionary<string, object>
						{
							{ "productID", _productID },
							{ "errorCode", result.GetError()?.Code },
							{ "errorHttpCode", result.GetError()?.HttpCode },
							{ "errorMessage", result.GetError()?.Message }
						});
						Abort(new Exception("Failed to launch checkout flow"));
					}
					else
					{
						purchase = result.GetPurchase();
					}
					launchCheckoutFlowCompleted = true;
				});
				while (!launchCheckoutFlowCompleted)
				{
					yield return null;
				}
				TaskCommand<AnimalCompanyAPI.ValidatePurchaseMetaQuestResponse> validateCmd = Commands.Task("ValidatePurchaseMetaQuest", token => App.api.ValidatePurchaseMetaQuestAsync(App.apiSession, App.state.user.platformUserID, purchase, null, token));
				yield return validateCmd;
				if (!validateCmd.result.valid)
				{
					errorCode = PurchaseProductError.UnexpectedApiError;
					Log.Error(LogChannel.IAP, "Failed to validate purchase", new Dictionary<string, object> { { "productID", _productID } });
					Abort(new Exception("Failed to validate purchase"));
					yield break;
				}
				Analytics.Track("PurchaseProductSuccess", new Dictionary<string, object> { { "ProductID", _productID } });
				NetworkVFX.PlayVFX(NetworkVFXType.Explosion_Coins, GorillaLocomotion.Player.Instance.transform.position, Quaternion.identity);
				SFXManager.PlaySFXAsRPC("ProductPurchaseSuccess", GorillaLocomotion.Player.Instance.transform.position, 1f);
				TaskCommand<Nakama.IApiAccount> getAccountCmd = Commands.Task("GetAccount", token => App.api.GetAccountAsync(App.apiSession, null, token));
				getAccountCmd.propagateAbortToParents = false;
				yield return getAccountCmd;
				if (!getAccountCmd.isAborted)
				{
					App.ExecuteAction(new UpdateUserAccountAction(getAccountCmd.result));
				}
				TaskCommand<ApiUserInventory> getInventoryCmd = Commands.Task("GetInventory", token => App.api.GetInventoryAsync(App.apiSession, token));
				getInventoryCmd.propagateAbortToParents = false;
				yield return getInventoryCmd;
				if (!getInventoryCmd.isAborted)
				{
					App.ExecuteAction(new UpdateUserInventoryAction(getInventoryCmd.result));
				}
			}

			protected override void Finally()
			{
				base.Finally();
				success = !isAborted && !isCancelled;
				if (isAborted)
				{
					Analytics.Track("PurchaseProductFailed", new Dictionary<string, object> { { "ProductID", _productID }, { "ErrorCode", errorCode } });
				}
			}
		}

		public enum PurchaseProductError
		{
			None = 0,
			Unknown = 1,
			UnexpectedApiError = 2,
			UnexpectedClientError = 3,
			MetaQuestCheckoutCanceled = 4,
			MetaQuestCheckoutFlowFailed = 5,
			MetaQuestConsumePurchaseFailed = 6
		}

		public static Command PurchaseProduct(string productID)
		{
			return new PurchaseProductCommand(productID);
		}
	}
}
