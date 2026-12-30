using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Fusion;
using Fusion.Sockets;
using Photon.Voice.Fusion;
using SpatialSys.CommandLib;
using UnityEngine;

namespace AnimalCompany
{
	public class NetworkSessionManager : SimulationBehaviour, INetworkRunnerCallbacks
	{
		[SerializeField]
		private NetworkPrefabRef _playerPrefab;

		private NetworkRunner _netRunner;

		private FusionVoiceClient _voiceClient;

		private NetworkSceneManagerDefault _sceneManager;

		private byte[] _localPlayerConnectionToken;

		private CommandHandle _connectCommandHandle;

		private SessionConnectionCommands.ConnectToSessionCommand _connectCommand;

		private const int NET_SCENE_INDEX = 4;

		private const int MAX_TOTAL_PLAYERS_PUBLIC_SESSION = 200;

		public NetworkRunner NetRunner => _netRunner;

		private void Awake()
		{
			_netRunner = GetComponent<NetworkRunner>();
			_voiceClient = GetComponent<FusionVoiceClient>();
			_sceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>();
			_sceneManager.IsSceneTakeOverEnabled = false;
		}

		public void Setup(byte[] connectionToken)
		{
			_localPlayerConnectionToken = connectionToken;
			_netRunner.ProvideInput = true;
			_netRunner.AddCallbacks(this);
			_netRunner.AddCallbacks(NetworkManager.instance);
		}

		public Command Connect(string sessionCode, SessionProperties properties)
		{
			_connectCommand = new SessionConnectionCommands.ConnectToSessionCommand(_netRunner, _sceneManager, _localPlayerConnectionToken, NET_SCENE_INDEX, sessionCode, properties);
			_connectCommandHandle = new CommandHandle(_connectCommand);
			return _connectCommand;
		}

		public Command Shutdown()
		{
			return Commands.Coroutine(ShutdownCommand);
		}

		private IEnumerator<Command> ShutdownCommand()
		{
			if (!_connectCommandHandle.hasFinalized)
			{
				_connectCommandHandle.Cancel();
			}
			yield return _connectCommandHandle;
			bool isFinishedShuttingDown = false;
			ShutdownRunner();
			yield return Commands.WaitUntil(elapsed => isFinishedShuttingDown);

			async void ShutdownRunner()
			{
				await _netRunner.Shutdown();
				isFinishedShuttingDown = true;
			}
		}

		public override void FixedUpdateNetwork()
		{
			if (Runner != null && Runner.LocalPlayer != PlayerRef.None && Runner.LocalPlayer.IsRealPlayer && _voiceClient != null && (int)_voiceClient.ClientState == 14 /* Disconnected */)
			{
				_voiceClient.ConnectAndJoinRoom();
			}
		}

		public void OnConnectedToServer(NetworkRunner runner)
		{
		}

		public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
		{
		}

		public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
		{
		}

		public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data)
		{
		}

		public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
		{
		}

		public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken)
		{
		}

		public void OnInput(NetworkRunner runner, NetworkInput input)
		{
		}

		public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
		{
		}

		public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
		{
		}

		public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
		{
		}

		public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
		{
			if (runner.GameMode == GameMode.Shared && player == Runner.LocalPlayer)
			{
				int playerToken = NetworkManager.GetPlayerToken(runner, player);
				NetworkObject playerObject = runner.Spawn(_playerPrefab, Vector3.zero, Quaternion.identity, player, (NetworkRunner _, NetworkObject obj) =>
				{
					obj.GetBehaviour<NetPlayer>().Token = playerToken;
				});
				runner.SetPlayerObject(player, playerObject);
			}
			if (player == Runner.LocalPlayer)
			{
				_voiceClient.ConnectAndJoinRoom();
			}
			if (runner.GameMode == GameMode.Shared && player.PlayerId > MAX_TOTAL_PLAYERS_PUBLIC_SESSION && runner.IsSharedModeMasterClient)
			{
				runner.SessionInfo.IsVisible = false;
			}
		}

		public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
		{
		}

		public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress)
		{
		}

		public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, System.ReadOnlySpan<byte> data)
		{
		}

		public void OnSceneLoadDone(NetworkRunner runner)
		{
		}

		public void OnSceneLoadStart(NetworkRunner runner)
		{
		}

		public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
		{
		}

		public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
		{
			if (_voiceClient.Client.IsConnected)
			{
				_voiceClient.Disconnect();
			}
		}

		public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message)
		{
		}
	}
}
