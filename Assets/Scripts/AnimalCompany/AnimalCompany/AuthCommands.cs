using Error = Oculus.Platform.Models.Error;
using Application = UnityEngine.Application;
using UnityEngine;
using System.Net.Http;
using System.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using AnimalCompany.API;
using Nakama;
using Oculus.Platform;
using Oculus.Platform.Models;

namespace AnimalCompany
{
	public static class AuthCommands
	{
		public enum LoginErrorCode
		{
			None = 0,
			Unknown = 1,
			InternalException = 2,
			Cancelled = 3,
			MetaQuestAppEntitlementCheckFailed = 4,
			MetaQuestGetLoggedInUserFailed = 5,
			MetaQuestGetUserProofFailed = 6,
			MetaQuestCustomAuthApiFailed_Unknown = 7,
			ServiceUnavailable = 8,
			UnhandledApiError = 9,
			UnhandledHttpError = 10,
			FetchAccountFailed = 11,
			UserBanned = 12
		}

		public struct LoginResult
		{
			public ISession session;

			public IApiAccount account;

			public ApiUserAvatar avatar;

			public ApiUserInventory inventory;

			public LoginErrorCode errorCode;

			public bool success => session != null;
		}

		private struct AuthResult
		{
			public ISession session;

			public LoginErrorCode errorCode;

			public string errorMessage;

			public bool success => session != null;

			public bool hasError => errorCode != LoginErrorCode.None;
		}

		public const string EDITOR_PREFS_AUTH_DEVICE_ID_OVERRIDE = "AC_AUTH_DEVICE_ID_OVERRIDE";

		private const string PLAYER_PREFS_DEVICE_ID = "AC_DEVICE_ID";

		public static async Task<LoginResult> LoginAsync(CancellationToken token = default(CancellationToken))
		{
			AuthResult authResult = default;
			if (App.platform == AppPlatform.MetaQuest && !Application.isEditor)
			{
				authResult = await AuthRetryLoop(AuthenticateWithMetaQuestAccount);
				LogAuthEvent(authResult, "MetaQuest");
			}
#if UNITY_EDITOR
			// there is no Meta account in the editor, so it logs in with the id of this PC
			authResult = await AuthenticateWithDeviceID();
			LogAuthEvent(authResult, "Device");
#endif
			if (!authResult.success)
			{
				if (authResult.errorCode.ShouldLogAsError())
				{
					Log.Error(LogChannel.Auth, "Failed to authenticate with any method");
				}
				return new LoginResult { errorCode = authResult.errorCode };
			}
			LoginResult result = default;
			result.session = authResult.session;
			try
			{
				result.account = await App.api.GetAccountAsync(result.session);
			}
			catch (Exception exception)
			{
				if (exception is TaskCanceledException)
				{
					Log.Debug(LogChannel.Auth, "LoginAsync: Login cancelled");
					return new LoginResult { errorCode = LoginErrorCode.Cancelled };
				}
				Log.Error(LogChannel.Auth, "Failed to get user account", exception);
				return new LoginResult { errorCode = LoginErrorCode.FetchAccountFailed };
			}
			try
			{
				ApiUserAvatar[] avatars = (await App.api.GetAvatarsAsync(result.session, new[] { result.session.UserId })).avatars;
				if (avatars.Length != 0)
				{
					result.avatar = avatars[0];
				}
			}
			catch (Exception exception)
			{
				Log.Error(LogChannel.Auth, "Failed to get user avatar or inventory", exception);
			}
			try
			{
				result.inventory = await App.api.GetInventoryAsync(result.session);
			}
			catch (Exception exception)
			{
				Log.Error(LogChannel.Auth, "Failed to get user inventory", exception);
			}
			try
			{
				string deviceID = GetAuthDeviceID();
				if (result.account.Devices != null && result.account.Devices.Any(device => device.Id == deviceID))
				{
					Log.Debug(LogChannel.Auth, "Device ID already linked to account");
				}
				else
				{
					await App.api.LinkDeviceAsync(result.session, GetAuthDeviceID());
				}
			}
			catch (Exception exception)
			{
				if (exception is TaskCanceledException)
				{
					Log.Debug(LogChannel.Auth, "LoginAsync: Login cancelled");
					return new LoginResult { errorCode = LoginErrorCode.Cancelled };
				}
				Log.Error(LogChannel.Auth, "Failed to link Meta Quest Account to Device ID", exception);
			}
			return result;
		}

#if UNITY_EDITOR
		private static async Task<AuthResult> AuthenticateWithDeviceID()
		{
			AuthResult result = default;
			try
			{
				string deviceID = UnityEditor.EditorPrefs.GetString(EDITOR_PREFS_AUTH_DEVICE_ID_OVERRIDE, "");
				result.session = await App.api.AuthenticateDeviceAsync(string.IsNullOrEmpty(deviceID) ? GetAuthDeviceID() : deviceID, null, true, GetAuthVars());
			}
			catch (Exception exception)
			{
				if (!TryParseAuthError(exception, ref result))
				{
					result.errorMessage = exception.Message;
				}
				Log.Error(LogChannel.Auth, "Editor login failed. Is the backend running?", exception);
			}
			return result;
		}
#endif

		private static async Task<AuthResult> AuthRetryLoop(Func<Task<AuthResult>> authMethod)
		{
			AuthResult result = default;
			int delay = 5000;
			for (int attempt = 1; attempt <= 3; attempt++)
			{
				result = await authMethod();
				if (result.success)
				{
					break;
				}
				Log.Error(LogChannel.Auth, string.Format("Authentication attempt {0} failed. Retrying in {1}ms.", attempt, delay));
				await Task.Delay(delay);
				delay *= 2;
			}
			return result;
		}

		private static async Task<AuthResult> AuthenticateWithMetaQuestAccount()
		{
			AuthResult result = default;
			bool complete = false;
			Log.Debug(LogChannel.Auth, "Authenticating with MetaQuest Account...");
			Entitlements.IsUserEntitledToApplication().OnComplete(msg =>
			{
				Log.Info(LogChannel.Auth, $"MetaQuest Entitlement Check Response; isError={msg.IsError} msgType={msg.Type}");
				if (!msg.IsError)
				{
					Log.Info(LogChannel.Auth, "Authenticated with MetaQuest Account");
				}
				else
				{
					LogMetaQuestError("Failed to authenticate with MetaQuest Account: ", msg.GetError());
					result.errorCode = LoginErrorCode.MetaQuestAppEntitlementCheckFailed;
					result.errorMessage = msg.GetError()?.Message;
				}
				complete = true;
			});
			while (!complete)
			{
				await Task.Yield();
			}
			if (result.hasError)
			{
				return result;
			}
			User user = null;
			complete = false;
			Users.GetLoggedInUser().OnComplete(msg =>
			{
				if (!msg.IsError)
				{
					user = msg.Data;
					if (user != null)
					{
						Log.Debug(LogChannel.Auth, $"Got Meta Quest Logged In User; ID={user.ID} OculusID={user.OculusID}");
					}
				}
				else
				{
					LogMetaQuestError("Failed to get Meta Quest Logged In User: ", msg.GetError());
					result.errorCode = LoginErrorCode.MetaQuestGetLoggedInUserFailed;
					result.errorMessage = msg.GetError()?.Message;
				}
				complete = true;
			});
			while (!complete)
			{
				await Task.Yield();
			}
			if (result.hasError)
			{
				return result;
			}
			string userNonce = null;
			complete = false;
			Users.GetUserProof().OnComplete(msg =>
			{
				if (!msg.IsError)
				{
					Log.Debug(LogChannel.Auth, "Got Meta Quest User Proof");
					userNonce = msg.Data.Value;
				}
				else
				{
					LogMetaQuestError("Failed to get Meta Quest User Proof: ", msg.GetError());
					result.errorCode = LoginErrorCode.MetaQuestGetUserProofFailed;
					result.errorMessage = msg.GetError()?.Message;
				}
				complete = true;
			});
			while (!complete)
			{
				await Task.Yield();
			}
			if (result.hasError)
			{
				return result;
			}
			try
			{
				result.session = await App.api.AuthenticateCustomAsync(user.ID.ToString(), user.OculusID, true, GetAuthVars(new Dictionary<string, string>
				{
					{ "loginType", "meta_quest" },
					{ "nonce", userNonce }
				}));
			}
			catch (Exception exception)
			{
				if (exception is TaskCanceledException)
				{
					Log.Debug(LogChannel.Auth, "AuthenticateWithMetaQuestAccount: Login cancelled");
					return new AuthResult { errorCode = LoginErrorCode.Cancelled };
				}
				if (!TryParseAuthError(exception, ref result))
				{
					result.errorCode = LoginErrorCode.MetaQuestCustomAuthApiFailed_Unknown;
					result.errorMessage = "Failed to authenticate with MetaQuest Account; Exception: " + exception.Message;
				}
				if (result.errorCode.ShouldLogAsError())
				{
					Log.Error(LogChannel.Auth, "Meta Quest custom authentication api failed", exception);
				}
			}
			if (result.hasError)
			{
				return result;
			}
			if (result.session.Created)
			{
				try
				{
					await App.api.UpdateAccountAsync(result.session, user.OculusID, user.DisplayName, user.ImageURL);
				}
				catch (Exception exception)
				{
					if (exception is TaskCanceledException)
					{
						Log.Debug(LogChannel.Auth, "AuthenticateWithMetaQuestAccount: Login cancelled");
						return new AuthResult { errorCode = LoginErrorCode.Cancelled };
					}
					Log.Error(LogChannel.Auth, "Failed to update account info", exception);
				}
			}
			return result;

			static void LogMetaQuestError(string message, Error error)
			{
				Log.Error(LogChannel.Auth, message + error?.Message, new Dictionary<string, object>
				{
					{ "code", error?.Code },
					{ "httpCode", error?.HttpCode }
				});
			}
		}

		private static Dictionary<string, string> GetAuthVars(Dictionary<string, string> vars = null)
		{
			vars ??= new Dictionary<string, string>();
			vars["clientUserAgent"] = App.state.clientUserAgent;
			return vars;
		}

		public static string GetAuthDeviceID()
		{
			string id = PlayerPrefs.GetString(PLAYER_PREFS_DEVICE_ID, SystemInfo.deviceUniqueIdentifier);
			string newID = id == "n/a" ? Guid.NewGuid().ToString() : id;
			if (id != newID)
			{
				PlayerPrefs.SetString(PLAYER_PREFS_DEVICE_ID, newID);
				PlayerPrefs.Save();
			}
			return newID;
		}

		private static void LogAuthEvent(AuthResult result, string method)
		{
			Analytics.Track("Auth", ("success", result.success), ("authDeviceID", GetAuthDeviceID()), ("errorCode", result.errorCode), ("method", method));
		}

		private static bool ShouldLogAsError(this LoginErrorCode errorCode)
		{
			return errorCode != LoginErrorCode.None && errorCode != LoginErrorCode.UserBanned;
		}

		private static bool TryParseAuthError(Exception exc, ref AuthResult result)
		{
			if (exc is ApiResponseException)
			{
				if (exc.Message.Contains("banned"))
				{
					result.errorCode = LoginErrorCode.UserBanned;
					result.errorMessage = exc.Message;
					return true;
				}
				if (result.errorCode == LoginErrorCode.None)
				{
					result.errorCode = LoginErrorCode.UnhandledApiError;
				}
				return false;
			}
			if (exc is HttpRequestException)
			{
				if (exc.Message.Contains("Connection refused"))
				{
					result.errorCode = LoginErrorCode.ServiceUnavailable;
					result.errorMessage = exc.Message;
					return true;
				}
				if (result.errorCode == LoginErrorCode.None)
				{
					result.errorCode = LoginErrorCode.UnhandledHttpError;
				}
				return false;
			}
			if (result.errorCode == LoginErrorCode.None)
			{
				result.errorCode = LoginErrorCode.InternalException;
			}
			return false;
		}
	}
}
