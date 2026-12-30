using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR;
using System.Collections.Generic;
using Fusion;
using SpatialSys.ObservableState;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class PlayerWatch : NetworkBehaviour
	{
		public enum WatchDisplay
		{
			Money = 0,
			Map = 1
		}

		private const float PROJ_DISTANCE_TO_EXPAND = 0.88f;

		private const float PROJ_DISTANCE_TO_SHRINK = 0.6f;

		[SerializeField]
		private NetPlayer _player;

		[SerializeField]
		private WalkieTalkieSpeaker _speaker;

		[SerializeField]
		private AudioSource _soundOn;

		[SerializeField]
		private AudioSource _soundOff;

		[SerializeField]
		private PlayerWatchView _view;

		private int _moneyAmountCache;

		private static HashSet<PlayerWatch> _transmittingWalkieTalkies = new HashSet<PlayerWatch>();

		private ChangeDetector _changeDetector;

		private NetPlayer _currentTransmittingPlayer;

		private float _lastChangeTransmissionTime;

		private const float TOGGLE_TIME = 1f;

		private const int TOTAL_CHANNELS = 10;

		private bool _isLookingAtWatch;

		private float _lastHitToggleTime;

		[Networked]
		[OnChangedRender("HandleTransmittingChanged")]
		public int transmittingPlayerObjectID { get; private set; } = -1;

		[Networked]
		[OnChangedRender("HandleChannelChanged")]
		public int channel { get; private set; }

		[OnChangedRender("HandleMoneyChanged")]
		[Networked]
		public int moneyAmount { get; set; }

		[Networked]
		[OnChangedRender("HandleDisplayChanged")]
		public WatchDisplay display { get; set; }

		public bool IsTransmitting => transmittingPlayerObjectID >= 0;

		public bool IsMine => Object != null && Object.HasInputAuthority;

		private void Awake()
		{
			_view.Initialize();
		}

		private void Start()
		{
			if (IsMine)
			{
				App.RegisterObserver(HandleUserWalletChanged, App.state.user.wallet.softCurrency);
				PlayerController.onHealthChanged += OnHealthChanged;
				PlayerController.onBackpackUpdated += OnPlayerBackpackUpdated;
				PlayerController.onHeldWeightUpdated += OnPlayerHeldWeightUpdated;
				XRInputManager.onLeftJoystickClickPressed += HandleSwitchChannelPressed;
			}
		}

		private void OnDestroy()
		{
			App.DeregisterObserver(HandleUserWalletChanged);
			PlayerController.onHealthChanged -= OnHealthChanged;
			PlayerController.onBackpackUpdated -= OnPlayerBackpackUpdated;
			PlayerController.onHeldWeightUpdated -= OnPlayerHeldWeightUpdated;
			XRInputManager.onLeftJoystickClickPressed -= HandleSwitchChannelPressed;
			_transmittingWalkieTalkies.Remove(this);
		}

		private void HandleUserWalletChanged(StateChangedEventArgs args)
		{
			if (IsMine)
			{
				moneyAmount = App.state.user.wallet.softCurrency.value;
				HandleMoneyChanged();
				_moneyAmountCache = moneyAmount;
			}
		}

		private void Update()
		{
			if (!IsMine)
			{
				return;
			}
			if (Time.time - _lastChangeTransmissionTime > TOGGLE_TIME)
			{
				Vector3 mouthPosition = _player.head.position - _player.head.up * 0.1f;
				float sqrDistance = (mouthPosition - transform.position).sqrMagnitude;
				if (!_player.isDie && (sqrDistance < 0.01f || (sqrDistance < 0.025f && transmittingPlayerObjectID >= 0)))
				{
					if (transmittingPlayerObjectID < 0)
					{
						RPC_SetTransmittingPlayer((int)_player.Object.Id.Raw);
						_lastChangeTransmissionTime = Time.time;
					}
				}
				else if (transmittingPlayerObjectID >= 0)
				{
					RPC_SetTransmittingPlayer(-1);
					_lastChangeTransmissionTime = Time.time;
				}
			}
			Vector3 watchToCamera = PlayerController.instance.head.position - _view.transform.position;
			float distance = watchToCamera.magnitude;
			float projection = Mathf.Lerp(1f, Vector3.Dot(watchToCamera / distance, _view.transform.up), distance * 4f);
			bool isLookingAtWatch = projection > (_isLookingAtWatch ? PROJ_DISTANCE_TO_SHRINK : PROJ_DISTANCE_TO_EXPAND);
			if (_isLookingAtWatch != isLookingAtWatch)
			{
				_isLookingAtWatch = isLookingAtWatch;
				_view.SetExpandSize(isLookingAtWatch);
			}
			if (PlayerController.instance != null && (PlayerController.instance.controllerRight.position - transform.position).sqrMagnitude < 0.005f)
			{
				if (Time.time - _lastHitToggleTime > 0.2f)
				{
					ToggleDisplayChange();
				}
				_lastHitToggleTime = Time.time;
			}
		}

		private void OnHealthChanged(int health)
		{
			if (IsMine)
			{
				_view.SetHPLevel(health / 100f);
			}
		}

		private void OnPlayerBackpackUpdated(bool equipped, float fillAmount)
		{
			if (IsMine)
			{
				_view.SetBackpackStatus(equipped, fillAmount);
			}
		}

		private void OnPlayerHeldWeightUpdated(float weight)
		{
			if (IsMine)
			{
				_view.SetWeight(Mathf.Clamp01(weight / 20f * 0.25f));
			}
		}

		[ContextMenu("Switch Channel")]
		private void HandleSwitchChannelPressed()
		{
			if (IsMine)
			{
				channel = (channel + 1) % TOTAL_CHANNELS;
				PlayerController.instance.SetChannel(channel);
				HandleChannelChanged();
			}
		}

		private void HandleChannelChanged()
		{
			_view.SetChannelText(channel);
		}

		private void HandleMoneyChanged()
		{
			_view.SetMoneyText(moneyAmount, _moneyAmountCache, IsMine);
			_moneyAmountCache = moneyAmount;
		}

		private void HandleDisplayChanged()
		{
			_view.SetDisplay(display);
		}

		[Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
		public void RPC_SetTransmittingPlayer(int playerObjectID)
		{
			transmittingPlayerObjectID = playerObjectID;
		}

		public override void Spawned()
		{
			_changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
			if (IsMine)
			{
				_moneyAmountCache = App.state.user.wallet.softCurrency.value;
				moneyAmount = _moneyAmountCache;
			}
			_moneyAmountCache = moneyAmount;
			HandleMoneyChanged();
			HandleChannelChanged();
			HandleDisplayChanged();
		}

		public override void Despawned(NetworkRunner runner, bool hasState)
		{
			base.Despawned(runner, hasState);
			_transmittingWalkieTalkies.Remove(this);
		}

		private void HandleTransmittingChanged()
		{
			if (!IsMine)
			{
				return;
			}
			if (transmittingPlayerObjectID < 0)
			{
				_soundOff.Play();
				_view.SetLED(false);
			}
			else
			{
				_soundOn.Play();
				_view.SetLED(true);
			}
		}

		private void ToggleDisplayChange()
		{
			display = display != WatchDisplay.Map ? WatchDisplay.Map : WatchDisplay.Money;
			XRInputManager.SendHapticImpulse(HandSide.Left, 0.8f, 0.1f);
			XRInputManager.SendHapticImpulse(HandSide.Right, 0.3f, 0.05f);
		}

		private bool IsRightHand(Collider collider)
		{
			XRController controller = collider.GetComponent<XRController>();
			return controller != null && controller.controllerNode == XRNode.RightHand;
		}

		public override void Render()
		{
			base.Render();
			foreach (string change in _changeDetector.DetectChanges(this))
			{
				if (change == nameof(transmittingPlayerObjectID))
				{
					if (transmittingPlayerObjectID < 0)
					{
						_transmittingWalkieTalkies.Remove(this);
					}
					else
					{
						_transmittingWalkieTalkies.Add(this);
					}
				}
			}
			if (!IsMine)
			{
				return;
			}
			NetPlayer closestPlayer = null;
			if (transmittingPlayerObjectID < 0)
			{
				float closestSqrDistance = float.PositiveInfinity;
				foreach (PlayerWatch watch in _transmittingWalkieTalkies)
				{
					if (watch == null || watch.transmittingPlayerObjectID < 0 || watch.channel != channel)
					{
						continue;
					}
					if (NetPlayer.TryGetPlayerByID((uint)watch.transmittingPlayerObjectID, out NetPlayer player) && !player.IsMine)
					{
						float sqrDistance = (player.transform.position - transform.position).sqrMagnitude;
						if (sqrDistance < closestSqrDistance)
						{
							closestPlayer = player;
							closestSqrDistance = sqrDistance;
						}
					}
				}
			}
			if (closestPlayer == _currentTransmittingPlayer)
			{
				return;
			}
			if (_currentTransmittingPlayer != null)
			{
				_speaker.StopPlayback();
				_speaker.Unlink();
			}
			if (closestPlayer != null)
			{
				if (closestPlayer.voiceNetworkObject.SpeakerInUse.RemoteVoice == null)
				{
					closestPlayer = null;
				}
				else
				{
					_speaker.Link(closestPlayer.voiceNetworkObject.SpeakerInUse.RemoteVoice);
					_speaker.StartPlayback();
				}
			}
			_currentTransmittingPlayer = closestPlayer;
		}

	}
}
