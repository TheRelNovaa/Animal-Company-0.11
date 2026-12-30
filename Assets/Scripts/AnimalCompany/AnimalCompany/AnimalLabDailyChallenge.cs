using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using AnimalCompany.API;
using Nakama;
using SpatialSys.CommandLib;
using SpatialSys.ObservableState;
using UnityEngine;

namespace AnimalCompany
{
	public class AnimalLabDailyChallenge : MonoBehaviour
	{
		public SlowHoverButton claimButton;

		public GameObject claimedMessage;

		private CommandHandle _claimRewardCommandHandle = CommandHandle.Default;

		private const string REWARD_ID = "daily";

		private void Start()
		{
			claimButton.OnActivate = (Action)Delegate.Combine(claimButton.OnActivate, new Action(ClaimReward));
			App.RegisterObserver(HandleCanClaimDailyRewardChanged, App.state.user.canClaimDailyReward);
		}

		private void OnDestroy()
		{
			App.DeregisterObserver(HandleCanClaimDailyRewardChanged);
		}

		private void HandleCanClaimDailyRewardChanged(StateChangedEventArgs args)
		{
			SetClaimed(!App.state.user.canClaimDailyReward);
		}

		private void SetClaimed(bool claimed)
		{
			claimedMessage.SetActive(claimed);
			claimButton.gameObject.SetActive(!claimed);
		}

		private void ClaimReward()
		{
			if (!_claimRewardCommandHandle.hasFinalized)
			{
				_claimRewardCommandHandle.Cancel();
			}
			_claimRewardCommandHandle = App.ExecuteCommand(Commands.Coroutine(ClaimRewardCommand));
		}

		private IEnumerator<Command> ClaimRewardCommand()
		{
			App.ExecuteActionOrDelay(new SetUserDailyRewardEligibilityAction(false));
			TaskCommand<AnimalCompanyAPI.ClaimRewardResponse> claimRewardCmd = Commands.Task(token => App.api.ClaimRewardAsync(App.apiSession, REWARD_ID, token));
			yield return claimRewardCmd;
			AnimalCompanyAPI.ClaimRewardResponse response = claimRewardCmd.result;
			if (!response.succeeded)
			{
				bool canClaim = response.errorCode != AnimalCompanyAPI.ClaimRewardResponse.ErrorCode.RewardNotFound
					&& response.errorCode != AnimalCompanyAPI.ClaimRewardResponse.ErrorCode.RewardNotClaimable
					&& response.errorCode != AnimalCompanyAPI.ClaimRewardResponse.ErrorCode.RewardTooEarly;
				App.ExecuteActionOrDelay(new SetUserDailyRewardEligibilityAction(canClaim));
				yield break;
			}
			App.ExecuteActionOrDelay(new SetUserDailyRewardEligibilityAction(false));
			NetworkVFX.PlayVFX(NetworkVFXType.Explosion_Coins, GorillaLocomotion.Player.Instance.transform.position, Quaternion.identity);
			SFXManager.PlaySFXAsRPC("ProductPurchaseSuccess", GorillaLocomotion.Player.Instance.transform.position, 1f);
			Analytics.Track("RewardClaimed", new Dictionary<string, object> { { "rewardID", REWARD_ID } });
			TaskCommand<Nakama.IApiAccount> getAccountCmd = Commands.Task("GetAccount", token => App.api.GetAccountAsync(App.apiSession, null, token));
			getAccountCmd.propagateAbortToParents = false;
			yield return getAccountCmd;
			if (!getAccountCmd.isAborted)
			{
				App.ExecuteAction(new UpdateUserAccountAction(getAccountCmd.result));
			}
		}
	}
}
