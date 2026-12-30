using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Nakama;
using SpatialSys.CommandLib;
using SpatialSys.ObservableState;
using UnityEngine;

namespace AnimalCompany
{
	public class UserWalletMediator : MonoBehaviour
	{
		private const int SAVE_SOFT_CURRENCY_INTERVAL = 60;

		private CommandHandle _saveSoftCurrencyHandle = CommandHandle.Default;

		private int _lastSavedSoftCurrencyValue;

		private void Awake()
		{
			App.RegisterObserver(HandleUserLoggedInChanged, App.state.isLoggedIn);
		}

		private void OnDestroy()
		{
			_saveSoftCurrencyHandle.Cancel();
			App.DeregisterObserver(HandleUserLoggedInChanged);
			App.DeregisterObserver(HandleUserSoftCurrencyChanged);
		}

		private void HandleUserLoggedInChanged(StateChangedEventArgs args)
		{
			App.DeregisterObserver(HandleUserSoftCurrencyChanged);
			if (App.state.isLoggedIn)
			{
				App.RegisterObserver(HandleUserSoftCurrencyChanged, App.state.user.wallet.softCurrency);
			}
		}

		private void HandleUserSoftCurrencyChanged(StateChangedEventArgs args)
		{
			if (args.initialize)
			{
				_lastSavedSoftCurrencyValue = App.state.user.wallet.softCurrency.value;
			}
			else if (_saveSoftCurrencyHandle.hasFinalized)
			{
				_saveSoftCurrencyHandle = App.ExecuteCommand(Commands.Coroutine(SaveSoftCurrencyCommand));
			}
		}

		private IEnumerator<Command> SaveSoftCurrencyCommand()
		{
			int currentAmount = App.state.user.wallet.softCurrency.value;
			int diff = currentAmount - _lastSavedSoftCurrencyValue;
			TaskCommand<IApiRpc> updateWalletCommand = Commands.Task("RPC", token => App.api.UpdateWalletSoftCurrencyAsync(App.apiSession, diff, token));
			updateWalletCommand.propagateAbortToParents = false;
			yield return updateWalletCommand;
			if (updateWalletCommand.isAborted)
			{
				if (updateWalletCommand.abortException.InnerException is ApiResponseException apiResponseException && apiResponseException.StatusCode == 401)
				{
					Log.Error("SaveSoftCurrencyCommand: Unauthorized, refreshing session; This shouldn't happen");
					App.api.SessionRefreshAsync(App.apiSession);
				}
				yield break;
			}
			_lastSavedSoftCurrencyValue = currentAmount;
			yield return Commands.WaitForSeconds(SAVE_SOFT_CURRENCY_INTERVAL);
			if (_lastSavedSoftCurrencyValue != App.state.user.wallet.softCurrency.value)
			{
				_saveSoftCurrencyHandle = App.ExecuteCommand(Commands.Coroutine(SaveSoftCurrencyCommand));
			}
		}
	}
}
