using AnimalCompany.API;
using System;
using AnimalCompany.Logging;
using SpatialSys.ObservableState;
using UnityEngine;

namespace AnimalCompany
{
	public class LoggingMediator : MonoBehaviour
	{
		private void Awake()
		{
			Log.defaultMetadataFields["Version"] = Application.version;
			string platform = "Quest";
			if (Application.isEditor)
			{
				platform += "-Editor";
			}
			Log.defaultMetadataFields["Platform"] = platform;
			GetSessionMetadata(out string sessionID, out int sessionNumber);
			Log.defaultMetadataFields["AppSessionID"] = sessionID;
			Log.defaultMetadataFields["AppSessionNumber"] = sessionNumber;
			Log.defaultMetadataFields["DeviceName"] = Environment.MachineName;
			Log.defaultMetadataFields["DeviceModel"] = SystemInfo.deviceModel;
			App.RegisterObserver(HandleLogSettingsChanged, App.state.debug);
			App.RegisterObserver(HandleApiOriginChanged, App.state.apiOrigin);
			App.RegisterObserver(HandleLoggedAppStateChanged, App.state.isLoggedIn, App.state.user.username, App.state.netSession.roomCode);
		}

		private void OnDestroy()
		{
			App.DeregisterObserver(HandleLogSettingsChanged);
			App.DeregisterObserver(HandleApiOriginChanged);
			App.DeregisterObserver(HandleLoggedAppStateChanged);
		}

		private void HandleLogSettingsChanged(StateChangedEventArgs args)
		{
			Log.logLevel = App.state.debug.logLevel;
			Log.logChannelFlags = App.state.debug.logChannelFlags;
			Log.remoteLogLevel = App.state.debug.remoteLogLevel;
			Log.remoteLogChannelFlags = App.state.debug.remoteLogChannelFlags;
		}

		private void HandleApiOriginChanged(StateChangedEventArgs args)
		{
			if (App.state.apiOrigin.value == "http://135.181.246.229:7350")
			{
				Loggly.envTag = "dev";
			}
			else
			{
				Loggly.envTag = App.state.apiOrigin.value == AnimalCompanyAPI.API_ORIGIN_PROD ? "prod" : "local";
			}
		}

		private void HandleLoggedAppStateChanged(StateChangedEventArgs args)
		{
			if (App.state.isLoggedIn)
			{
				Log.defaultMetadataFields["UserID"] = App.state.user.userID.value;
				Log.defaultMetadataFields["Username"] = App.state.user.username.value;
			}
			else
			{
				Log.defaultMetadataFields.Remove("UserID");
				Log.defaultMetadataFields.Remove("Username");
			}
			if (App.state.netSession.isConnected)
			{
				Log.defaultMetadataFields["RoomCode"] = App.state.netSession.roomCode.value;
			}
			else
			{
				Log.defaultMetadataFields.Remove("RoomCode");
			}
		}

		private void GetSessionMetadata(out string sessionID, out int sessionNumber)
		{
			sessionID = Guid.NewGuid().ToString().Replace("-", "");
			sessionNumber = PlayerPrefs.GetInt("APP_SESSION_NUMBER", 0) + 1;
			PlayerPrefs.SetInt("APP_SESSION_NUMBER", sessionNumber);
		}
	}
}
