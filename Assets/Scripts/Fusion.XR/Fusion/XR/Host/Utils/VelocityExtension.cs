using UnityEngine;

namespace Fusion.XR.Host.Utils
{
	public static class VelocityExtension
	{
		public static Vector3 AngularVelocityChange(this Quaternion previousRotation, Quaternion newRotation, float elapsedTime)
		{
			Quaternion change = newRotation * Quaternion.Inverse(previousRotation);
			change.ToAngleAxis(out float angle, out Vector3 axis);
			if (angle > 180f)
			{
				angle -= 360f;
			}
			if (Mathf.Abs(angle) <= Mathf.Epsilon)
			{
				return Vector3.zero;
			}
			Vector3 angularVelocity = axis * angle * Mathf.Deg2Rad / elapsedTime;
			return float.IsNaN(angularVelocity.x) ? Vector3.zero : angularVelocity;
		}

		public static Quaternion RotationFromAngularVelocity(this Transform transform, Vector3 angularVelocity, float time)
		{
			float angle = angularVelocity.magnitude * time * Mathf.Rad2Deg;
			return Quaternion.AngleAxis(angle, transform.InverseTransformVector(angularVelocity.normalized));
		}

		public static void VelocityFollow(this Rigidbody followerRb, Transform target, Vector3 positionOffset, Quaternion rotationOffset, float elapsedTime)
		{
			followerRb.VelocityFollow(target.TransformPoint(positionOffset), target.rotation * rotationOffset, elapsedTime);
		}

		public static void VelocityFollow(this Rigidbody followerRb, Vector3 targetPosition, Quaternion targetRotation, float elapsedTime)
		{
			followerRb.velocity = (targetPosition - followerRb.transform.position) / elapsedTime;
			followerRb.angularVelocity = followerRb.transform.rotation.AngularVelocityChange(targetRotation, elapsedTime);
		}
	}
}
