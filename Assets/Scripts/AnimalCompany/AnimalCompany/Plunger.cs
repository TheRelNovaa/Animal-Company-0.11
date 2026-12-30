using System.Linq;
using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class Plunger : NetworkBehaviour
	{
		[SerializeField]
		private MeshRenderer _renderer;

		[SerializeField]
		private Transform _stickingPoint;

		[SerializeField]
		private Transform _stretchTransform;

		[SerializeField]
		private RandomSFX _stickSFX;

		[SerializeField]
		private RandomSFX _unstickSFX;

		private GrabbableItem _grabbable;

		private StickyItem _stickyItem;

		private Vector3 _grabbedPositionOffset;

		private Vector3 _stretchVelocity;

		private Transform _grabbedHandTransform;

		private readonly int _pullPositionAttr = Shader.PropertyToID("_PullPosition");

		private readonly int _stretchMtxAttr = Shader.PropertyToID("_StretchMtx");

		private const float STRETCH_STIFFNESS = 200f;

		private const float STRETCH_DAMPENING = 8f;

		private const float STICK_ON_COLLSION_MIN_SPEED = 3f;

		private const float STICK_ON_GROUND_COLLISION_SPEED = 15f;

		private const float STICK_ON_PUSH_DISTATNCE = 0.05f;

		private const float STICK_ON_PUSH_DISTATNCE_SQR = 0.0025000002f;

		private const float BREAK_SUCTION_DISTANCE = 0.2f;

		private const float BREAK_SUCTION_DISTANCE_SQR = 0.040000003f;

		private bool _hasStuckAnchor;

		private float _lastChangeTime;

		[Networked]
		[OnChangedRender("HandleIsSuctionedChanged")]
		public bool isSuctioned { get; set; }

		private LayerMask suctionToLayers => LayerManager.environmentInteractive | LayerManager.environmentLayer | LayerManager.monsterLayer;

		private void Awake()
		{
			_grabbable = GetComponent<GrabbableItem>();
			_stickyItem = GetComponent<StickyItem>();
			_renderer.material.SetMatrix(_stretchMtxAttr, Matrix4x4.identity);
			_grabbable.onStuckAnchorChanged += HandleStuckAnchorChanged;
			_grabbable.onGrabbedChanged += HandleGrabbedChanged;
		}

		private void OnDestroy()
		{
			_grabbable.onStuckAnchorChanged -= HandleStuckAnchorChanged;
			_grabbable.onGrabbedChanged -= HandleGrabbedChanged;
		}

		[ContextMenu("Init Matrix")]
		private void InitMtx()
		{
			_renderer.sharedMaterial.SetMatrix(_stretchMtxAttr, Matrix4x4.identity);
		}

		private void HandleIsSuctionedChanged()
		{
			UpdateStretchySuction();
			if (HasStateAuthority)
			{
				if (!isSuctioned)
				{
					if (_stickyItem.isStuck)
					{
						_stickyItem.Unstick();
					}
				}
				else if (!_stickyItem.isStuck)
				{
					CheckAndStick(0.15f);
				}
			}
			_lastChangeTime = Time.time;
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
		}

		private void LateUpdate()
		{
			if (_grabbedHandTransform != null || Time.time - _lastChangeTime < 3f)
			{
				if (Runner != null && Runner.Exists(Object))
				{
					UpdateStretchySuction();
				}
			}
			if (!isSuctioned && _grabbedHandTransform != null && _grabbable.isCollidingEnvironment)
			{
				Vector3 push = _grabbedHandTransform.position - transform.position;
				if (push.sqrMagnitude > STICK_ON_PUSH_DISTATNCE_SQR && HasStateAuthority && Vector3.Dot(push.normalized, _stickingPoint.forward) > 0.5f)
				{
					CheckAndStick(0.025f);
				}
			}
		}

		private void UpdateStretchySuction()
		{
			Vector3 targetPosition = isSuctioned ? Vector3.forward * -0.07f : Vector3.zero;
			if (isSuctioned && _grabbedHandTransform != null)
			{
				Vector3 position = _renderer.worldToLocalMatrix.MultiplyPoint(transform.position);
				Vector3 handPosition = _renderer.worldToLocalMatrix.MultiplyPoint(_grabbedHandTransform.position);
				handPosition.z = Mathf.Max(handPosition.z, 0f);
				Quaternion rotation = Quaternion.FromToRotation(position.normalized, handPosition.normalized);
				_stretchTransform.localRotation = rotation;
				targetPosition += handPosition - Vector3.ClampMagnitude(rotation * position, handPosition.magnitude);
				targetPosition.z = Mathf.Max(targetPosition.z, -0.07f);
				if (HasStateAuthority)
				{
					float distanceSqr = targetPosition.sqrMagnitude;
					if (distanceSqr > BREAK_SUCTION_DISTANCE_SQR)
					{
						isSuctioned = false;
						HandleIsSuctionedChanged();
					}
					float strength = distanceSqr / BREAK_SUCTION_DISTANCE_SQR;
					if (Mathf.Clamp01((strength - 0.2f) / 0.8f) > 0.01f && _grabbable.itemAnchor != null && _grabbable.itemAnchor.isHand)
					{
						XRInputManager.SendHapticImpulse(_grabbable.itemAnchor.location, strength, Time.deltaTime * 2f);
					}
				}
			}
			else
			{
				_stretchTransform.localRotation = Quaternion.identity;
			}
			_stretchVelocity += ((targetPosition - _stretchTransform.localPosition) * STRETCH_STIFFNESS + _stretchVelocity * -STRETCH_DAMPENING) * Time.deltaTime;
			Vector3 localPosition = _stretchTransform.localPosition + _stretchVelocity * Time.deltaTime;
			localPosition.z = Mathf.Max(localPosition.z, -0.07f);
			_stretchTransform.localPosition = localPosition;
			Matrix4x4 stretchMtx = _renderer.worldToLocalMatrix * _stretchTransform.localToWorldMatrix;
			_renderer.material.SetMatrix(_stretchMtxAttr, stretchMtx);
		}

		private void CheckAndStick(float maxDistance)
		{
			if (_grabbable.itemAnchor != null && !_grabbable.itemAnchor.isHand)
			{
				return;
			}
			if (!Physics.Raycast(_stickingPoint.position, _stickingPoint.forward, out RaycastHit hit, maxDistance, suctionToLayers, QueryTriggerInteraction.Ignore))
			{
				return;
			}
			Quaternion rotation = Quaternion.LookRotation(-hit.normal, _stickingPoint.up);
			NetworkTRSP parent = hit.collider.GetComponentInParent<NetworkTRSP>();
			_stickyItem.Stick(hit.point + hit.normal * 0.001f, rotation, parent != null ? parent.transform : null);
			if (!isSuctioned)
			{
				isSuctioned = true;
				HandleIsSuctionedChanged();
			}
		}

		private void CheckCollision(Collision collision)
		{
			if ((suctionToLayers & (1 << collision.gameObject.layer)) == 0 || !HasStateAuthority || _stickyItem.isStuck)
			{
				return;
			}
			float minSpeed = Vector3.Dot(_stickingPoint.forward, Vector3.down) > 0.7f ? STICK_ON_GROUND_COLLISION_SPEED : STICK_ON_COLLSION_MIN_SPEED;
			if (isSuctioned || -Vector3.Dot(collision.relativeVelocity, _stickingPoint.forward) > minSpeed)
			{
				CheckAndStick(0.15f);
			}
		}

		private void OnCollisionEnter(Collision collision)
		{
			CheckCollision(collision);
		}

		private void HandleStuckAnchorChanged(Transform stuckAnchor)
		{
			if (stuckAnchor == null)
			{
				if (_hasStuckAnchor)
				{
					SFXManager.PlaySFX(_unstickSFX, _stickingPoint.position, 1f);
				}
			}
			else if (!_hasStuckAnchor)
			{
				SFXManager.PlaySFX(_stickSFX, _stickingPoint.position, 1f);
				if (HasStateAuthority && _grabbable.itemAnchor != null && _grabbable.itemAnchor.isHand)
				{
					XRInputManager.SendHapticImpulse(_grabbable.itemAnchor.location, 1f, 0.1f);
				}
			}
			_hasStuckAnchor = stuckAnchor != null;
			_lastChangeTime = Time.time;
		}

		private void HandleGrabbedChanged()
		{
			HandleIsGrabbedAndAnchoredChanged();
		}

		private void HandleIsGrabbedAndAnchoredChanged()
		{
			_grabbedHandTransform = _grabbable.followTransform;
			_lastChangeTime = Time.time;
		}

	}
}
