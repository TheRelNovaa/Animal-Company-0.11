using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany
{
	public class ArmTargetAnimator : MonoBehaviour
	{
		private const float ARM_SPEED = 7f;

		[SerializeField]
		private Transform _armTipTransform;

		[SerializeField]
		[Tooltip("Parent of tip transform, to calculate original position in world space")]
		private Transform _armTipParentTransform;

		[SerializeField]
		private float _maxArmLength = 0.75f;

		[Tooltip("To original position when the target is out of this distance")]
		[SerializeField]
		private float _interestDistance = 1f;

		[SerializeField]
		private SphereCollider _sphereCollider;

		[Header("SFX")]
		[SerializeField]
		private RandomSFX _defaultFootstepSFX;

		private List<RaycastHit> _contactPoints = new List<RaycastHit>(8);

		private Vector3 _originalPositionOS;

		private Vector3 _targetPosition;

		private Vector3 _stepPositionPrev;

		private Vector3 centerPosition => transform.position;

		private void Awake()
		{
			_originalPositionOS = _armTipTransform.localPosition;
		}

		private void Update()
		{
			MobDetectionUtil.GetContactPoints(ref _contactPoints, _sphereCollider, transform.position, transform.rotation, 0.1f, LayerManager.environmentLayer);
			RaycastHit hit = default(RaycastHit);
			int contactCount = _contactPoints.Count;
			if (contactCount > 0)
			{
				hit = _contactPoints.OrderBy(contact => contact.distance).First();
				_targetPosition = hit.point;
			}
			else
			{
				_targetPosition = _armTipParentTransform.TransformPoint(_originalPositionOS);
			}
			Vector3 position = _armTipTransform.position;
			position += (_targetPosition - position) * Time.deltaTime * ARM_SPEED;
			Vector3 direction = position - centerPosition;
			float length = direction.magnitude;
			if (length > _maxArmLength)
			{
				position = centerPosition + direction / length * _maxArmLength;
			}
			if (_contactPoints.Count > 0 && (centerPosition - _targetPosition).magnitude < length)
			{
				position = _targetPosition;
			}
			if (contactCount > 0 && (position - _targetPosition).sqrMagnitude < 0.04f && (_stepPositionPrev - _targetPosition).sqrMagnitude > 0.25f)
			{
				_stepPositionPrev = _targetPosition;
				RandomSFX footstepSFX = _defaultFootstepSFX;
				if (hit.collider.TryGetComponent(out SurfaceComponent surface) && surface.surfaceDefinition != null && surface.surfaceDefinition.footstepSFX != null)
				{
					footstepSFX = surface.surfaceDefinition.footstepSFX;
				}
				footstepSFX.Play(_targetPosition, 0.4f, SFXPlayMode.LocalOnly);
			}
			_armTipTransform.position = position;
		}

		private void OnDrawGizmos()
		{
			Gizmos.color = Color.cyan;
			Gizmos.DrawWireSphere(transform.position, _maxArmLength);
			Gizmos.DrawSphere(_targetPosition, 0.05f);
		}
	}
}
