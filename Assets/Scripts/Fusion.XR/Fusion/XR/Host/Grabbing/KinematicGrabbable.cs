using UnityEngine;

namespace Fusion.XR.Host.Grabbing
{
	public class KinematicGrabbable : Grabbable
	{
		[HideInInspector]
		public float ungrabTime = -1f;

		public bool IsGrabbed => currentGrabber != null;

		public override Vector3 Velocity => Vector3.zero;

		public override Vector3 AngularVelocity => Vector3.zero;

		private void Awake()
		{
			networkGrabbable = GetComponent<NetworkGrabbable>();
		}

		public override void Ungrab()
		{
			base.Ungrab();
			if (networkGrabbable)
			{
				ungrabTime = Time.time;
			}
		}

		public override bool Grab(Grabber newGrabber)
		{
			bool grabbed = base.Grab(newGrabber);
			if (grabbed)
			{
				ungrabTime = -1f;
			}
			return grabbed;
		}

		public void Follow(Transform followingtransform, Transform followedTransform)
		{
			followingtransform.position = followedTransform.TransformPoint(localPositionOffset);
			followingtransform.rotation = followedTransform.rotation * localRotationOffset;
		}

		private void Update()
		{
			if (networkGrabbable != null && networkGrabbable.Object != null)
			{
				return;
			}
			if (IsGrabbed)
			{
				Follow(transform, currentGrabber.transform);
			}
		}

		public void DidGrab()
		{
			ungrabTime = -1f;
		}

		public void DidUngrab()
		{
		}
	}
}
