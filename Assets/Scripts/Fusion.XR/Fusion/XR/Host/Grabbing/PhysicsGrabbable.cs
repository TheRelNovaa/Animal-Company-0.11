using Fusion.XR.Host.Utils;
using UnityEngine;

namespace Fusion.XR.Host.Grabbing
{
	public class PhysicsGrabbable : Grabbable
	{
		public enum FollowMode
		{
			Velocity = 0,
			PID = 1
		}

		public Rigidbody rb;

		[Range(0f, 1f)]
		[Header("Follow configuration")]
		public float followVelocityAttenuation = 0.5f;

		public float maxVelocity = 10f;

		public FollowMode followMode;

		[Header("PID")]
		public PIDState pid = new PIDState
		{
			pidSettings = new PIDSettings
			{
				proportionalGain = 0.75f,
				integralGain = 0.01f,
				derivativeGain = 0.12f,
				maxIntegrationMagnitude = 10f
			}
		};

		public float commandScale = 1.5f;

		public float maxCommandMagnitude = 100f;

		public bool ignorePidIntegrationWhileColliding = true;

		private bool isCollidingOffline;

		public override Vector3 Velocity => rb.velocity;

		public override Vector3 AngularVelocity => rb.angularVelocity;

		public bool IsGrabbed => currentGrabber != null;

		protected virtual void Awake()
		{
			networkGrabbable = GetComponent<NetworkGrabbable>();
			rb = GetComponent<Rigidbody>();
			rb.isKinematic = false;
		}

		public virtual void Follow(Transform followedTransform, float elapsedTime, bool isColliding)
		{
			if (followMode == FollowMode.Velocity)
			{
				VelocityFollow(followedTransform, elapsedTime);
			}
			else if (followMode == FollowMode.PID)
			{
				PIDFollow(followedTransform, elapsedTime, isColliding);
			}
		}

		public virtual void PIDFollow(Transform followedTransform, float elapsedTime, bool isColliding)
		{
			Vector3 targetPosition = followedTransform.TransformPoint(localPositionOffset);
			Quaternion targetRotation = followedTransform.rotation * localRotationOffset;
			Vector3 error = targetPosition - rb.position;
			bool ignoreIntegration = isColliding && ignorePidIntegrationWhileColliding;
			if (ignoreIntegration)
			{
				pid.errorIntegration = Vector3.zero;
			}
			Vector3 command = pid.UpdateCommand(error, elapsedTime, ignoreIntegration);
			Vector3 impulse = Vector3.ClampMagnitude(command * commandScale, maxCommandMagnitude);
			rb.AddForce(impulse, ForceMode.Impulse);
			rb.angularVelocity = rb.transform.rotation.AngularVelocityChange(targetRotation, elapsedTime);
		}

		public virtual void VelocityFollow(Transform followedTransform, float elapsedTime)
		{
			rb.VelocityFollow(followedTransform, localPositionOffset, localRotationOffset, elapsedTime);
			rb.velocity *= followVelocityAttenuation;
			rb.velocity = Vector3.ClampMagnitude(rb.velocity, maxVelocity);
		}

		private void FixedUpdate()
		{
			if ((networkGrabbable == null || networkGrabbable.Object == null) && IsGrabbed)
			{
				Follow(currentGrabber.transform, Time.fixedDeltaTime, isCollidingOffline);
			}
			isCollidingOffline = false;
		}

		private void OnCollisionStay(Collision collision)
		{
			isCollidingOffline = true;
		}
	}
}
