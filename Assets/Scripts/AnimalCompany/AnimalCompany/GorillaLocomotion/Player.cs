using System.Linq;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany.GorillaLocomotion
{
	public class Player : MonoBehaviour
	{
		public struct ItemContactPoint
		{
			public Vector3 position;

			public Vector3 prevPosition;
		}

		private static Player _instance;

		public PlayerController playerController;

		public SphereCollider headCollider;

		public CapsuleCollider bodyCollider;

		public Transform leftHandFollower;

		public Transform rightHandFollower;

		public Transform rightHandTransform;

		public Transform leftHandTransform;

		public Transform rightHandItemTransform;

		public Transform leftHandItemTransform;

		private Vector3 lastLeftHandPosition;

		private Vector3 lastRightHandPosition;

		private Vector3 lastHeadPosition;

		private Rigidbody playerRigidBody;

		public int velocityHistorySize;

		public float maxArmLength = 1.5f;

		public float unStickDistance = 1f;

		public float velocityLimit;

		public float maxJumpSpeed;

		public float jumpMultiplier;

		public float minimumRaycastDistance = 0.05f;

		public float defaultSlideFactor = 0.03f;

		public float defaultPrecision = 0.995f;

		private Vector3[] velocityHistory;

		private int velocityIndex;

		private Vector3 currentVelocity;

		private Vector3 denormalizedVelocityAverage;

		private bool jumpHandIsLeft;

		private Vector3 lastPosition;

		public Vector3 rightHandOffset;

		public Vector3 leftHandOffset;

		public LayerMask locomotionEnabledLayers;

		public bool wasLeftHandTouching;

		public bool wasRightHandTouching;

		public bool disableMovement;

		private bool _disableHandCollisions;

		public AudioSource windAudioSource;

		[Tooltip("The inverse lerp range of speed to wind sound. X = speed with wind volume at 0, Y = speed with wind volume at 1")]
		public Vector2 windSpeedRange;

		private RaycastHit hitInfoLeftHand;

		private RaycastHit hitInfoRightHand;

		private RaycastHit hitInfoItem;

		public Action<RaycastHit, Vector3> onHandCollidingLeft;

		public Action<RaycastHit, Vector3> onHandCollidingRight;

		private Vector3 _externalForceVelocity;

		private List<ItemContactPoint> _itemContacts = new List<ItemContactPoint>();

		private float _itemMass;

		private Vector3 _grabOffset = Vector3.zero;

		private int _numGrabOffset;

		private bool _wasGrabbing;

		private const float DEFAULT_MAX_SPEED = 8f;

		public const float AFFECT_MOVEMENT_MASS_THRESHOLD = 20f;

		public const float AFFECT_MOVEMENT_MASS_FACTOR = 10f;

		public static Player Instance => _instance;

		private void Awake()
		{
			if (_instance != null && _instance != this)
			{
				Destroy(gameObject);
			}
			else
			{
				_instance = this;
			}
			InitializeValues();
		}

		public void InitializeValues()
		{
			playerRigidBody = GetComponent<Rigidbody>();
			velocityHistory = new Vector3[velocityHistorySize];
			lastLeftHandPosition = leftHandFollower.transform.position;
			lastRightHandPosition = rightHandFollower.transform.position;
			lastHeadPosition = headCollider.transform.position;
			velocityIndex = 0;
			lastPosition = transform.position;
		}

		private Vector3 CurrentLeftHandPosition()
		{
			if ((PositionWithOffset(leftHandTransform, leftHandOffset) - headCollider.transform.position).magnitude < maxArmLength)
			{
				return PositionWithOffset(leftHandTransform, leftHandOffset);
			}
			return headCollider.transform.position + (PositionWithOffset(leftHandTransform, leftHandOffset) - headCollider.transform.position).normalized * maxArmLength;
		}

		private Vector3 CurrentRightHandPosition()
		{
			if ((PositionWithOffset(rightHandTransform, rightHandOffset) - headCollider.transform.position).magnitude < maxArmLength)
			{
				return PositionWithOffset(rightHandTransform, rightHandOffset);
			}
			return headCollider.transform.position + (PositionWithOffset(rightHandTransform, rightHandOffset) - headCollider.transform.position).normalized * maxArmLength;
		}

		private Vector3 PositionWithOffset(Transform transformToModify, Vector3 offsetVector)
		{
			return transformToModify.position + transformToModify.rotation * offsetVector;
		}

		public void AddExternalForceVelocity(Vector3 velocity)
		{
			_externalForceVelocity += velocity;
		}

		public void AddItemContactPoint(Vector3 position, Vector3 prevPosition)
		{
			_itemContacts.Add(new ItemContactPoint { position = position, prevPosition = prevPosition });
		}

		public void SetItemWeight(float weight)
		{
			_itemMass = weight;
		}

		public void AddGrabPositionOffset(Vector3 grabOffset)
		{
			_grabOffset += grabOffset;
			_numGrabOffset++;
		}

		private void Update()
		{
			DoUpdate(Time.deltaTime);
			float windVolume = Mathf.InverseLerp(windSpeedRange.x, windSpeedRange.y, playerRigidBody.velocity.magnitude);
			windAudioSource.volume = Mathf.Lerp(windAudioSource.volume, windVolume, Time.deltaTime * 7f);
		}

		private static float ClampMaxSpeed(float baseMaxSpeed, float mass, float massThreshold, float massFactor)
		{
			if (mass > massThreshold)
			{
				baseMaxSpeed /= (mass - massThreshold) / massFactor + 1f;
			}
			return baseMaxSpeed;
		}

		public static bool CalculateClampedVelocity(ref Vector3 velocity, float mass, float baseMaxSpeed, float massThreshold, float massFactor)
		{
			float maxSpeed = ClampMaxSpeed(baseMaxSpeed, mass, massThreshold, massFactor);
			if (velocity.sqrMagnitude > maxSpeed * maxSpeed)
			{
				velocity = velocity.normalized * maxSpeed;
				return true;
			}
			return false;
		}

		public static bool CalculateClampedMovement(ref Vector3 movement, float mass, float dt)
		{
			float maxDistance = ClampMaxSpeed(DEFAULT_MAX_SPEED, mass, AFFECT_MOVEMENT_MASS_THRESHOLD, AFFECT_MOVEMENT_MASS_FACTOR) * dt;
			if (movement.sqrMagnitude > maxDistance * maxDistance)
			{
				movement = movement.normalized * maxDistance;
				return true;
			}
			return false;
		}

		private void DoUpdate(float dt)
		{
			bool leftHandColliding = false;
			bool rightHandColliding = false;
			bool itemColliding = false;
			Vector3 finalPosition;
			RaycastHit hitInfo;
			Vector3 rigidBodyMovement = Vector3.zero;
			Vector3 firstIterationLeftHand = Vector3.zero;
			Vector3 firstIterationRightHand = Vector3.zero;
			bodyCollider.transform.eulerAngles = new Vector3(0f, headCollider.transform.eulerAngles.y, 0f);

			// left hand
			Vector3 currentHandPosition = CurrentLeftHandPosition();
			if (!_disableHandCollisions)
			{
				Vector3 distanceTraveled = currentHandPosition - lastLeftHandPosition + Vector3.down * 2f * 9.8f * dt * dt;
				if (IterativeCollisionSphereCast(lastLeftHandPosition, minimumRaycastDistance, distanceTraveled, defaultPrecision, out finalPosition, true, out hitInfoLeftHand))
				{
					if (wasLeftHandTouching)
					{
						firstIterationLeftHand = lastLeftHandPosition - currentHandPosition;
					}
					else
					{
						onHandCollidingLeft?.Invoke(hitInfoLeftHand, currentHandPosition - lastLeftHandPosition);
						firstIterationLeftHand = finalPosition - currentHandPosition;
					}
					playerRigidBody.velocity = Vector3.zero;
					leftHandColliding = true;
				}
			}

			// right hand
			currentHandPosition = CurrentRightHandPosition();
			if (!_disableHandCollisions)
			{
				Vector3 distanceTraveled = currentHandPosition - lastRightHandPosition + Vector3.down * 2f * 9.8f * dt * dt;
				if (IterativeCollisionSphereCast(lastRightHandPosition, minimumRaycastDistance, distanceTraveled, defaultPrecision, out finalPosition, true, out hitInfoRightHand))
				{
					if (wasRightHandTouching)
					{
						firstIterationRightHand = lastRightHandPosition - currentHandPosition;
					}
					else
					{
						onHandCollidingRight?.Invoke(hitInfoRightHand, currentHandPosition - lastRightHandPosition);
						firstIterationRightHand = finalPosition - currentHandPosition;
					}
					playerRigidBody.velocity = Vector3.zero;
					rightHandColliding = true;
				}
			}

			// weighted average of everything that pushes the body
			float totalWeight = 0f;
			if (leftHandColliding || wasLeftHandTouching)
			{
				rigidBodyMovement += firstIterationLeftHand * 5f;
				totalWeight += 5f;
			}
			if (rightHandColliding || wasRightHandTouching)
			{
				rigidBodyMovement += firstIterationRightHand * 5f;
				totalWeight += 5f;
			}
			bool isGrabbing = _grabOffset != Vector3.zero && _numGrabOffset > 0;
			if (_itemContacts.Count > 0)
			{
				Vector3 itemMovement = Vector3.zero;
				int itemCollisionCount = 0;
				foreach (ItemContactPoint contact in _itemContacts)
				{
					if (_disableHandCollisions)
					{
						continue;
					}
					Vector3 distanceTraveled = contact.position - contact.prevPosition + Vector3.down * 2f * 9.8f * dt * dt;
					if (IterativeCollisionSphereCast(contact.prevPosition, minimumRaycastDistance, distanceTraveled, defaultPrecision, out finalPosition, true, out hitInfoItem))
					{
						itemCollisionCount++;
						itemMovement += contact.prevPosition - contact.position;
					}
				}
				if (itemCollisionCount > 0)
				{
					playerRigidBody.velocity = Vector3.zero;
					totalWeight += 1f;
					rigidBodyMovement += itemMovement / itemCollisionCount;
					itemColliding = true;
				}
				_itemContacts.Clear();
			}
			if (isGrabbing)
			{
				rigidBodyMovement += _grabOffset / _numGrabOffset;
				playerRigidBody.velocity = Vector3.zero;
				totalWeight += 1f;
				_grabOffset = Vector3.zero;
				_numGrabOffset = 0;
			}
			if (totalWeight > 1f)
			{
				rigidBodyMovement /= totalWeight;
			}
			if (rigidBodyMovement != Vector3.zero)
			{
				CalculateClampedMovement(ref rigidBodyMovement, _itemMass, dt);
			}

			// check valid head movement
			if (IterativeCollisionSphereCast(lastHeadPosition, headCollider.radius, headCollider.transform.position + rigidBodyMovement - lastHeadPosition, defaultPrecision, out finalPosition, false, out hitInfo))
			{
				rigidBodyMovement = finalPosition - lastHeadPosition;
				if (Physics.Raycast(lastHeadPosition, headCollider.transform.position - lastHeadPosition + rigidBodyMovement, out hitInfo, (headCollider.transform.position - lastHeadPosition + rigidBodyMovement).magnitude + headCollider.radius * defaultPrecision * 0.999f, locomotionEnabledLayers.value))
				{
					rigidBodyMovement = lastHeadPosition - headCollider.transform.position;
				}
			}
			if (rigidBodyMovement != Vector3.zero)
			{
				playerRigidBody.MovePosition(rigidBodyMovement + transform.position);
				transform.position = playerRigidBody.position;
			}
			lastHeadPosition = headCollider.transform.position;

			// final hand positions
			Vector3 handMovement = CurrentLeftHandPosition() - lastLeftHandPosition;
			if (IterativeCollisionSphereCast(lastLeftHandPosition, minimumRaycastDistance, handMovement, defaultPrecision, out finalPosition, !((leftHandColliding || wasLeftHandTouching) && (rightHandColliding || wasRightHandTouching)), out hitInfoLeftHand))
			{
				lastLeftHandPosition = finalPosition;
				leftHandColliding = true;
			}
			else
			{
				lastLeftHandPosition = CurrentLeftHandPosition();
			}
			handMovement = CurrentRightHandPosition() - lastRightHandPosition;
			if (IterativeCollisionSphereCast(lastRightHandPosition, minimumRaycastDistance, handMovement, defaultPrecision, out finalPosition, !((leftHandColliding || wasLeftHandTouching) && (rightHandColliding || wasRightHandTouching)), out hitInfoRightHand))
			{
				lastRightHandPosition = finalPosition;
				rightHandColliding = true;
			}
			else
			{
				lastRightHandPosition = CurrentRightHandPosition();
			}
			StoreVelocities(dt);

			if ((itemColliding || leftHandColliding || rightHandColliding || _wasGrabbing) && !disableMovement)
			{
				if (denormalizedVelocityAverage.magnitude > velocityLimit)
				{
					if (denormalizedVelocityAverage.magnitude * jumpMultiplier > maxJumpSpeed)
					{
						playerRigidBody.velocity = denormalizedVelocityAverage.normalized * maxJumpSpeed;
					}
					else
					{
						playerRigidBody.velocity = jumpMultiplier * denormalizedVelocityAverage;
					}
				}
			}
			if (_externalForceVelocity != Vector3.zero)
			{
				playerRigidBody.velocity += _externalForceVelocity;
				_externalForceVelocity = Vector3.zero;
			}

			// unstick hands that are too far from where they should be
			if (leftHandColliding && (CurrentLeftHandPosition() - lastLeftHandPosition).magnitude > unStickDistance && !Physics.SphereCast(headCollider.transform.position, minimumRaycastDistance * defaultPrecision, CurrentLeftHandPosition() - headCollider.transform.position, out hitInfo, (CurrentLeftHandPosition() - headCollider.transform.position).magnitude - minimumRaycastDistance, locomotionEnabledLayers.value))
			{
				lastLeftHandPosition = CurrentLeftHandPosition();
				leftHandColliding = false;
			}
			if (rightHandColliding && (CurrentRightHandPosition() - lastRightHandPosition).magnitude > unStickDistance && !Physics.SphereCast(headCollider.transform.position, minimumRaycastDistance * defaultPrecision, CurrentRightHandPosition() - headCollider.transform.position, out hitInfo, (CurrentRightHandPosition() - headCollider.transform.position).magnitude - minimumRaycastDistance, locomotionEnabledLayers.value))
			{
				lastRightHandPosition = CurrentRightHandPosition();
				rightHandColliding = false;
			}
			leftHandFollower.position = lastLeftHandPosition;
			rightHandFollower.position = lastRightHandPosition;
			wasLeftHandTouching = leftHandColliding;
			wasRightHandTouching = rightHandColliding;
			_wasGrabbing = isGrabbing;
		}

		public void SetActiveHandCollisions(bool enabled)
		{
			_disableHandCollisions = !enabled;
			lastLeftHandPosition = CurrentLeftHandPosition();
			lastRightHandPosition = CurrentRightHandPosition();
			leftHandFollower.position = lastLeftHandPosition;
			rightHandFollower.position = lastRightHandPosition;
			wasLeftHandTouching = false;
			wasRightHandTouching = false;
		}

		private bool IterativeCollisionSphereCast(Vector3 startPosition, float sphereRadius, Vector3 movementVector, float precision, out Vector3 endPosition, bool singleHand, out RaycastHit hitInfo)
		{
			if (CollisionsSphereCast(startPosition, sphereRadius * precision, movementVector, precision, out endPosition, out hitInfo))
			{
				Vector3 firstPosition = endPosition;
				SurfaceComponent surface = hitInfo.collider.GetComponent<SurfaceComponent>();
				SurfaceDefinition surfaceDefinition = (object)surface == null ? null : surface.surfaceDefinition;
				float slipPercentage = surfaceDefinition != null ? 1f - surfaceDefinition.friction : (!singleHand ? defaultSlideFactor : 0.001f);
				Vector3 slideMovement = Vector3.ProjectOnPlane(startPosition + movementVector - firstPosition, hitInfo.normal) * slipPercentage;
				if (CollisionsSphereCast(endPosition, sphereRadius, slideMovement, precision * precision, out endPosition, out hitInfo))
				{
					return true;
				}
				if (CollisionsSphereCast(slideMovement + firstPosition, sphereRadius, startPosition + movementVector - (slideMovement + firstPosition), precision * precision * precision, out endPosition, out hitInfo))
				{
					return true;
				}
				endPosition = firstPosition;
				return true;
			}
			if (CollisionsSphereCast(startPosition, sphereRadius * precision * 0.66f, movementVector.normalized * (movementVector.magnitude + sphereRadius * precision * 0.34f), precision * 0.66f, out endPosition, out hitInfo))
			{
				endPosition = startPosition;
				return true;
			}
			endPosition = Vector3.zero;
			return false;
		}

		private bool CollisionsSphereCast(Vector3 startPosition, float sphereRadius, Vector3 movementVector, float precision, out Vector3 finalPosition, out RaycastHit hitInfo)
		{
			if (Physics.SphereCast(startPosition, sphereRadius * precision, movementVector, out hitInfo, movementVector.magnitude + sphereRadius * (1f - precision), locomotionEnabledLayers.value))
			{
				finalPosition = hitInfo.point + hitInfo.normal * sphereRadius;
				if (Physics.SphereCast(startPosition, sphereRadius * precision * precision, finalPosition - startPosition, out RaycastHit innerHit, (finalPosition - startPosition).magnitude + sphereRadius * (1f - precision * precision), locomotionEnabledLayers.value))
				{
					finalPosition = startPosition + (finalPosition - startPosition).normalized * Mathf.Max(0f, hitInfo.distance - sphereRadius * (1f - precision * precision));
					hitInfo = innerHit;
				}
				else if (Physics.Raycast(startPosition, finalPosition - startPosition, out innerHit, (finalPosition - startPosition).magnitude + sphereRadius * precision * precision * 0.999f, locomotionEnabledLayers.value))
				{
					finalPosition = startPosition;
					hitInfo = innerHit;
				}
				return true;
			}
			if (Physics.Raycast(startPosition, movementVector, out hitInfo, movementVector.magnitude + sphereRadius * precision * 0.999f, locomotionEnabledLayers.value))
			{
				finalPosition = startPosition;
				return true;
			}
			finalPosition = Vector3.zero;
			return false;
		}

		public bool IsHandTouching(bool forLeftHand)
		{
			return forLeftHand ? wasLeftHandTouching : wasRightHandTouching;
		}

		public void Turn(float degrees)
		{
			transform.RotateAround(headCollider.transform.position, transform.up, degrees);
			playerRigidBody.position = transform.position;
			playerRigidBody.rotation = transform.rotation;
			denormalizedVelocityAverage = Quaternion.Euler(0f, degrees, 0f) * denormalizedVelocityAverage;
			for (int i = 0; i < velocityHistory.Length; i++)
			{
				velocityHistory[i] = Quaternion.Euler(0f, degrees, 0f) * velocityHistory[i];
			}
		}

		public void Reposition(Vector3 targetPosition)
		{
			transform.position = targetPosition;
			leftHandTransform.position = targetPosition;
			rightHandTransform.position = targetPosition;
			leftHandFollower.position = targetPosition;
			rightHandFollower.position = targetPosition;
			lastLeftHandPosition = targetPosition;
			lastRightHandPosition = targetPosition;
			lastHeadPosition = targetPosition;
			lastPosition = targetPosition;
			wasLeftHandTouching = false;
			velocityHistory = new Vector3[velocityHistorySize];
			velocityIndex = 0;
			currentVelocity = Vector3.zero;
			denormalizedVelocityAverage = Vector3.zero;
			playerRigidBody.velocity = Vector3.zero;
			playerRigidBody.position = targetPosition;
		}

		public void Rotate(Vector3 targetForward)
		{
			float angle = Vector3.SignedAngle(headCollider.transform.forward.Flatten().normalized, targetForward.Flatten().normalized, Vector3.up);
			transform.RotateAround(headCollider.transform.position, Vector3.up, angle);
			playerRigidBody.rotation = transform.rotation;
		}

		public void Reposition(Vector3 targetPosition, Vector3 targetDirection)
		{
			Rotate(targetDirection);
			Reposition(targetPosition);
		}

		private void StoreVelocities(float dt)
		{
			velocityIndex = (velocityIndex + 1) % velocityHistorySize;
			Vector3 oldestVelocity = velocityHistory[velocityIndex];
			currentVelocity = (transform.position - lastPosition) / dt;
			denormalizedVelocityAverage += (currentVelocity - oldestVelocity) / velocityHistorySize;
			velocityHistory[velocityIndex] = currentVelocity;
			lastPosition = transform.position;
		}
	}
}
