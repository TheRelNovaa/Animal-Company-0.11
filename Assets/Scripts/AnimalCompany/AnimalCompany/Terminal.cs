using Fusion;
using SpatialSys.ObservableState;
using TMPro;
using UnityEngine;

namespace AnimalCompany
{
	public class Terminal : MonoBehaviour
	{
		public delegate bool OnCodeEnteredDelegate(string code, SessionProperties properties);

		private static Terminal instance;

		public int maxInputLength = 8;

		public string input = "";

		public TextMeshProUGUI inputText;

		public TextMeshProUGUI roomCodeText;

		public TextMeshProUGUI appVersionText;

		public TextMeshProUGUI statusText;

		public TextMeshProUGUI playerCountText;

		public TextMeshProUGUI pvpEnabledText;

		public static OnCodeEnteredDelegate OnCodeEntered;

		private TerminalKeyInputListener _keyInputListener;

		private void Awake()
		{
			instance = this;
			_keyInputListener = GetComponent<TerminalKeyInputListener>();
			_keyInputListener.onKeyInput += HandleKeyInput;
			App.RegisterObserver(HandleCurrentRoomCodeChanged, App.state.netSession.isConnected, App.state.netSession.roomCode, App.state.targetRoom);
			App.RegisterObserver(HandleSessionStatusChanged, App.state.connectionStatus);
			App.RegisterObserver(HandleSessionPlayerCountChanged, App.state.netSession.playerCount);
			App.RegisterObserver(HandleSessionPropertiesChanged, App.state.netSession.properties);
			appVersionText.text = "v" + Application.version;
		}

		private void OnDestroy()
		{
			App.DeregisterObserver(HandleCurrentRoomCodeChanged);
			App.DeregisterObserver(HandleSessionStatusChanged);
			App.DeregisterObserver(HandleSessionPlayerCountChanged);
			App.DeregisterObserver(HandleSessionPropertiesChanged);
		}

		private void HandleCurrentRoomCodeChanged(StateChangedEventArgs args)
		{
			string roomCode = App.state.netSession.isConnected ? App.state.netSession.roomCode : "------";
			if (!string.IsNullOrEmpty(App.state.targetRoom.code.value))
			{
				roomCode = App.state.targetRoom.code;
			}
			instance.roomCodeText.text = "Room Code: <b><size=1.5>" + roomCode;
		}

		private void HandleSessionStatusChanged(StateChangedEventArgs args)
		{
			string status = "";
			Color color = Color.white;
			switch (App.state.connectionStatus.state.value)
			{
				case NetworkRunner.States.Starting:
					status = "Connecting";
					break;
				case NetworkRunner.States.Running:
					status = "Connected";
					color = Color.green;
					break;
				case NetworkRunner.States.Shutdown:
					status = "Disconnected";
					color = Color.red;
					break;
			}
			string message = App.state.connectionStatus.message;
			if (!string.IsNullOrEmpty(message))
			{
				status = status + ": " + message;
			}
			statusText.text = status;
			statusText.color = color;
		}

		private void HandleSessionPropertiesChanged(StateChangedEventArgs args)
		{
			bool pvpEnabled = App.state.netSession.properties.pvpEnabled;
			pvpEnabledText.text = pvpEnabled ? "PVP ENABLED" : "PVP DISABLED";
			pvpEnabledText.color = pvpEnabled ? Color.red : Color.green;
		}

		private void HandleSessionPlayerCountChanged(StateChangedEventArgs args)
		{
			playerCountText.text = "Players: " + App.state.netSession.playerCount.value.ToString();
		}

		private void HandleKeyInput(KeyCode key, TerminalKeyType keyType)
		{
			switch (keyType)
			{
				case TerminalKeyType.AlphaNumeric:
					if ((key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) || (key >= KeyCode.A && key <= KeyCode.Z))
					{
						AddKeyInput(((char)key).ToString());
					}
					break;
				case TerminalKeyType.Backspace:
					Backspace();
					break;
				case TerminalKeyType.Enter:
					Enter();
					break;
				case TerminalKeyType.Random:
					input = "";
					Enter();
					break;
				case TerminalKeyType.RandomNoPVP:
					input = "";
					Enter(new SessionProperties { pvpEnabled = false });
					break;
			}
		}

		public void AddKeyInput(string key)
		{
			if (input.Length < maxInputLength)
			{
				input += key;
				UpdateText();
			}
		}

		public void Enter(SessionProperties properties = null)
		{
			if (OnCodeEntered != null && OnCodeEntered(input, properties))
			{
				input = "";
				UpdateText();
			}
		}

		public void Backspace()
		{
			if (input.Length > 0)
			{
				input = input.Substring(0, input.Length - 1);
				UpdateText();
			}
		}

		private void UpdateText()
		{
			inputText.text = input + "_";
		}
	}
}
