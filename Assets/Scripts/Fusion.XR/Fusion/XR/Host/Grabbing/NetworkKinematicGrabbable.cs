using UnityEngine;

namespace Fusion.XR.Host.Grabbing
{
	[DefaultExecutionOrder(130)]
	[RequireComponent(typeof(KinematicGrabbable))]
	public class NetworkKinematicGrabbable : NetworkGrabbable
	{
		public new const int EXECUTION_ORDER = 130;

		private float ungrabResyncDuration = 2f;

		private KinematicGrabbable grabbable;

		private void Awake()
		{
			grabbable = GetComponent<KinematicGrabbable>();
		}

		public override void Ungrab(NetworkGrabber grabber, GrabInfo newGrabInfo)
		{
			if (CurrentGrabber != grabber)
			{
				return;
			}
			NetworkGrabber lastGrabber = CurrentGrabber;
			CurrentGrabber = null;
			grabbable.transform.position = newGrabInfo.ungrabPosition;
			grabbable.transform.rotation = newGrabInfo.ungrabRotation;
			DidUngrab(lastGrabber);
		}

		public override void Grab(NetworkGrabber newGrabber, GrabInfo newGrabInfo)
		{
			grabbable.localPositionOffset = newGrabInfo.localPositionOffset;
			grabbable.localRotationOffset = newGrabInfo.localRotationOffset;
			grabbable.DidGrab();
			CurrentGrabber = newGrabber;
			DidGrab();
		}

		public override void FixedUpdateNetwork()
		{
			if (Object.HasStateAuthority && IsGrabbed)
			{
				grabbable.Follow(transform, CurrentGrabber.transform);
			}
		}

		public override void Render()
		{
			if (Object.InputAuthority != Runner.LocalPlayer)
			{
				grabbable.isGrabbed = IsGrabbed;
			}
			if (IsGrabbed)
			{
				grabbable.Follow(transform, CurrentGrabber.transform);
				return;
			}
			if (grabbable.ungrabTime == -1f)
			{
				return;
			}
			if (Time.time - grabbable.ungrabTime < ungrabResyncDuration)
			{
				// keep the locally released pose until the network state caught up
				transform.position = grabbable.ungrabPosition;
				transform.rotation = grabbable.ungrabRotation;
			}
			else
			{
				grabbable.ungrabTime = -1f;
			}
		}
	}
}
