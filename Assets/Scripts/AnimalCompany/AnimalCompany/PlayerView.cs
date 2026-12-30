using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using AnimalCompany.AvatarSystem;
using UnityEngine;

namespace AnimalCompany
{
	public class PlayerView : MonoBehaviour
	{
		public enum Mode
		{
			Tracking = 0,
			Ragdoll = 1
		}

		private static readonly Quaternion HIP_ROTATION_OFFSET_LEFT = Quaternion.Euler(0f, 90f, 90f);

		private static readonly Quaternion HIP_ROTATION_OFFSET_RIGHT = Quaternion.Euler(0f, -90f, -90f);

		private static readonly Vector3 HAND_ROTATION_OFFSET_LEFT = new Vector3(-60f, 90f, 90f);

		private static readonly Vector3 HAND_ROTATION_OFFSET_RIGHT = new Vector3(-60f, -90f, -90f);

		private Quaternion _handRotationOffsetLeft;

		private Quaternion _handRotationOffsetRight;

		public Vector3 HAND_POSITION_OFFSET_LEFT = new Vector3(0f, 0f, -0.1f);

		public Vector3 HAND_POSITION_OFFSET_RIGHT = new Vector3(0f, 0f, -0.1f);

		private const string KEYWORD_EMISSION = "_EMISSION";

		private static readonly int PROP_EMISSION_COLOR = Shader.PropertyToID("_EmissionColor");

		private static readonly int PROP_PLAYER_VOLUME = Shader.PropertyToID("_PlayerVolume");

		[SerializeField]
		[Header("References")]
		private Transform _cameraTransform;

		[SerializeField]
		private Transform _handTransformLeft;

		[SerializeField]
		private Transform _handTransformRight;

		[SerializeField]
		private Transform _controllerTransformLeft;

		[SerializeField]
		private Transform _controllerTransformRight;

		[SerializeField]
		private Transform _backAttachAnchor;

		[Header("Adjustment")]
		[SerializeField]
		private Transform _lowerArmBoneLeft;

		[SerializeField]
		private Transform _lowerArmBoneRight;

		[SerializeField]
		private Transform _handBoneLeft;

		[SerializeField]
		private Transform _handBoneRight;

		[SerializeField]
		[Header("Avatar Body")]
		private AvatarView _avatarView;

		[Header("IK")]
		[SerializeField]
		private Transform _cameraTarget;

		[SerializeField]
		private Transform _handTargetLeft;

		[SerializeField]
		private Transform _handTargetRight;

		[SerializeField]
		private Transform _handHintLeft;

		[SerializeField]
		private Transform _handHintRight;

		[Header("Fingers")]
		[SerializeField]
		private PlayerFingerView[] _fingerViews;

		[Header("Ragdoll")]
		[SerializeField]
		private Mode _mode;

		[SerializeField]
		private GameObject[] _ragdollGameObjects;

		[SerializeField]
		private Rigidbody[] _ragdollRigidbodies;

		private const float _maxArmLength = 0.75f;

		private const float _armFollowIntensity = 0.3f;

		private const float _armFollowDamping = 0.2f;

		private const float _ragdollGravityIntensity = 0.005f;

		private Vector3 _velocityHandLeft = Vector3.zero;

		private Vector3 _velocityHandRight = Vector3.zero;

		private Vector3 _prevHandPositionLeft;

		private Vector3 _prevHandPositionRight;

		[SerializeField]
		[Header("Mouse Movement")]
		private float _volumeSmoothStrengh = 2f;

		[Range(0f, 1f)]
		[SerializeField]
		private float _volumeSmoothDrag = 0.15f;

		[SerializeField]
		private float _volumeTremoloSpeed = 75f;

		[Range(0f, 0.1f)]
		[SerializeField]
		private float _volumeTremoloAmplitude = 0.04f;

		[SerializeField]
		private float _eyeScaleByVolume = 1.5f;

		private float _volumeSmooth;

		private float _volumeSmoothVelocity;

		private float _eyeScaleDefault = 100f;

		[SerializeField]
		[Header("Elastic Hip")]
		private float _elasticHipStrength = 7f;

		[SerializeField]
		[Range(0f, 1f)]
		private float _elasticHipDrag = 0.1f;

		[SerializeField]
		private Transform _hipTipLeft;

		[SerializeField]
		private Transform _hipTipRight;

		[SerializeField]
		private Transform _hipBoneLeft;

		[SerializeField]
		private Transform _hipBoneRight;

		[SerializeField]
		private Transform _spineBone;

		private Vector3 _hipTipPositionSpineSpaceLeft;

		private Vector3 _hipTipPositionSpineSpaceRight;

		private Vector3 _hipTipElasticPositionLeft;

		private Vector3 _hipTipElasticPositionRight;

		private Vector3 _hipElasticVelocityLeft = Vector3.zero;

		private Vector3 _hipElasticVelocityRight = Vector3.zero;

		[SerializeField]
		[Header("Debug")]
		private bool _isTest;

		[SerializeField]
		private bool _disableTracking;

		[Range(0f, 1f)]
		[SerializeField]
		private float _testVoiceVolume;

		private bool _isLocalPlayer;

		private IEnumerator _playerHitCoroutine;

		public AvatarView avatarView => _avatarView;

		public Mode mode => _mode;

		public Transform ragdollHead => _ragdollGameObjects[0].transform;

		public Transform ragdollHandLeft => _ragdollGameObjects[1].transform;

		public Transform ragdollHandRight => _ragdollGameObjects[2].transform;

		public Transform backAttachAnchor => _backAttachAnchor;

		public void SetRagdoll(bool ragdoll, Vector3 force = default(Vector3))
		{
			_mode = ragdoll ? Mode.Ragdoll : Mode.Tracking;
			if (ragdoll)
			{
				_cameraTarget.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
			}
			_prevHandPositionLeft = _handTargetLeft.position;
			_prevHandPositionRight = _handTargetRight.position;
			_velocityHandLeft = Vector3.zero;
			_velocityHandRight = Vector3.zero;
			_ragdollRigidbodies[0].isKinematic = !ragdoll;
			for (int i = 0; i < _ragdollGameObjects.Length; i++)
			{
				_ragdollGameObjects[i].SetActive(ragdoll);
			}
			if (ragdoll)
			{
				_ragdollRigidbodies[0].AddForce(force, ForceMode.VelocityChange);
				_ragdollRigidbodies[0].AddTorque(force * 3f, ForceMode.VelocityChange);
			}
		}

		public void Setup(UserAvatarState avatarState, Transform camera, Transform handLeft, Transform handRight, Transform controllerLeft, Transform controllerRight, bool isLocalPlayer)
		{
			_cameraTransform = camera;
			_handTransformLeft = handLeft;
			_handTransformRight = handRight;
			_controllerTransformLeft = controllerLeft;
			_controllerTransformRight = controllerRight;
			_isLocalPlayer = isLocalPlayer;
			_avatarView.SetIsLocalAvatar(isLocalPlayer);
			_avatarView.UpdateAvatar(avatarState);
			SetRagdoll(false);
			foreach (PlayerFingerView fingerView in _fingerViews)
			{
				fingerView.smoothingValues = !isLocalPlayer;
			}
		}

		public void PlayerHit()
		{
			if (_playerHitCoroutine != null)
			{
				StopCoroutine(_playerHitCoroutine);
			}
			_playerHitCoroutine = PlayerHitCoroutine();
			StartCoroutine(_playerHitCoroutine);
		}

		public void UpdateAvatar(UserAvatarState avatarState)
		{
			_avatarView.UpdateAvatar(avatarState);
		}

		public void SetIsLocalPlayer(bool isLocalPlayer)
		{
			_isLocalPlayer = isLocalPlayer;
			_avatarView.SetIsLocalAvatar(isLocalPlayer);
		}

		private IEnumerator PlayerHitCoroutine()
		{
			foreach (Material material in _avatarView.materials)
			{
				material.EnableKeyword(KEYWORD_EMISSION);
				material.SetColor(PROP_EMISSION_COLOR, Color.red);
			}
			yield return new WaitForSeconds(0.1f);
			foreach (Material material in _avatarView.materials)
			{
				material.DisableKeyword(KEYWORD_EMISSION);
				material.SetColor(PROP_EMISSION_COLOR, Color.black);
			}
		}

		private void Awake()
		{
			_hipTipElasticPositionLeft = _hipTipLeft.position;
			_hipTipElasticPositionRight = _hipTipRight.position;
			_hipTipPositionSpineSpaceLeft = _spineBone.InverseTransformPoint(_hipTipLeft.position);
			_hipTipPositionSpineSpaceRight = _spineBone.InverseTransformPoint(_hipTipRight.position);
			_eyeScaleDefault = 1f;
			_handRotationOffsetLeft = Quaternion.Euler(HAND_ROTATION_OFFSET_LEFT);
			_handRotationOffsetRight = Quaternion.Euler(HAND_ROTATION_OFFSET_RIGHT);
		}

		private void Update()
		{
			if (_mode == Mode.Tracking && !_disableTracking)
			{
				UpdateTransforms();
			}
			if (_isTest)
			{
				UpdateVoice(_testVoiceVolume);
			}
			UpdateElasticHip();
		}

		private void FixedUpdate()
		{
			if (_mode == Mode.Ragdoll)
			{
				UpdateRagdoll();
			}
		}

		public void UpdateTransforms()
		{
			if (_cameraTransform == null)
			{
				return;
			}
			transform.position = _cameraTransform.position;
			_cameraTarget.SetPositionAndRotation(_cameraTransform.position, _cameraTransform.rotation);
			Vector3 handPositionLeft = _handTransformLeft.position;
			Vector3 handPositionRight = _handTransformRight.position;
			Quaternion handRotationLeft = _controllerTransformLeft.rotation * _handRotationOffsetLeft;
			Quaternion handRotationRight = _controllerTransformRight.rotation * _handRotationOffsetRight;
			handPositionLeft += _controllerTransformLeft.rotation * HAND_POSITION_OFFSET_LEFT;
			handPositionRight += _controllerTransformRight.rotation * HAND_POSITION_OFFSET_RIGHT;
			_handTargetLeft.SetPositionAndRotation(handPositionLeft, handRotationLeft);
			_handTargetRight.SetPositionAndRotation(handPositionRight, handRotationRight);
		}

		private void UpdateRagdoll()
		{
			_velocityHandLeft = Vector3.Lerp(_velocityHandLeft, Vector3.zero, _armFollowDamping);
			_velocityHandRight = Vector3.Lerp(_velocityHandRight, Vector3.zero, _armFollowDamping);
			_velocityHandLeft += (_ragdollRigidbodies[1].position - _prevHandPositionLeft) * _armFollowIntensity;
			_velocityHandRight += (_ragdollRigidbodies[2].position - _prevHandPositionRight) * _armFollowIntensity;
			_velocityHandLeft += Physics.gravity * Time.fixedDeltaTime * _ragdollGravityIntensity;
			_velocityHandRight += Physics.gravity * Time.fixedDeltaTime * _ragdollGravityIntensity;
			_ragdollRigidbodies[1].position = _prevHandPositionLeft + _velocityHandLeft;
			_ragdollRigidbodies[2].position = _prevHandPositionRight + _velocityHandRight;
			if (Vector3.Distance(_handTargetLeft.position, _cameraTarget.position) > _maxArmLength)
			{
				_ragdollRigidbodies[1].position = _cameraTarget.position + (_handTargetLeft.position - _cameraTarget.position).normalized * _maxArmLength;
				_ragdollRigidbodies[1].velocity = Vector3.zero;
			}
			if (Vector3.Distance(_handTargetRight.position, _cameraTarget.position) > _maxArmLength)
			{
				_ragdollRigidbodies[2].position = _cameraTarget.position + (_handTargetRight.position - _cameraTarget.position).normalized * _maxArmLength;
				_ragdollRigidbodies[2].velocity = Vector3.zero;
			}
			_prevHandPositionLeft = _ragdollRigidbodies[1].position;
			_prevHandPositionRight = _ragdollRigidbodies[2].position;
			_handTargetLeft.SetPositionAndRotation(_ragdollRigidbodies[1].position, _ragdollRigidbodies[1].rotation);
			_handTargetRight.SetPositionAndRotation(_ragdollRigidbodies[2].position, _ragdollRigidbodies[2].rotation);
		}

		private void UpdateElasticHip()
		{
			_hipElasticVelocityLeft = Vector3.Lerp(_hipElasticVelocityLeft, Vector3.zero, _elasticHipDrag);
			_hipElasticVelocityRight = Vector3.Lerp(_hipElasticVelocityRight, Vector3.zero, _elasticHipDrag);
			Vector3 hipTipPositionLeft = _spineBone.TransformPoint(_hipTipPositionSpineSpaceLeft);
			Vector3 hipTipPositionRight = _spineBone.TransformPoint(_hipTipPositionSpineSpaceRight);
			_hipElasticVelocityLeft += (hipTipPositionLeft - _hipTipElasticPositionLeft) * _elasticHipStrength;
			_hipElasticVelocityRight += (hipTipPositionRight - _hipTipElasticPositionRight) * _elasticHipStrength;
			_hipTipElasticPositionLeft += _hipElasticVelocityLeft * Time.deltaTime;
			_hipTipElasticPositionRight += _hipElasticVelocityRight * Time.deltaTime;
			_hipBoneLeft.rotation = Quaternion.LookRotation(_hipTipElasticPositionLeft - _hipBoneLeft.position, Vector3.up) * HIP_ROTATION_OFFSET_LEFT;
			_hipBoneRight.rotation = Quaternion.LookRotation(_hipTipElasticPositionRight - _hipBoneRight.position, Vector3.up) * HIP_ROTATION_OFFSET_RIGHT;
		}

		private void OnDrawGizmos()
		{
			Gizmos.color = Color.red;
			Gizmos.DrawWireSphere(_hipTipElasticPositionLeft, 0.05f);
			Gizmos.DrawWireSphere(_hipTipElasticPositionRight, 0.05f);
			Gizmos.color = new Color(1f, 0.5f, 0f, 1f);
			Gizmos.DrawWireSphere(_handHintLeft.position, 0.05f);
			Gizmos.DrawWireSphere(_handHintRight.position, 0.05f);
		}

		public void SetColor(Color color)
		{
			_avatarView.SetColor(color);
		}

		public void UpdateVoice(float volume)
		{
			if (_isLocalPlayer)
			{
				return;
			}
			volume = Mathf.Clamp01(volume);
			float tremoloStrength = Mathf.Clamp01((volume - 0.5f) * 2f);
			_volumeSmoothVelocity = Mathf.Lerp(_volumeSmoothVelocity, 0f, _volumeSmoothDrag) + (volume - _volumeSmooth) * _volumeSmoothStrengh;
			_volumeSmooth += Time.deltaTime * _volumeSmoothVelocity;
			float tremolo = Mathf.Sin(Time.time * _volumeTremoloSpeed) * _volumeTremoloAmplitude * tremoloStrength;
			float volumeSqr = _volumeSmooth * _volumeSmooth;
			float value = tremolo + (1f - _volumeTremoloAmplitude) * (volumeSqr * volumeSqr * (3f - 2f * volumeSqr));
			SkinnedMeshRenderer headRenderer = _avatarView.headRenderer;
			if (headRenderer != null)
			{
				headRenderer.SetBlendShapeWeight(0, value * 100f);
			}
			if (_avatarView.eyeLeftMaterial != null)
			{
				_avatarView.eyeLeftMaterial.SetFloat(PROP_PLAYER_VOLUME, value);
			}
			if (_avatarView.eyeRightMaterial != null)
			{
				_avatarView.eyeRightMaterial.SetFloat(PROP_PLAYER_VOLUME, value);
			}
		}

		public void SetFingerValues(HandSide handSide, float thumbValue, float indexValue, float middleValue)
		{
			int index = handSide == HandSide.Left ? 0 : 1;
			_fingerViews[index].SetThumbValues(thumbValue);
			_fingerViews[index].SetIndexValues(indexValue);
			_fingerViews[index].SetMiddleValues(middleValue);
		}
	}
}
