using UnityEngine.SceneManagement;
using Photon.Voice.Fusion.Bridge;
using AnimalCompany.API;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Fusion;
using SpatialSys.CommandLib;
using UnityEngine;

namespace AnimalCompany
{
	public class SessionConnectionCommands : MonoBehaviour
	{
		public class ConnectToSessionCommand : CustomCoroutineCommand
		{
			private NetworkRunner _runner;

			private INetworkSceneManager _sceneManager;

			private byte[] _connectionToken;

			private int _netSceneIndex;

			private string _sessionCode;

			private bool _privateIfCreator;

			private SessionProperties _properties;

			public ConnectToSessionCommand(NetworkRunner runner, INetworkSceneManager sceneManager, byte[] connectionToken, int netSceneIndex, string sessionCode = null, SessionProperties properties = null)
			{
				_runner = runner;
				_sceneManager = sceneManager;
				_connectionToken = connectionToken;
				_netSceneIndex = netSceneIndex;
				_sessionCode = sessionCode;
				_privateIfCreator = !string.IsNullOrEmpty(sessionCode);
				_properties = properties ?? new SessionProperties();
			}

			public override IEnumerator<Command> ExecuteAsync()
			{
				Scene netScene = SceneManager.GetSceneByBuildIndex(_netSceneIndex);
				if (netScene.isLoaded)
				{
					yield return SceneManager.UnloadSceneAsync(netScene);
				}
				if (isCancelled)
				{
					yield break;
				}
				yield return Commands.Task(cancellationToken => StartGame(GameMode.Shared, _sessionCode, cancellationToken));
			}

			public override void Cancel()
			{
				base.Cancel();
			}

			private Task<StartGameResult> StartGame(GameMode mode, string sessionCode, CancellationToken cancellationToken)
			{
				SceneRef sceneRef = SceneRef.FromIndex(_netSceneIndex);
				NetworkSceneInfo sceneInfo = default(NetworkSceneInfo);
				if (sceneRef.IsValid)
				{
					sceneInfo.AddSceneRef(sceneRef, LoadSceneMode.Additive);
				}
				bool isRandomSession = string.IsNullOrEmpty(sessionCode);
				int playerCount = _privateIfCreator ? 20 : 12;
				Dictionary<string, SessionProperty> photonProperties = _properties.CreatePhotonProperties();
				string lobbyName = "";
				foreach (KeyValuePair<string, SessionProperty> photonProperty in photonProperties)
				{
					lobbyName = string.Format("{0}_{1}_{2}", lobbyName, photonProperty.Key, photonProperty.Value);
				}
				StartGameArgs args = new StartGameArgs
				{
					GameMode = mode,
					SessionName = isRandomSession ? null : sessionCode,
					SessionNameGenerator = CreateNewSessionCode,
					Scene = sceneInfo,
					SceneManager = _sceneManager,
					ConnectionToken = _connectionToken,
					PlayerCount = playerCount,
					IsVisible = !_privateIfCreator,
					SessionProperties = photonProperties,
					CustomLobbyName = lobbyName,
					StartGameCancellationToken = cancellationToken
				};
				FusionRealtimeBridge.SetMatchmakingMode(ref args, 1);
				// Photon can only check our login token if a custom auth provider is set up on the Photon dashboard,
				// and Photon's servers can't reach a backend on this PC. Without one it refuses the connection.
				if (App.state.apiOrigin.value != AnimalCompanyAPI.API_ORIGIN_LOCAL)
				{
					FusionRealtimeBridge.SetCustomAuth(ref args, "auth_token", App.apiSession.AuthToken);
				}
				else
				{
					// normally Photon gets this id from the backend's answer, other players use it to load our avatar
					FusionRealtimeBridge.SetUserId(ref args, App.apiSession.UserId);
				}
				return _runner.StartGame(args);
			}

			private string CreateNewSessionCode()
			{
				return UnityEngine.Random.Range(100000, 1000000).ToString();
			}
		}
	}
}
