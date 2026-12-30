using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using AnimalCompany.GorillaLocomotion;
using UnityEngine;
using UnityEngine.SpatialTracking;
using UnityEngine.XR.Interaction.Toolkit;

namespace AnimalCompany
{
	public class SpectatorManager : MonoBehaviour
	{
		private static SpectatorManager _instance;

		private static readonly float[] CAMERA_DISTANCES = new float[] { 1f, 3.64f, 7f };

		private int _currentCameraDistanceIndex = 1;

		private const float CAMERA_ROTATE_ANGLE = 45f;

		private float _currentCameraRotateAngle;

		private static readonly Vector3 CAMERA_TO_PLAYER_OFFSET = new Vector3(0f, 1f, -3.5f);

		private NetPlayer _currentTargetPlayer;

		private int _currentTargetPlayerIndex;

		[Header("Camera")]
		[SerializeField]
		private Camera _cameraMain;

		[SerializeField]
		private Camera _cameraSpectator;

		[SerializeField]
		private Transform _spectatorRoot;

		[SerializeField]
		private TrackedPoseDriver _trackedPoseDriverHead;

		[SerializeField]
		private TrackedPoseDriver _trackedPoseDriverSpectator;

		[Header("References")]
		[SerializeField]
		private PlayerView _playerView;

		[SerializeField]
		private Player _gorillaPlayer;

		[SerializeField]
		private XRController _xrControllerLeft;

		[SerializeField]
		private XRController _xrControllerRight;

		private bool _leftJoystickTriggered;

		private bool _rightJoystickTriggered;

		private Dictionary<uint, NetPlayer> _spawnedPlayers => NetPlayer.spawnedPlayers;

		private void Awake()
		{
			if (_instance != null)
			{
				Destroy(gameObject);
				return;
			}
			_instance = this;
		}

		private void OnDestroy()
		{
			if (_instance == this)
			{
				_instance = null;
			}
		}

		private void Update()
		{
			if (!_cameraSpectator.enabled || _spawnedPlayers.Count < 1)
			{
				return;
			}
			if (XRInputManager.GetJoystickValue(HandSide.Left, out Vector2 leftValue))
			{
				bool isTriggered = Mathf.Abs(leftValue.x) > 0.5f || Mathf.Abs(leftValue.y) > 0.5f;
				if (_leftJoystickTriggered != isTriggered)
				{
					_leftJoystickTriggered = isTriggered;
					if (isTriggered)
					{
						if (leftValue.x > 0f)
						{
							_currentTargetPlayerIndex = _currentTargetPlayerIndex < _spawnedPlayers.Count - 1 ? _currentTargetPlayerIndex + 1 : 0;
						}
						else
						{
							_currentTargetPlayerIndex = _currentTargetPlayerIndex < 1 ? _spawnedPlayers.Count - 1 : _currentTargetPlayerIndex - 1;
						}
						if (leftValue.y > 0f)
						{
							_currentCameraDistanceIndex = _currentCameraDistanceIndex < 1 ? CAMERA_DISTANCES.Length - 1 : _currentCameraDistanceIndex - 1;
						}
						else if (leftValue.y < 0f)
						{
							_currentCameraDistanceIndex = _currentCameraDistanceIndex < CAMERA_DISTANCES.Length - 1 ? _currentCameraDistanceIndex + 1 : 0;
						}
						_currentTargetPlayer = new List<NetPlayer>(_spawnedPlayers.Values)[_currentTargetPlayerIndex];
						SetSpectatorCameraToTarget();
					}
				}
			}
			else
			{
				_leftJoystickTriggered = false;
			}
			if (XRInputManager.GetJoystickValue(HandSide.Right, out Vector2 rightValue))
			{
				bool isTriggered = Mathf.Abs(rightValue.x) > 0.5f || Mathf.Abs(rightValue.y) > 0.5f;
				if (_rightJoystickTriggered != isTriggered)
				{
					_rightJoystickTriggered = isTriggered;
					if (isTriggered)
					{
						if (Mathf.Abs(rightValue.x) > 0.5f)
						{
							_currentCameraRotateAngle -= Mathf.Sign(rightValue.x) * CAMERA_ROTATE_ANGLE;
						}
						if (Mathf.Abs(rightValue.y) > 0.5f)
						{
							_currentCameraDistanceIndex -= (int)Mathf.Sign(rightValue.y);
							if (_currentCameraDistanceIndex < 0)
							{
								_currentCameraDistanceIndex = CAMERA_DISTANCES.Length - 1;
							}
							else if (_currentCameraDistanceIndex >= CAMERA_DISTANCES.Length)
							{
								_currentCameraDistanceIndex = 0;
							}
						}
						SetSpectatorCameraToTarget();
					}
				}
			}
			else
			{
				_rightJoystickTriggered = false;
			}
		}

		public static void SetSpectator(bool active)
		{
			uint id = NetPlayer.localPlayerID;
			if (id != 0)
			{
				SetSpectator(active, id);
			}
		}

		public static void SetSpectator(bool active, uint id)
		{
			_instance._currentTargetPlayer = _instance.GetPlayerByID(id);
			_instance._currentTargetPlayerIndex = (int)_instance.GetNetPlayerIndex(id);
			if (_instance._currentTargetPlayer != null)
			{
				_instance.StartCoroutine(_instance.SetSpectatorCoroutine(active));
			}
		}

		private uint GetNetPlayerIndex(uint id)
		{
			return GetNetPlayerIndex(GetPlayerByID(id));
		}

		private uint GetNetPlayerIndex(NetPlayer player)
		{
			uint index = 0;
			foreach (NetPlayer spawnedPlayer in _spawnedPlayers.Values)
			{
				if (spawnedPlayer == player)
				{
					return index;
				}
				index++;
			}
			return 0;
		}

		private IEnumerator SetSpectatorCoroutine(bool isSpectator)
		{
			if (!isSpectator)
			{
				_playerView.SetIsLocalPlayer(true);
				_cameraMain.enabled = true;
				_cameraSpectator.enabled = false;
			}
			_trackedPoseDriverHead.enabled = !isSpectator;
			_trackedPoseDriverSpectator.enabled = isSpectator;
			_xrControllerLeft.enabled = !isSpectator;
			_xrControllerRight.enabled = !isSpectator;
			yield return null;
			if (isSpectator)
			{
				if (!PlayerEditorController.isEditorController)
				{
					_gorillaPlayer.Rotate(_currentTargetPlayer.head.forward);
				}
				SetSpectatorCameraToTarget();
				_cameraMain.enabled = false;
				_cameraSpectator.enabled = true;
				_playerView.SetIsLocalPlayer(false);
			}
		}

		public static void SetSpectatorCameraToTargetExternal()
		{
			_instance.SetSpectatorCameraToTarget();
		}

		private void SetSpectatorCameraToTarget()
		{
			Vector3 headPosition = _currentTargetPlayer.head.position;
			Vector3 headForward = _currentTargetPlayer.head.forward.Flatten().normalized;
			Vector3 offset = headPosition + headForward * CAMERA_TO_PLAYER_OFFSET.z + Vector3.up * CAMERA_TO_PLAYER_OFFSET.y - headPosition;
			Vector3 cameraPosition = headPosition + Quaternion.Euler(0f, _currentCameraRotateAngle, 0f) * offset;
			Vector3 cameraForward = _cameraSpectator.transform.forward.Flatten().normalized;
			Vector3 targetForward = (headPosition - cameraPosition).Flatten().normalized.Flatten().normalized;
			_spectatorRoot.Rotate(Vector3.up, Vector3.SignedAngle(cameraForward, targetForward, Vector3.up));
			Vector3 direction = (cameraPosition - headPosition).normalized;
			_spectatorRoot.position = headPosition + direction * CAMERA_DISTANCES[_currentCameraDistanceIndex] + (_spectatorRoot.position - _cameraSpectator.transform.position);
		}

		private NetPlayer GetPlayerByID(uint id)
		{
			return _spawnedPlayers[id];
		}
	}
}
