using UnityEngine.Android;
using UnityEngine.SceneManagement;
using Fusion.Photon.Realtime;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using AnimalCompany.API;
using AnimalCompany.Utility;
using SpatialSys.CommandLib;
using UnityEngine;
using UnityEngine.Networking;

namespace AnimalCompany
{
	public class AppStartup : MonoBehaviour
	{
		private const int APPCORE_SCENE_BUILD_INDEX = 0;

		private const int LOADING_SCENE_BUILD_INDEX = 1;

		private const int APPVIEW_SCENE_BUILD_INDEX = 2;

		private const int OPENWORLD_SCENE_BUILD_INDEX = 3;

		[Header("Logging")]
		[SerializeField]
		private LogLevel _logLevel = LogLevel.Debug;

		[SerializeField]
		[MaskField]
		private LogChannel _logChannels = (LogChannel)(-1);

		[SerializeField]
		private LogLevel _remoteLogLevel = LogLevel.Error;

		[SerializeField]
		[MaskField]
		private LogChannel _remoteLogChannels = (LogChannel)(-1);

		[SerializeField]
		[HideInInspector]
		private string _apiOrigin = AnimalCompanyAPI.API_ORIGIN_LOCAL;

		[SerializeField]
		[HideInInspector]
		private string _apiToken = AnimalCompanyAPI.API_TOKEN_LOCAL;

		private CommandHandle _startupCommandHandle = CommandHandle.Default;

		private void Awake()
		{
			_startupCommandHandle = App.ExecuteCommand(Commands.Coroutine(InitializeAppCommand));
		}

		private IEnumerator<Command> InitializeAppCommand()
		{
			Log.logLevel = LogLevel.Info;
			GetAppStartupConfig(out string clientVersion, out string commitSHA, out string apiOrigin, out string apiToken, out LogLevel logLevel, out LogLevel remoteLogLevel);
			App.ExecuteAction(new ApplyLogSettingsAction(logLevel, _logChannels, remoteLogLevel, _remoteLogChannels));
			transform.Find("Logging").gameObject.AddComponent<LoggingMediator>();
			App.ExecuteAction(new InitializeAppAction(AppPlatform.MetaQuest, clientVersion, commitSHA, apiOrigin, apiToken));
			AsyncOperation loadingSceneOp = SceneManager.LoadSceneAsync(LOADING_SCENE_BUILD_INDEX, LoadSceneMode.Additive);
			yield return Commands.WaitUntil(elapsed => loadingSceneOp.isDone);
			SceneManager.SetActiveScene(SceneManager.GetSceneByBuildIndex(LOADING_SCENE_BUILD_INDEX));
			try
			{
				if (!Oculus.Platform.Core.IsInitialized() && !Application.isEditor)
				{
					Oculus.Platform.Core.Initialize();
				}
			}
			catch (Exception exception)
			{
				throw new Exception("Meta Quest SDK failed to initialize", exception);
			}
			GameObject apiObject = CreateSystemGameObject("API");
			apiObject.AddComponent<AnimalCompanyAPI>();
			apiObject.AddComponent<APISocketConnectionManager>();
			GameObject analyticsObject = CreateSystemGameObject("Analytics");
			analyticsObject.AddComponent<AnalyticsMediator>();
			analyticsObject.AddComponent<AnalyticsHeartbeat>();
			CreateSystemGameObject<UserWalletMediator>();
			Analytics.Track("App Startup");
			LoadingScreenView.SetStatus("Requesting Microphone Permission...", true);
			yield return Commands.Coroutine(RequestMicrophonePermissionCommand);
			int signatureHash = GetAppSignatureHash(commitSHA);
			Analytics.Register("SignatureHash", signatureHash);
			PhotonAppSettings photonSettings = Resources.Load<PhotonAppSettings>("PhotonAppSettings");
			photonSettings.AppSettings.AppVersion = string.Format("{0}_{1}", clientVersion.Substring(0, clientVersion.LastIndexOf('.')), signatureHash);
			AsyncOperation openWorldSceneOp = SceneManager.LoadSceneAsync(OPENWORLD_SCENE_BUILD_INDEX, LoadSceneMode.Additive);
			AsyncOperation appViewSceneOp = SceneManager.LoadSceneAsync(APPVIEW_SCENE_BUILD_INDEX, LoadSceneMode.Additive);
			openWorldSceneOp.allowSceneActivation = false;
			appViewSceneOp.allowSceneActivation = false;
			yield return Commands.Coroutine(InternetConnectivityCheckCommand);
			yield return Commands.Coroutine(InitialLogInCommand);
			yield return Commands.Coroutine(BootstrapCommand);
			CreateSystemGameObject<ProductsManager>();
			CreateSystemGameObject<AvatarItemsManager>();
			LoadingScreenView.SetStatus("Loading lobby...", true);
			openWorldSceneOp.allowSceneActivation = true;
			while (!appViewSceneOp.isDone)
			{
				if (appViewSceneOp.progress >= 0.89f && openWorldSceneOp.isDone)
				{
					SceneManager.SetActiveScene(SceneManager.GetSceneByBuildIndex(APPCORE_SCENE_BUILD_INDEX));
					SceneManager.UnloadSceneAsync(LOADING_SCENE_BUILD_INDEX);
					appViewSceneOp.allowSceneActivation = true;
				}
				yield return null;
			}
			SceneManager.SetActiveScene(SceneManager.GetSceneByBuildIndex(OPENWORLD_SCENE_BUILD_INDEX));
			CreateSystemGameObject<UserAvatarsCacheManager>();
			App.ScheduleCommand(new PollBootstrapCommand());
			App.ExecuteAction(new AppStartupCompletedAction(true));
			enabled = false;
			Analytics.Track("App Startup Completed");
		}

		private void GetAppStartupConfig(out string clientVersion, out string commitSHA, out string apiOrigin, out string apiToken, out LogLevel logLevel, out LogLevel remoteLogLevel)
		{
			logLevel = _logLevel;
			remoteLogLevel = _remoteLogLevel;
			logLevel = LogLevel.None;
			string[] versionParts = Application.version.Split('_');
			clientVersion = versionParts[0];
			commitSHA = versionParts[1];
			apiOrigin = AnimalCompanyAPI.API_ORIGIN_LOCAL;
			apiToken = AnimalCompanyAPI.API_TOKEN_LOCAL;
		}

		private int GetAppSignatureHash(string commitSHA)
		{
			#if UNITY_EDITOR
				return commitSHA.GetHashCode();
			#else
				AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
				AndroidJavaObject currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
				AndroidJavaObject applicationContext = currentActivity.Call<AndroidJavaObject>("getApplicationContext");
				AndroidJavaObject packageManager = applicationContext.Call<AndroidJavaObject>("getPackageManager");
				int signingFlag = packageManager.GetStatic<int>("GET_SIGNING_CERTIFICATES");
				AndroidJavaObject packageInfo = packageManager.Call<AndroidJavaObject>("getPackageInfo", Application.identifier, signingFlag);
				AndroidJavaObject signingInfo = packageInfo.Get<AndroidJavaObject>("signingInfo");
				AndroidJavaObject[] signers = signingInfo.Call<AndroidJavaObject[]>("getApkContentsSigners");
				return (signers[0].Call<string>("toCharsString") + commitSHA).GetHashCode();
			#endif
		}

		private IEnumerator<Command> RequestMicrophonePermissionCommand()
		{
			if (!Application.isEditor && !Permission.HasUserAuthorizedPermission(Permission.Microphone))
			{
				yield return Commands.WaitForSeconds(2f);
				bool waitingForPermissionDialog = true;
				Action<bool> onFocusChanged = isFocused => waitingForPermissionDialog = false;
				Application.focusChanged += onFocusChanged;
				waitingForPermissionDialog = true;
				Permission.RequestUserPermission(Permission.Microphone);
				yield return new WaitUntilCommand(timePassed => !waitingForPermissionDialog);
				bool isAuthorized = Permission.HasUserAuthorizedPermission(Permission.Microphone);
				Application.focusChanged -= onFocusChanged;
				if (!isAuthorized)
				{
					Log.Warning("Microphone permission denied at startup");
				}
			}
		}

		private IEnumerator<Command> InternetConnectivityCheckCommand()
		{
			int tryCount = 1;
			float timeout = 2f;
			while (true)
			{
				LoadingScreenView.SetStatus(tryCount < 2 ? "Checking internet connection..." : string.Format("Checking internet connection ({0})...", tryCount), true);
				UnityWebRequest request = UnityWebRequest.Get("https://google.com");
				yield return request.SendWebRequest();
				if (request.result == UnityWebRequest.Result.Success)
				{
					yield break;
				}
				timeout = Mathf.Clamp(timeout * 2f, 4f, 20f);
				tryCount++;
				yield return Commands.WaitForSeconds(timeout);
			}
		}

		private IEnumerator<Command> InitialLogInCommand()
		{
			AuthCommands.LoginResult loginResult = default(AuthCommands.LoginResult);
			while (loginResult.session == null)
			{
				LoadingScreenView.SetStatus("Logging in...", true);
				TaskCommand<AuthCommands.LoginResult> loginCommand = Commands.Task(token => AuthCommands.LoginAsync(token));
				yield return loginCommand;
				loginResult = loginCommand.result;
				Analytics.Track("Login", new Dictionary<string, object>
				{
					{ "success", loginResult.session != null },
					{ "authDeviceID", AuthCommands.GetAuthDeviceID() },
					{ "errorCode", loginResult.errorCode }
				});
				if (loginResult.session != null)
				{
					AnimalCompanyAPI.SetSession(loginResult.session);
					App.ExecuteAction(new LogInUserAction(loginResult));
					yield break;
				}
				if (loginResult.errorCode == AuthCommands.LoginErrorCode.UserBanned)
				{
					LoadingScreenView.SetStatus("You have been banned", false);
					_startupCommandHandle.Cancel();
					yield break;
				}
				yield return Commands.WaitUntil(elapsed =>
				{
					LoadingScreenView.SetStatus(string.Format("Log in failed with error: {0}\nRetrying in {1:0.0} seconds", loginResult.errorCode, 5f - elapsed), false);
					return elapsed >= 5f;
				});
			}
		}

		private IEnumerator<Command> BootstrapCommand()
		{
			int tryCount = 1;
			float timeout = 2f;
			string[] termsAccepted = new string[0];
			AnimalCompanyAPI.ClientBootstrapResponse bootstrapResponse;
			while (true)
			{
				LoadingScreenView.SetStatus(tryCount < 2 ? "Connecting..." : string.Format("Connecting ({0})...", tryCount), true);
				ApiBootstrapRequest req = new ApiBootstrapRequest { TermsAccepted = termsAccepted };
				TaskCommand<AnimalCompanyAPI.ClientBootstrapResponse> bootstrapRequestCmd = Commands.Task("ApiBootstrap", token => App.api.BootstrapAsync(App.apiSession, req, token));
				bootstrapRequestCmd.propagateAbortToParents = false;
				yield return bootstrapRequestCmd;
				if (bootstrapRequestCmd.isAborted)
				{
					Log.Error(LogChannel.Network, "AppStartup: Bootstrap request failed", bootstrapRequestCmd.abortException);
					timeout = Mathf.Clamp(timeout * 2f, 4f, 20f);
					tryCount++;
					yield return Commands.WaitForSeconds(timeout);
					continue;
				}
				bootstrapResponse = bootstrapRequestCmd.result;
				if (bootstrapResponse.termsAcceptanceNeeded.Length != 0)
				{
					yield return Commands.Coroutine(() => TermsAgreementCommand(bootstrapResponse.termsAcceptanceNeeded));
					termsAccepted = bootstrapResponse.termsAcceptanceNeeded;
					continue;
				}
				break;
			}
			if (bootstrapResponse.updateType == AnimalCompanyAPI.UpdateType.Force)
			{
				LoadingScreenView.SetStatus("A new update is available. Please update the app.", false);
				_startupCommandHandle.Cancel();
				yield return null;
			}
			App.ExecuteActionOrDelay(new ApplyBootstrapStateAction(bootstrapResponse));
			PhotonAppSettings photonSettings = Resources.Load<PhotonAppSettings>("PhotonAppSettings");
			photonSettings.AppSettings.AppIdFusion = bootstrapResponse.photonAppID;
			photonSettings.AppSettings.AppIdVoice = bootstrapResponse.photonVoiceAppID;
		}

		private IEnumerator<Command> TermsAgreementCommand(string[] termsAcceptanceNeeded)
		{
			if (termsAcceptanceNeeded.Length == 0)
			{
				yield break;
			}
			GameObject termsGO = Instantiate(Resources.Load("TermsAgreements") as GameObject);
			yield return termsGO.GetComponent<TermsAgreements>().AgreeToAllTerms(termsAcceptanceNeeded);
			Destroy(termsGO);
		}

		private GameObject CreateSystemGameObject(string name)
		{
			GameObject systemObject = new GameObject(name);
			systemObject.transform.parent = transform;
			return systemObject;
		}

		private GameObject CreateSystemGameObject<T>() where T : Component
		{
			GameObject systemObject = new GameObject(typeof(T).Name);
			systemObject.transform.parent = transform;
			systemObject.AddComponent<T>();
			return systemObject;
		}
	}
}
