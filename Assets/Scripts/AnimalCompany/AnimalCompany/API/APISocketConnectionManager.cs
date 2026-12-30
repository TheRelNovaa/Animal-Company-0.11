using System;
using Nakama;
using SpatialSys.ObservableState;
using UnityEngine;

namespace AnimalCompany.API
{
	public class APISocketConnectionManager : MonoBehaviour
	{
		private static APISocketConnectionManager _instance;

		private ISocket socket => AnimalCompanyAPI.socket;

		private void Awake()
		{
			if (_instance != null)
			{
				Destroy(gameObject);
				return;
			}
			_instance = this;
			socket.Connected += HandleAPISocketConnected;
			socket.Closed += HandleAPISocketClosed;
			socket.ReceivedError += HandleAPISocketError;
			App.RegisterObserver(HandleUserLoggedInChanged, App.state.isLoggedIn);
		}

		private void OnDestroy()
		{
			if (_instance == this)
			{
				_instance = null;
			}
			socket.Connected -= HandleAPISocketConnected;
			socket.Closed -= HandleAPISocketClosed;
			socket.ReceivedError -= HandleAPISocketError;
			App.DeregisterObserver(HandleUserLoggedInChanged);
		}

		private void HandleAPISocketConnected()
		{
			Log.Info(LogChannel.API, "Socket connected");
			App.ScheduleAction(new SetApiSocketConnectedAction(true).SetSilent());
		}

		private void HandleAPISocketClosed()
		{
			Log.Info(LogChannel.API, "Socket closed");
			App.ScheduleAction(new SetApiSocketConnectedAction(false).SetSilent());
		}

		private void HandleAPISocketError(Exception error)
		{
			Log.Error(LogChannel.API, "Socket error received", error);
		}

		private void HandleUserLoggedInChanged(StateChangedEventArgs args)
		{
			if (App.state.isLoggedIn.value && !socket.IsConnected)
			{
				socket.ConnectAsync(AnimalCompanyAPI.session, true, 30, "en");
			}
			else if (!App.state.isLoggedIn.value && socket.IsConnected)
			{
				socket.CloseAsync();
			}
		}
	}
}
