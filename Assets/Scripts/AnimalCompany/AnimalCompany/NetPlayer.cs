using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Fusion;
using Photon.Voice.Fusion;
using Photon.Voice.Unity;
using SpatialSys.CommandLib;
using SpatialSys.ObservableState;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	[DefaultExecutionOrder(101)]
	public class NetPlayer : NetworkBehaviour, IDamageable
	{
		public const string EDITOR_PREFS_MIC_ENABLED = "AC_MIC_ENABLED";

		public const int EXECUTION_ORDER = 101;

		public VoiceNetworkObject voiceNetworkObject;

		public Transform head;

		public Transform handLeft;

		public Transform handRight;

		public Transform backAttachAnchor;

		[SerializeField]
		private PlayerView _view;

		[SerializeField]
		private Recorder _recorder;

		[SerializeField]
		private Speaker _speaker;

		[SerializeField]
		private HandInteractor[] _interactors;

		[SerializeField]
		private AttachedItemAnchor[] _attachedItemAnchors;

		[SerializeField]
		private Nametag _nametag;

		private ChangeDetector _changeDetector;

		private float _voiceVolume;

		private float _handstepVolume;

		private Coroutine _voiceVolumeUpdater;

		private static Dictionary<uint, NetPlayer> _spawnedPlayers = new Dictionary<uint, NetPlayer>();

		private static NetPlayer _localPlayer;

		private string _userID;

		private int _handCollidedCounter;

		private AudioSource _speakerAudioSource;

		private const float VOICE_VOLUME_DETECTION_MULT = 5f;

		private CommandHandle _getUserIDCommandHandle = CommandHandle.Default;

		[Networked]
		public int Token { get; set; }

		[Networked]
		[OnChangedRender("HandleIsDeadChanged")]
		public bool isDie { get; set; }

		[Networked]
		[OnChangedRender("HandleDisplayNameChanged")]
		public string displayName { get; set; } = "???";

		[OnChangedRender("HandleChannelChanged")]
		[Networked]
		public int channel { get; set; }

		[Networked]
		public float playerVolume { get; set; }

		[Networked]
		[OnChangedRender("HandleFingerValuesChanged")]
		public FingerValues fingerValues { get; set; }

		public bool IsMine => Object.HasInputAuthority;

		public AttachedItemAnchor[] anchors => _attachedItemAnchors;

		public static Dictionary<uint, NetPlayer> spawnedPlayers => _spawnedPlayers;

		public static NetPlayer localPlayer
		{
			get
			{
				if (_localPlayer == null)
				{
					_localPlayer = _spawnedPlayers.Values.FirstOrDefault(p => p != null && p.IsMine);
				}
				return _localPlayer;
			}
		}

		public static uint localPlayerID => localPlayer != null && localPlayer.Object != null ? localPlayer.Object.Id.Raw : 0u;

		public uint playerID => Object.Id.Raw;

		public AttachedItemAnchor backItemAttachAnchor { get; private set; }

		public Color playerColor { get; private set; }

		private void Awake()
		{
			_speakerAudioSource = _speaker.GetComponent<AudioSource>();
			backItemAttachAnchor = backAttachAnchor.GetComponent<AttachedItemAnchor>();
		}

		private void OnDestroy()
		{
			if (!_getUserIDCommandHandle.hasFinalized)
			{
				_getUserIDCommandHandle.Cancel();
			}
			App.DeregisterObserver(HandleLocalPlayerDisplayNameStateChanged);
			App.DeregisterObserver(HandleRemoteAvatarChanged);
			App.DeregisterObserver(HandleLocalAvatarChanged);
		}

		public static bool TryGetPlayerByID(uint id, out NetPlayer player)
		{
			return _spawnedPlayers.TryGetValue(id, out player);
		}

		public override void Spawned()
		{
			base.Spawned();
			_changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
			_userID = Runner.GetPlayerUserId(Object.InputAuthority);
			_getUserIDCommandHandle = App.ExecuteCommand(Commands.Coroutine(GetUserIDAndRegister));
			if (!Object.HasInputAuthority)
			{
				_view.Setup(null, head, handLeft, handRight, handLeft, handRight, false);
				_voiceVolumeUpdater = StartCoroutine(RemoteVoiceVolumeUpdater());
			}
			else
			{
				_view.gameObject.SetActive(false);
				App.RegisterObserver(HandleLocalPlayerDisplayNameStateChanged, App.state.user.displayName);
				App.RegisterObserver(HandleLocalAvatarChanged, App.state.user.avatar);
				PlayerController.OnHandstep += HandleHandStep;
				PlayerController.OnPlayerDie += HandlePlayerDie;
				PlayerController.onChannelChanged += HandleLocalPlayerChannelChanged;
				PlayerController.onFingerValuesChanged += HandleLocalPlayerFingerValuesChanged;
				_voiceVolumeUpdater = StartCoroutine(VoiceVolumeUpdater());
				foreach (AttachedItemAnchor anchor in _attachedItemAnchors)
				{
					anchor.onGrabChanged += HandleGrabbedItemWeightChanged;
					anchor.onGrabbedItemMassChanged += HandleGrabbedItemWeightChanged;
					anchor.onItemCollision += HandleItemCollision;
				}
			}
			HandleDisplayNameChanged();
			_spawnedPlayers.Add(Object.Id.Raw, this);
		}

		public override void Despawned(NetworkRunner runner, bool hasState)
		{
			base.Despawned(runner, hasState);
			_spawnedPlayers.Remove(Object.Id.Raw);
			PlayerController.OnHandstep -= HandleHandStep;
			PlayerController.OnPlayerDie -= HandlePlayerDie;
			PlayerController.onChannelChanged -= HandleLocalPlayerChannelChanged;
			PlayerController.onFingerValuesChanged -= HandleLocalPlayerFingerValuesChanged;
			if (!_getUserIDCommandHandle.hasFinalized)
			{
				_getUserIDCommandHandle.Cancel();
			}
			App.DeregisterObserver(HandleLocalPlayerDisplayNameStateChanged);
			App.DeregisterObserver(HandleRemoteAvatarChanged);
			App.DeregisterObserver(HandleLocalAvatarChanged);
			if (_voiceVolumeUpdater != null)
			{
				StopCoroutine(_voiceVolumeUpdater);
			}
		}

		private IEnumerator<Command> GetUserIDAndRegister()
		{
			while (true)
			{
				_userID = Runner.GetPlayerUserId(Object.InputAuthority);
				if (!string.IsNullOrEmpty(_userID))
				{
					break;
				}
				yield return Commands.WaitForSeconds(1f);
			}
			if (!IsMine)
			{
				App.DeregisterObserver(HandleRemoteAvatarChanged);
				App.RegisterKeyObserver(HandleRemoteAvatarChanged, _userID, App.state.userAvatars);
			}
		}

		private void HandleLocalAvatarChanged(StateChangedEventArgs args)
		{
			playerColor = App.state.user.avatar.primaryColor;
			if (!args.initialize)
			{
				RPC_RequestAvatarRefresh(_userID);
			}
		}

		private void HandleRemoteAvatarChanged(StateChangedEventArgs args)
		{
			if (string.IsNullOrEmpty(_userID))
			{
				return;
			}
			App.state.userAvatars.TryGetValue(_userID, out UserAvatarState avatarState);
			if (avatarState == null)
			{
				return;
			}
			playerColor = avatarState.primaryColor;
			_view.UpdateAvatar(avatarState);
			_view.SetColor(avatarState.primaryColor);
		}

		private void HandleGrabbedItemWeightChanged(AttachedLocation location, GrabbableItem item)
		{
			float mass = item == null ? 0f : item.itemRigidbody.mass;
			if (location == AttachedLocation.Back)
			{
				mass *= 0.5f;
			}
			else if (item != null && item.gameObject.tag == "Backpack")
			{
				mass += mass;
			}
			if (PlayerController.instance != null)
			{
				PlayerController.instance.SetItemWeight(location, mass);
			}
		}

		private void HandleItemCollision(AttachedLocation location, Collision collision, Vector3 velocity)
		{
			if ((location == AttachedLocation.LeftHand || location == AttachedLocation.RightHand) && PlayerController.instance != null)
			{
				PlayerController.instance.OnItemCollision(collision, velocity, location == AttachedLocation.LeftHand ? HandSide.Left : HandSide.Right);
			}
		}

		private void HandleHandStep(HandSide side, float intensity01)
		{
			RPC_DoHandstep(side, intensity01);
		}

		private void HandlePlayerDie(bool isDie)
		{
			RPC_DoPlayerDie(isDie);
			if (Object.HasInputAuthority)
			{
				DropItemsIfHolding();
			}
		}

		private void HandleLocalPlayerChannelChanged(int playerChannel)
		{
			channel = playerChannel;
		}

		private void HandleLocalPlayerDisplayNameStateChanged(StateChangedEventArgs args)
		{
			displayName = App.state.user.displayName;
			if (string.IsNullOrEmpty(displayName))
			{
				displayName = "???";
			}
		}

		public void DropItemsIfHolding()
		{
			foreach (AttachedItemAnchor anchor in _attachedItemAnchors)
			{
				anchor.DropItemIfHolding();
			}
		}

		public void RepositionItemsIfHolding()
		{
			foreach (AttachedItemAnchor anchor in _attachedItemAnchors)
			{
				anchor.RepositionItemIfHolding();
			}
		}

		public void DropItemIfHolding(AttachedLocation handSide)
		{
			_attachedItemAnchors[(int)handSide].DropItemIfHolding();
		}

		[Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
		public void RPC_DoHandstep(HandSide side, float intensity01)
		{
			if (_handstepVolume < intensity01)
			{
				_handstepVolume = intensity01;
			}
			_handCollidedCounter = 2;
		}

		[Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
		public void RPC_DoPlayerDie(bool isDie)
		{
			this.isDie = isDie;
		}

		[Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
		public void RPC_SetVoiceVolume(float volume)
		{
			_voiceVolume = volume;
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (GetInput(out NetPlayerInput input))
			{
				transform.SetPositionAndRotation(input.bodyPosition, input.bodyRotation);
				head.SetPositionAndRotation(input.headPosition, input.headRotation);
				handRight.SetPositionAndRotation(input.rightHandPosition, input.rightHandRotation);
				handLeft.SetPositionAndRotation(input.leftHandPosition, input.leftHandRotation);
			}
			if (_handCollidedCounter > 0)
			{
				_handCollidedCounter--;
				if (_handCollidedCounter == 0)
				{
					_handstepVolume = 0f;
				}
			}
			playerVolume = Mathf.Max(_voiceVolume * VOICE_VOLUME_DETECTION_MULT, _handstepVolume);
			if (Runner.GameMode == GameMode.Shared)
			{
				Runner.AddPlayerAreaOfInterest(Runner.LocalPlayer, transform.position, 50f);
			}
		}

		private void HandleIsDeadChanged()
		{
			if (!Object.HasInputAuthority)
			{
				_speakerAudioSource.volume = isDie ? 0f : 1f;
			}
			else if (_recorder != null)
			{
				_recorder.TransmitEnabled = !isDie;
			}
		}

		private void HandleDisplayNameChanged()
		{
			_nametag.SetName(displayName);
		}

		private void HandleChannelChanged()
		{
		}

		private void HandleLocalPlayerFingerValuesChanged(float[] fingerValues)
		{
			RPC_PlayerFingerValuesChanged(fingerValues);
		}

		[Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
		public void RPC_PlayerFingerValuesChanged(float[] fingerValues)
		{
			this.fingerValues = new FingerValues
			{
				leftThumbValue = fingerValues[0],
				leftIndexValue = fingerValues[1],
				leftMiddleValue = fingerValues[2],
				rightThumbValue = fingerValues[3],
				rightIndexValue = fingerValues[4],
				rightMiddleValue = fingerValues[5]
			};
		}

		private void HandleFingerValuesChanged()
		{
			_view.SetFingerValues(HandSide.Left, fingerValues.leftThumbValue, fingerValues.leftIndexValue, fingerValues.leftMiddleValue);
			_view.SetFingerValues(HandSide.Right, fingerValues.rightThumbValue, fingerValues.rightIndexValue, fingerValues.rightMiddleValue);
		}

		private IEnumerator VoiceVolumeUpdater()
		{
			while (true)
			{
				RPC_SetVoiceVolume(_recorder.LevelMeter.AccumAvgPeakAmp);
				_recorder.LevelMeter.ResetAccumAvgPeakAmp();
				yield return new WaitForSeconds(0.5f);
			}
		}

		private IEnumerator RemoteVoiceVolumeUpdater()
		{
			float[] sampleData = new float[256];
			while (true)
			{
				float volume = 0f;
				if (_speakerAudioSource != null && _speakerAudioSource.isPlaying && _speakerAudioSource.clip.GetData(sampleData, _speakerAudioSource.timeSamples))
				{
					float max = 0f;
					foreach (float sample in sampleData)
					{
						if (sample > max)
						{
							max = sample;
						}
					}
					volume = max * 5f;
				}
				_view.UpdateVoice(volume);
				yield return null;
			}
		}

		private void LateUpdate()
		{
			if (HasInputAuthority)
			{
				if (PlayerController.instance != null)
				{
					PlayerController player = PlayerController.instance;
					transform.SetPositionAndRotation(player.body.position, Quaternion.LookRotation(player.body.forward.Flatten()));
					head.SetPositionAndRotation(player.head.position, player.head.rotation);
					handLeft.SetPositionAndRotation(player.handLeft.position, player.controllerLeft.rotation);
					handRight.SetPositionAndRotation(player.handRight.position, player.controllerRight.rotation);
					backAttachAnchor.SetPositionAndRotation(player.backAttachAnchor.position, player.backAttachAnchor.rotation);
				}
			}
			else
			{
				backAttachAnchor.SetPositionAndRotation(_view.backAttachAnchor.position, _view.backAttachAnchor.rotation);
			}
		}

		public static bool IsPVPSource(NetworkRunner runner, NetworkBehaviourId source)
		{
			if (!runner.TryFindBehaviour(source, out NetworkBehaviour behaviour))
			{
				return true;
			}
			if (behaviour == null)
			{
				return false;
			}
			if (behaviour is Shotgun || behaviour is Crowbar || behaviour is GrabbableItem || behaviour is FlareGunProjectile)
			{
				return true;
			}
			if (behaviour is Explosion explosion && explosion.isPVPSource)
			{
				return !explosion.HasStateAuthority;
			}
			return false;
		}

		public bool ShouldApplyHit(NetworkBehaviourId source)
		{
			if (App.state.netSession.properties.pvpEnabled)
			{
				return true;
			}
			return !IsPVPSource(Runner, source);
		}

		[Rpc(RpcSources.All, RpcTargets.InputAuthority)]
		public void RPC_PlayerHit(int damage, Vector3 position, Quaternion rotation, string hitSound, string killSound, string hitName, NetworkBehaviourId source)
		{
			if (Object.HasInputAuthority && ShouldApplyHit(source))
			{
				PlayerController.instance.PlayerHit(damage, position, rotation, hitSound, killSound, hitName);
			}
		}

		[Rpc(RpcSources.All, RpcTargets.InputAuthority)]
		public void RPC_PlayerHit(int damage, Vector3 position, Quaternion rotation, string hitSound, string killSound, Vector3 force, string hitName, NetworkBehaviourId source)
		{
			if (Object.HasInputAuthority && ShouldApplyHit(source))
			{
				PlayerController.instance.PlayerHit(damage, position, rotation, hitSound, killSound, force, hitName);
			}
		}

		[Rpc(RpcSources.All, RpcTargets.InputAuthority)]
		public void RPC_PlayerHit(int damage, Vector3 position, Quaternion rotation, string hitSound, string killSound, PrefabGenerator.PrefabType prefabType, string hitName, NetworkBehaviourId source)
		{
			if (Object.HasInputAuthority && ShouldApplyHit(source))
			{
				PlayerController.instance.PlayerHit(damage, position, rotation, hitSound, killSound, prefabType, hitName);
			}
		}

		[Rpc(RpcSources.StateAuthority, RpcTargets.All)]
		public void RPC_RequestAvatarRefresh(string userID)
		{
			if (!Object.HasInputAuthority && !string.IsNullOrEmpty(userID))
			{
				UserAvatarsCacheManager.RefetchUserAvatar(userID);
			}
		}

		public void PlayerHit(int damage, Transform hitTransform, RandomSFX hitSound, RandomSFX killSound, string hitName, NetworkBehaviourId source)
		{
			RPC_PlayerHit(damage, hitTransform.position, hitTransform.rotation, hitSound.name, killSound.name, hitName, source);
		}

		public void PlayerHit(int damage, Transform hitTransform, RandomSFX hitSound, RandomSFX killSound, Vector3 force, string hitName, NetworkBehaviourId source)
		{
			RPC_PlayerHit(damage, hitTransform.position, hitTransform.rotation, hitSound.name, killSound.name, force, hitName, source);
		}

		public void PlayerHit(int damage, Transform hitTransform, RandomSFX hitSound, RandomSFX killSound, PrefabGenerator.PrefabType prefabType, string hitName, NetworkBehaviourId source)
		{
			RPC_PlayerHit(damage, hitTransform.position, hitTransform.rotation, hitSound.name, killSound.name, prefabType, hitName, source);
		}

		public void Hit(int damage, Vector3 position, RandomSFX hitSound, RandomSFX killSound, Vector3 force, string hitName, NetworkBehaviourId source)
		{
			RPC_PlayerHit(damage, position, Quaternion.identity, hitSound != null ? hitSound.name : "", killSound != null ? killSound.name : "", force, hitName, source);
		}

	}
}
