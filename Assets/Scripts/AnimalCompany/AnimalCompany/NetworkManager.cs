using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Fusion;
using Fusion.Sockets;
using SpatialSys.CommandLib;
using SpatialSys.ObservableState;
using UnityEngine;

namespace AnimalCompany
{
	public class NetworkManager : MonoBehaviour, INetworkRunnerCallbacks
	{
		public bool singlePlayer;

		public string customSessionCode;

		public bool pvpEnabled = true;

		[SerializeField]
		private GameObject _sessionManagerPrefab;

		private NetworkSessionManager _currSessionManager;

		private CommandHandle _autoJoinCommandHandle = CommandHandle.Default;

		private static byte[] _connectionToken;

		private static int _cachedTokenHash;

		public static Action<NetworkRunner> onConnected;

		public static Action<NetworkInput> onInput;

		public static Action<PlayerRef> onPlayerJoined;

		public static Action<PlayerRef> onPlayerLeft;

		public static Action<PlayerRef> onMasterClientSwitched;

		private static NetworkManager _instance;

		private float _nextAutoJoinDelay;

		public NetworkRunner currentRunner => _currSessionManager != null ? _currSessionManager.NetRunner : null;

		public static NetworkManager instance => _instance;

		private void Awake()
		{
			_instance = this;
			if (_connectionToken == null)
			{
				_connectionToken = NewToken();
				_cachedTokenHash = HashToken(_connectionToken);
			}
			Terminal.OnCodeEntered += CustomCodeEntered;
			App.ScheduleAction(new SetTargetRoomAction(customSessionCode, new SessionProperties { pvpEnabled = pvpEnabled }));
			App.RegisterObserver(HandleAppStartupComplete, App.state.startupCompleted);
			App.RegisterObserver(HandleTargetRoomChanged, App.state.targetRoom);
		}

		private void OnDestroy()
		{
			Terminal.OnCodeEntered -= CustomCodeEntered;
			App.DeregisterObserver(HandleAppStartupComplete);
		}

		private void HandleAppStartupComplete(StateChangedEventArgs args)
		{
			if (App.state.startupCompleted)
			{
				AutoJoin();
			}
		}

		public bool CustomCodeEntered(string code, SessionProperties properties)
		{
			App.ExecuteActionOrDelay(new SetTargetRoomAction(code, properties ?? new SessionProperties()));
			return true;
		}

		private void HandleTargetRoomChanged(StateChangedEventArgs args)
		{
			if (!App.state.startupCompleted)
			{
				return;
			}
			if (App.state.targetRoom.code.value != App.state.netSession.roomCode.value)
			{
				AutoJoin();
			}
		}

		private void AutoJoin()
		{
			_autoJoinCommandHandle?.Cancel();
			_autoJoinCommandHandle = App.ExecuteCommand(Commands.Coroutine(CreateSessionCommand));
		}

		private IEnumerator<Command> CreateSessionCommand()
		{
			if (_currSessionManager != null)
			{
				yield return _currSessionManager.Shutdown();
			}
			App.ExecuteActionOrDelay(new SetNetConnectionStatusAction(NetworkRunner.States.Starting, ""));
			if (_nextAutoJoinDelay > 0f)
			{
				Log.Debug(LogChannel.Network, $"CreateSessionCommand: Waiting for {_nextAutoJoinDelay} seconds before joining lobby");
				yield return Commands.WaitForSeconds(_nextAutoJoinDelay);
			}
			_nextAutoJoinDelay = Mathf.Min(Mathf.Max(2f, _nextAutoJoinDelay * 2f), 30f);
			GameObject sessionManagerObject = (GameObject)Instantiate(_sessionManagerPrefab, gameObject.scene);
			_currSessionManager = sessionManagerObject.GetComponent<NetworkSessionManager>();
			_currSessionManager.Setup(_connectionToken);
			yield return _currSessionManager.Connect(App.state.targetRoom.code, new SessionProperties(App.state.targetRoom.properties));
			if (_currSessionManager != null && _currSessionManager.NetRunner != null && _currSessionManager.NetRunner.IsRunning)
			{
				_nextAutoJoinDelay = 0f;
			}
		}

		private void OnHostMigrationResumed(NetworkRunner runner)
		{
		}

		private string CreateNewSessionCode()
		{
			return UnityEngine.Random.Range(100000, 1000000).ToString();
		}

		// Fusion may have forgotten the actor id by the time a player has left
		private readonly Dictionary<PlayerRef, int> _actorIDs = new Dictionary<PlayerRef, int>();

		public void OnConnectedToServer(NetworkRunner runner)
		{
			_actorIDs.Clear();
			onConnected?.Invoke(runner);
			string roomCode = runner.SessionInfo.Name;
			SessionProperties properties = new SessionProperties(runner.SessionInfo.Properties);
			Analytics.Register("RoomCode", roomCode);
			Analytics.Register("IsPVP", properties.pvpEnabled);
			Analytics.Track("RoomJoin", new Dictionary<string, object>
			{
				{ "RoomCode", roomCode },
				{ "IsPVP", properties.pvpEnabled }
			});
			App.ExecuteActionOrDelay(
				// newer Fusion versions don't know the actor ids yet at this point, OnPlayerJoined adds those players
				new JoinedRoomAction(roomCode, runner.ActivePlayers.Where(p => runner.GetPlayerActorId(p).HasValue).ToDictionary(p => runner.GetPlayerActorId(p).Value, p => runner.GetPlayerUserId(p))),
				new SetNetSessionPropertiesAction(properties),
				new SetTargetRoomAction(roomCode, properties),
				new SetNetConnectionStatusAction(NetworkRunner.States.Running, ""));
		}

		public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
		{
			Log.Error(LogChannel.Network, "NetworkManager OnConnectFailed", new Dictionary<string, object>
			{
				{ "reason", reason },
				{ "sessionCode", runner.SessionInfo.Name }
			});
			runner.Shutdown();
		}

		public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
		{
		}

		public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data)
		{
		}

		public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
		{
			Log.Info(LogChannel.Network, "NetworkManager OnDisconnectedFromServer", new Dictionary<string, object>
			{
				{ "reason", reason },
				{ "sessionCode", runner.SessionInfo.Name }
			});
			runner.Shutdown();
			App.ExecuteActionOrDelay(new LeftRoomAction());
		}

		public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken)
		{
		}

		public void OnInput(NetworkRunner runner, NetworkInput input)
		{
			onInput?.Invoke(input);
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
			int actorID = runner.GetPlayerActorId(player).Value;
			_actorIDs[player] = actorID;
			App.ExecuteActionOrDelay(
				new PlayerJoinedRoomAction(actorID, runner.GetPlayerUserId(player)),
				new SetPlayerCountAction(runner.ActivePlayers.Count()));
		}

		public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
		{
			onPlayerLeft?.Invoke(player);
			if (_actorIDs.TryGetValue(player, out int actorID))
			{
				_actorIDs.Remove(player);
				App.ExecuteActionOrDelay(new PlayerLeftRoomAction(actorID));
			}
			App.ExecuteActionOrDelay(new SetPlayerCountAction(runner.ActivePlayers.Count()));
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
			Log.Info(LogChannel.Network, "NetworkManager OnShutdown", new Dictionary<string, object>
			{
				{ "shutdownReason", shutdownReason },
				{ "sessionCode", runner.SessionInfo.Name }
			});
			string message;
			switch (shutdownReason)
			{
				case ShutdownReason.GameClosed:
					message = "Server Closed";
					break;
				case ShutdownReason.GameIsFull:
					message = "Server Full";
					break;
				case ShutdownReason.PhotonCloudTimeout:
				case ShutdownReason.ConnectionTimeout:
					message = "Connection Timed Out";
					break;
				default:
					message = "";
					break;
			}
			HandleShutdown(runner, string.IsNullOrEmpty(App.state.targetRoom.code));
			App.ExecuteActionOrDelay(new SetNetConnectionStatusAction(NetworkRunner.States.Shutdown, message));
		}

		private void HandleShutdown(NetworkRunner runner, bool restart)
		{
			if (runner == _currSessionManager.NetRunner)
			{
				Destroy(_currSessionManager.gameObject);
				_currSessionManager = null;
				App.ExecuteActionOrDelay(new LeftRoomAction());
			}
			if (Application.isPlaying && restart)
			{
				AutoJoin();
			}
		}

		public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message)
		{
		}

		public static int GetPlayerToken(NetworkRunner runner, PlayerRef player)
		{
			if (runner.LocalPlayer == player)
			{
				return HashToken(_connectionToken);
			}
			byte[] token = runner.GetPlayerConnectionToken(player);
			if (token != null)
			{
				return HashToken(token);
			}
			return 0;
		}

		public static byte[] NewToken()
		{
			return System.Guid.NewGuid().ToByteArray();
		}

		public static int HashToken(byte[] token)
		{
			return new System.Guid(token).GetHashCode();
		}

		public static string TokenToString(byte[] token)
		{
			return new System.Guid(token).ToString();
		}
	}
}
