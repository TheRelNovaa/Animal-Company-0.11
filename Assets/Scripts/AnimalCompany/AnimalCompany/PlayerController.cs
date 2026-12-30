using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using AnimalCompany.GorillaLocomotion;
using Fusion;
using SpatialSys.ObservableState;
using UnityEngine;

namespace AnimalCompany
{
	public class PlayerController : MonoBehaviour
	{
		private static PlayerController _instance;

		public static Action<HandSide, float> OnHandstep;

		public static Action<bool> OnPlayerDie;

		public static Action<int> onHealthChanged;

		public static Action<bool, float> onBackpackUpdated;

		public static Action<float> onHeldWeightUpdated;

		public static Action<int> onChannelChanged;

		public static Action<float[]> onFingerValuesChanged;

		private static readonly Vector2 HAND_MOVE_DELTA_MIN_MAX = new Vector2(0f, 0.2f);

		private static readonly Vector2 HAND_STEP_VIBRATION_MIN_MAX = new Vector2(0f, 0.5f);

		private const float TIME_TO_REVIVE = 8f;

		[Header("References")]
		[SerializeField]
		private Player _gorillaPlayer;

		[SerializeField]
		private PlayerControlAsset _playerControlAsset;

		[SerializeField]
		private Rigidbody _playerRigidbody;

		[SerializeField]
		private PlayerView _playerView;

		[SerializeField]
		private RandomSFX defaultFootstepSFX;

		[SerializeField]
		private AudioReverbZone _trackedReverbZone;

		[SerializeField]
		[Header("Transforms")]
		private Transform _bodyTransform;

		[SerializeField]
		private Transform _cameraTransform;

		[SerializeField]
		private Transform _handTransformLeft;

		[SerializeField]
		private Transform _handTransformRight;

		[SerializeField]
		private Transform _controllerTransformLeft;

		[SerializeField]
		private Transform _controllerTransformRight;

		[Header("Fingers")]
		[SerializeField]
		private PlayerFingerValueReceiver _fingerValueReceiver;

		[Header("PlayerState")]
		[SerializeField]
		private int _currHealth = 100;

		[SerializeField]
		private bool _isDie;

		public const int MAX_PLAYER_HEALTH = 100;

		private const int REGENERATION_HEALTH = 1;

		private const float REGENERATION_INTERVAL = 3f;

		private WaitForSeconds _regenerationWait = new WaitForSeconds(REGENERATION_INTERVAL);

		private IEnumerator _regenerationCoroutine;

		public Vector3 _forceExternal = Vector3.zero;

		private float _forceDrag = 0.1f;

		private Transform _grabbedTransform;

		private Vector3 _grabbedOffset;

		private IEnumerator _deathCoroutine;

		private Dictionary<AttachedLocation, float> _itemWeights = new Dictionary<AttachedLocation, float>();

		private float _cachedItemWeight;

		private float[] _currFingerValues;

		private FingerUsage _leftHandFingerUsage;

		private FingerUsage _rightHandFingerUsage;

		private Collider[] hitDamageSafeZoneCollidersBuffer = new Collider[1];

		private float _fpsMeasureInterval = 0.5f;

		private float _timeLastMeasure;

		private int _frameCount;

		private Vector3 _spawnPosition = new Vector3(5.3f, 0.5f, 14.3f);

		private Vector3 _spawnDirection = new Vector3(0.6f, 0f, -0.78f);

		private readonly Color[] COLOR_OPTIONS = new Color[] { new Color(1f, 0f, 0f), new Color(0f, 1f, 0f), new Color(0f, 0f, 1f), new Color(0f, 1f, 1f), new Color(1f, 0f, 1f), new Color(1f, 1f, 0.11f), new Color(0f, 0.77f, 1f), new Color(0f, 1f, 0.66f), new Color(1f, 0.44f, 0f), new Color(1f, 0.55f, 0.66f), new Color(0.44f, 0f, 1f), new Color(0.74f, 1f, 0f) };

		private Vector2 _prevLeftJoystickValue;

		private Vector2 _prevRightJoystickValue;

		private bool _prevTrackedleft;

		private bool _prevTrackedRight;

		public static PlayerController instance => _instance;

		public static Color playerColor { get; private set; }

		public Player gorillaPlayer => _gorillaPlayer;

		public PlayerView playerView => _playerView;

		public Transform body => _bodyTransform;

		public Transform head => _cameraTransform;

		public Transform handLeft => _handTransformLeft;

		public Transform handRight => _handTransformRight;

		public Transform controllerLeft => _controllerTransformLeft;

		public Transform controllerRight => _controllerTransformRight;

		public Transform backAttachAnchor => _playerView.backAttachAnchor;

		public int playerChannel { get; private set; }

		private bool snapTurnEnabled { get; set; }

		public HandController leftHandController { get; private set; }

		public HandController rightHandController { get; private set; }

		private void Awake()
		{
			_instance = this;
			SetCurrentHealth(MAX_PLAYER_HEALTH);
			_isDie = false;
			_playerControlAsset.Setup(_gorillaPlayer);
			_playerView.Setup(App.state.user.avatar, _cameraTransform, _handTransformLeft, _handTransformRight, _controllerTransformLeft, _controllerTransformRight, true);
			_gorillaPlayer.onHandCollidingLeft += OnHandCollidingLeft;
			_gorillaPlayer.onHandCollidingRight += OnHandCollidingRight;
			_fingerValueReceiver.onAnyFingerValuesChanged += HandleFingerValuesChanged;
			NetworkManager.onInput += OnNetworkInput;
			Transform spawnTransform;
			if (TeleportTarget.TryGetTeleportTarget(TeleTarget.Lobby_DefaultSpawn, out Transform teleportTarget))
			{
				spawnTransform = teleportTarget;
			}
			else
			{
				spawnTransform = _cameraTransform;
			}
			_spawnPosition = spawnTransform.position;
			_spawnDirection = spawnTransform.forward.Flatten().normalized;
			leftHandController = _controllerTransformLeft.GetComponent<HandController>();
			rightHandController = _controllerTransformRight.GetComponent<HandController>();
			_currFingerValues = new float[6];
			XRInputManager.onMenuButtonPressed += HandleMenuButtonPressed;
			App.RegisterObserver(HandleLocalUserAvatarChanged, App.state.user.avatar);
		}

		private void OnDestroy()
		{
			_instance = null;
			NetworkManager.onInput -= OnNetworkInput;
			XRInputManager.onMenuButtonPressed -= HandleMenuButtonPressed;
			App.DeregisterObserver(HandleLocalUserAvatarChanged);
		}

		private void HandleLocalUserAvatarChanged(StateChangedEventArgs args)
		{
			_playerView.UpdateAvatar(App.state.user.avatar);
			_playerView.SetColor(App.state.user.avatar.primaryColor.value);
		}

		private void MovePlayerDelta(Vector3 moveDelta)
		{
			if (PlayerEditorController.isEditorController)
			{
				PlayerEditorController.editorControllerTransform.position += moveDelta;
				return;
			}
			_playerRigidbody.MovePosition(moveDelta + _gorillaPlayer.transform.position);
			_gorillaPlayer.transform.position = _playerRigidbody.position;
		}

		private void MovePlayerTo(Vector3 position)
		{
			_playerRigidbody.MovePosition(position);
			_gorillaPlayer.transform.position = _playerRigidbody.position;
		}

		private void HandleMenuButtonPressed()
		{
			snapTurnEnabled = !snapTurnEnabled;
		}

		private void FixedUpdate()
		{
			EnvironmentVolumeProfile profile = EnvironmentVolumeManager.instance?.currentProfile;
			if (profile != null && profile.useCustomGravity && _playerRigidbody != null)
			{
				_playerRigidbody.AddForce(profile.customGravity, ForceMode.Acceleration);
			}
		}

		private void Update()
		{
			if (_forceExternal.sqrMagnitude > 0.01f)
			{
				MovePlayerDelta(_forceExternal * Time.deltaTime);
				_forceExternal = Vector3.Lerp(_forceExternal, Vector3.zero, _forceDrag);
			}
			if (_grabbedTransform != null)
			{
				MovePlayerTo(_grabbedTransform.position + _grabbedOffset);
			}
			if (GameManager.isDebug)
			{
				if (Time.time - _timeLastMeasure <= _fpsMeasureInterval)
				{
					_frameCount++;
				}
				else
				{
					float fps = (int)(_frameCount / (Time.time - _timeLastMeasure));
					float ms = 1000f / fps;
					_frameCount = 0;
					_timeLastMeasure = Time.time;
					DebugView.AddText("FPS", "FPS: " + fps.ToString("N0") + ", MS: " + ms.ToString("N0"));
				}
			}
			EnvironmentVolumeProfile profile = EnvironmentVolumeManager.instance?.currentProfile;
			if (profile != null)
			{
				_trackedReverbZone.reverbPreset = profile.reverbPreset;
				if (_playerRigidbody != null)
				{
					_playerRigidbody.useGravity = !profile.useCustomGravity;
				}
			}
			else
			{
				_trackedReverbZone.reverbPreset = AudioReverbPreset.Off;
				if (_playerRigidbody != null)
				{
					_playerRigidbody.useGravity = true;
				}
			}
			if (snapTurnEnabled)
			{
				UpdateSnapTurn();
			}
			leftHandController.UpdateIsTracking(_cameraTransform);
			rightHandController.UpdateIsTracking(_cameraTransform);
		}

		public void PlayerDie(RandomSFX killSound, string hitName)
		{
			if (_isDie)
			{
				return;
			}
			SFXManager.PlaySFXAsRPC(killSound, _gorillaPlayer.transform.position, 1f);
			if (_deathCoroutine != null)
			{
				StopCoroutine(_deathCoroutine);
			}
			_deathCoroutine = SetDeathCoroutine(hitName);
			StartCoroutine(_deathCoroutine);
		}

		public void PlayerHit(int damage, Vector3 position, Quaternion rotation, string hitSound, string killSound, PrefabGenerator.PrefabType prefabType, string hitName)
		{
			PlayerHitInternal(damage, position, rotation, hitSound, killSound, hitName);
			if (_isDie)
			{
				PrefabGenerator.GeneratePrefab(prefabType, _bodyTransform.position, _bodyTransform.rotation);
			}
		}

		public void PlayerHit(int damage, Vector3 position, Quaternion rotation, string hitSound, string killSound, Vector3 force, string hitName)
		{
			_forceExternal += force;
			PlayerHitInternal(damage, position, rotation, hitSound, killSound, hitName);
		}

		public void PlayerHit(int damage, Vector3 position, Quaternion rotation, string hitSound, string killSound, string hitName)
		{
			PlayerHitInternal(damage, position, rotation, hitSound, killSound, hitName);
		}

		private void SetCurrentHealth(int health)
		{
			_currHealth = health;
			onHealthChanged?.Invoke(_currHealth);
		}

		private void PlayerHitInternal(int damage, Vector3 position, Quaternion rotation, string hitSound, string killSound, string hitName)
		{
			int safeZoneCount = Physics.OverlapSphereNonAlloc(_cameraTransform.position, 0.1f, hitDamageSafeZoneCollidersBuffer, LayerMask.GetMask("SafeZone"));
			if (safeZoneCount > 0 || _isDie)
			{
				return;
			}
			XRInputManager.SendHapticImpulse(HandSide.Left, 0.5f, 0.1f);
			XRInputManager.SendHapticImpulse(HandSide.Right, 0.5f, 0.1f);
			SetCurrentHealth(_currHealth - damage);
			_playerView.PlayerHit();
			ScreenEffectManager.PlayerHit();
			_isDie = _currHealth < 1;
			if (_isDie)
			{
				if (_deathCoroutine != null)
				{
					StopCoroutine(_deathCoroutine);
				}
				_deathCoroutine = SetDeathCoroutine(hitName, _forceExternal);
				StartCoroutine(_deathCoroutine);
				if (!string.IsNullOrEmpty(killSound))
				{
					SFXManager.PlaySFXAsRPC(killSound, position, 1f);
				}
			}
			else
			{
				if (!string.IsNullOrEmpty(hitSound))
				{
					SFXManager.PlaySFXAsRPC(hitSound, position, 1f);
				}
				if (_regenerationCoroutine == null)
				{
					_regenerationCoroutine = RegenerationCoroutine();
					StartCoroutine(_regenerationCoroutine);
				}
			}
			PrefabGenerator.GeneratePrefab(PrefabGenerator.PrefabType.Splashes, _bodyTransform.position, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f), true);
		}

		private IEnumerator RegenerationCoroutine()
		{
			while (!_isDie && _currHealth < MAX_PLAYER_HEALTH)
			{
				yield return _regenerationWait;
				SetCurrentHealth(_currHealth + REGENERATION_HEALTH);
			}
			_currHealth = MAX_PLAYER_HEALTH;
			_regenerationCoroutine = null;
		}

		private IEnumerator SetDeathCoroutine(string hitName, Vector3 force = default(Vector3))
		{
			_isDie = true;
			yield return null;
			try
			{
				OnPlayerDie?.Invoke(true);
				Analytics.Track("PlayerDeath", new Dictionary<string, object>
				{
					{ "Position", transform.position },
					{ "Name", hitName }
				});
				_playerView.SetRagdoll(true, force);
			}
			catch (Exception exception)
			{
				Log.Error(exception);
			}
			if (PlayerEditorController.isEditorController)
			{
				SpectatorManager.SetSpectator(true);
				yield return new WaitForSeconds(4f);
				SpectatorManager.SetSpectator(false);
			}
			else
			{
				try
				{
					_gorillaPlayer.enabled = false;
					_playerRigidbody.velocity = Vector3.zero;
					_playerRigidbody.useGravity = false;
					SpectatorManager.SetSpectator(true);
				}
				catch (Exception exception)
				{
					Log.Error(exception);
				}
				yield return new WaitForSeconds(TIME_TO_REVIVE);
				try
				{
					SpectatorManager.SetSpectator(false);
					ScreenEffectManager.FadeInOut(1f, 0.5f, 1f, null, null, null, true);
				}
				catch (Exception exception)
				{
					Log.Error(exception);
				}
				yield return new WaitForSeconds(1.3f);
			}
			try
			{
				SetCurrentHealth(MAX_PLAYER_HEALTH);
				_isDie = false;
				OnPlayerDie?.Invoke(false);
				_playerView.SetRagdoll(false, Vector3.zero);
				if (!PlayerEditorController.isEditorController)
				{
					_gorillaPlayer.enabled = true;
					_playerRigidbody.useGravity = true;
					if (TeleportTarget.TryGetTeleportTarget(TeleTarget.Lobby_DefaultSpawn, out Transform respawnTarget))
					{
						Respawn(respawnTarget);
					}
					else
					{
						Respawn(_spawnPosition, _spawnDirection);
					}
				}
				else if (TeleportTarget.TryGetTeleportTarget(TeleTarget.Lobby_DefaultSpawn, out Transform editorRespawnTarget))
				{
					PlayerEditorController.editorControllerTransform.SetPositionAndRotation(editorRespawnTarget.position, editorRespawnTarget.rotation);
				}
				else
				{
					PlayerEditorController.editorControllerTransform.SetPositionAndRotation(_spawnPosition, Quaternion.LookRotation(_spawnDirection));
				}
			}
			catch (Exception exception)
			{
				Log.Error(exception);
			}
		}

		public void Respawn(Transform targetTransform, bool dropItems = false)
		{
			Respawn(targetTransform.position, targetTransform.forward, dropItems);
		}

		public void Respawn(Vector3 targetPosition, bool dropItems = false)
		{
			NetPlayer localPlayer = NetPlayer.localPlayer;
			if (dropItems && localPlayer != null)
			{
				localPlayer.DropItemsIfHolding();
			}
			_gorillaPlayer.Reposition(targetPosition);
			_playerView.UpdateTransforms();
			if (!dropItems && localPlayer != null)
			{
				localPlayer.RepositionItemsIfHolding();
			}
		}

		public void Respawn(Vector3 targetPosition, Vector3 targetDirection, bool dropItems = false)
		{
			NetPlayer localPlayer = NetPlayer.localPlayer;
			if (dropItems && localPlayer != null)
			{
				localPlayer.DropItemsIfHolding();
			}
			_gorillaPlayer.Reposition(targetPosition, targetDirection);
			_playerView.UpdateTransforms();
			if (!dropItems && localPlayer != null)
			{
				localPlayer.RepositionItemsIfHolding();
			}
		}

		public void AttachToTransform(bool attach, Transform transform, bool moveToTransformImmediately = false, Vector3 offset = default(Vector3))
		{
			_gorillaPlayer.SetActiveHandCollisions(!attach);
			_grabbedTransform = attach ? transform : null;
			_grabbedOffset = moveToTransformImmediately ? offset : _gorillaPlayer.transform.position - _grabbedTransform.position;
		}

		public void UpdateBackpack(bool equipped, float fillAmount)
		{
			onBackpackUpdated?.Invoke(equipped, fillAmount);
		}

		public void SetChannel(int channel)
		{
			playerChannel = channel;
			onChannelChanged?.Invoke(channel);
		}

		public void AddItemContactPoint(Vector3 position, Vector3 prevPosition)
		{
			_gorillaPlayer.AddItemContactPoint(position, prevPosition);
		}

		public void AddExternalForce(Vector3 velocity)
		{
			_gorillaPlayer.AddExternalForceVelocity(velocity);
		}

		public void AddGrabOffset(Vector3 offset)
		{
			_gorillaPlayer.AddGrabPositionOffset(offset);
		}

		public void SetItemWeight(AttachedLocation slot, float weight)
		{
			_itemWeights[slot] = weight;
			float totalWeight = 0f;
			foreach (float itemWeight in _itemWeights.Values)
			{
				totalWeight += itemWeight;
			}
			if (totalWeight != _cachedItemWeight)
			{
				_cachedItemWeight = totalWeight;
				onHeldWeightUpdated?.Invoke(totalWeight);
			}
			_gorillaPlayer.SetItemWeight(totalWeight);
		}

		public void SetFingerUsage(HandSide side, FingerUsage fingerUsage)
		{
			if (side == HandSide.Left)
			{
				_leftHandFingerUsage = fingerUsage;
			}
			else
			{
				_rightHandFingerUsage = fingerUsage;
			}
			HandleFingerValuesChanged(_currFingerValues);
		}

		private void OnHandCollidingLeft(RaycastHit hit, Vector3 moveDelta)
		{
			OnHandColliding(hit, moveDelta, HandSide.Left);
		}

		private void OnHandCollidingRight(RaycastHit hit, Vector3 moveDelta)
		{
			OnHandColliding(hit, moveDelta, HandSide.Right);
		}

		private void OnHandColliding(RaycastHit hit, Vector3 moveDelta, HandSide handSide)
		{
			HandleHandCollision(hit.collider, hit.point, moveDelta, handSide);
		}

		public void OnItemCollision(Collision collision, Vector3 velocity, HandSide handSide)
		{
			HandleHandCollision(collision.collider, collision.contacts[0].point, velocity * Time.deltaTime, handSide);
		}

		private void HandleHandCollision(Collider collider, Vector3 point, Vector3 moveDelta, HandSide handSide)
		{
			if (collider == null)
			{
				return;
			}
			float strength = Mathf.InverseLerp(HAND_MOVE_DELTA_MIN_MAX.x, HAND_MOVE_DELTA_MIN_MAX.y, moveDelta.magnitude);
			XRInputManager.SendHapticImpulse(handSide, Mathf.Lerp(HAND_STEP_VIBRATION_MIN_MAX.x, HAND_STEP_VIBRATION_MIN_MAX.y, strength), 0.1f);
			RandomSFX footstepSFX = defaultFootstepSFX;
			if (collider.TryGetComponent(out SurfaceComponent surface) && surface.surfaceDefinition != null)
			{
				if (surface.surfaceDefinition.footstepSFX != null)
				{
					footstepSFX = surface.surfaceDefinition.footstepSFX;
				}
				int damage = surface.surfaceDefinition.damageOnPlayerTouch;
				if (damage > 0)
				{
					PlayerHitInternal(damage, point, Quaternion.identity, null, null, "SurfaceTouch: " + surface.surfaceDefinition.name);
				}
				if (surface.surfaceDefinition.vfxOnTouch)
				{
					NetworkVFX.PlayVFX(surface.surfaceDefinition.touchVFX, point, Quaternion.identity);
				}
			}
			footstepSFX.Play(point, strength, SFXPlayMode.LocalAndRemote);
			OnHandstep?.Invoke(handSide, strength);
		}

		private void SanitizeFingerValues(float[] fingerValues, int startIndex, FingerUsage fingerUsage)
		{
			int usage = (int)fingerUsage;
			if ((usage & 1) != 0)
			{
				fingerValues[startIndex] = 1f;
			}
			if ((usage & 2) != 0)
			{
				fingerValues[startIndex + 1] = 1f;
			}
			if ((usage & 4) != 0)
			{
				fingerValues[startIndex + 2] = 1f;
			}
		}

		private void HandleFingerValuesChanged(float[] fingerValues)
		{
			Array.Copy(fingerValues, _currFingerValues, _currFingerValues.Length);
			if (_leftHandFingerUsage != 0)
			{
				SanitizeFingerValues(fingerValues, 0, _leftHandFingerUsage);
			}
			if (_rightHandFingerUsage != 0)
			{
				SanitizeFingerValues(fingerValues, 3, _rightHandFingerUsage);
			}
			_playerView.SetFingerValues(HandSide.Left, fingerValues[0], fingerValues[1], fingerValues[2]);
			_playerView.SetFingerValues(HandSide.Right, fingerValues[3], fingerValues[4], fingerValues[5]);
			leftHandController.SetFingersExtended(fingerValues[0] < 0.5f, fingerValues[1] < 0.5f, fingerValues[2] < 0.5f);
			rightHandController.SetFingersExtended(fingerValues[3] < 0.5f, fingerValues[4] < 0.5f, fingerValues[5] < 0.5f);
			onFingerValuesChanged?.Invoke(fingerValues);
		}

		private void UpdateSnapTurn()
		{
			float turn = CheckToTurn(HandSide.Left, ref _prevLeftJoystickValue) + CheckToTurn(HandSide.Right, ref _prevRightJoystickValue);
			if (turn != 0f)
			{
				_gorillaPlayer.Turn(turn * 90f);
			}

			static float CheckToTurn(HandSide handSide, ref Vector2 prevValue)
			{
				XRInputManager.GetJoystickValue(handSide, out Vector2 value);
				float direction = 0f;
				if (value.x < -0.7f && prevValue.x >= -0.7f)
				{
					direction = -1f;
				}
				else if (value.x > 0.7f && prevValue.x <= 0.7f)
				{
					direction = 1f;
				}
				prevValue = value;
				return direction;
			}
		}

		private void OnNetworkInput(NetworkInput input)
		{
			NetPlayerInput playerInput = default(NetPlayerInput);
			if (_playerView.mode == PlayerView.Mode.Ragdoll)
			{
				playerInput.bodyPosition = _playerView.ragdollHead.position;
				playerInput.bodyRotation = _playerView.ragdollHead.rotation;
				playerInput.headPosition = _playerView.ragdollHead.position;
				playerInput.headRotation = _playerView.ragdollHead.rotation;
				playerInput.rightControllerPosition = _playerView.ragdollHandRight.position;
				playerInput.rightControllerRotation = _playerView.ragdollHandRight.rotation;
				playerInput.leftControllerPosition = _playerView.ragdollHandLeft.position;
				playerInput.leftControllerRotation = _playerView.ragdollHandLeft.rotation;
				playerInput.rightHandPosition = _playerView.ragdollHandRight.position;
				playerInput.rightHandRotation = _playerView.ragdollHandRight.rotation;
				playerInput.leftHandPosition = _playerView.ragdollHandLeft.position;
				playerInput.leftHandRotation = _playerView.ragdollHandLeft.rotation;
			}
			else if (_playerView.mode == PlayerView.Mode.Tracking)
			{
				playerInput.bodyPosition = _bodyTransform.position;
				playerInput.bodyRotation = Quaternion.LookRotation(_bodyTransform.forward.Flatten().normalized);
				playerInput.headPosition = _cameraTransform.position;
				playerInput.headRotation = _cameraTransform.rotation;
				playerInput.rightControllerPosition = _controllerTransformRight.position;
				playerInput.rightControllerRotation = _controllerTransformRight.rotation;
				playerInput.leftControllerPosition = _controllerTransformLeft.position;
				playerInput.leftControllerRotation = _controllerTransformLeft.rotation;
				playerInput.rightHandPosition = _handTransformRight.position;
				playerInput.rightHandRotation = _controllerTransformRight.rotation;
				playerInput.leftHandPosition = _handTransformLeft.position;
				playerInput.leftHandRotation = _controllerTransformLeft.rotation;
			}
			input.Set(playerInput);
		}
	}
}
