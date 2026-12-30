using Fusion;
using Fusion.XR.Host.Rig;
using UnityEngine;

namespace Fusion.XR.Host.Grabbing
{
	public class Grabber : MonoBehaviour
	{
		public Grabbable grabbedObject;

		private Collider lastCheckedCollider;

		private Grabbable lastCheckColliderGrabbable;

		private HardwareHand hand;

		private HardwareRig rig;

		public Vector3 ungrabPosition;

		public Quaternion ungrabRotation;

		public Vector3 ungrabVelocity;

		public Vector3 ungrabAngularVelocity;

		public NetworkGrabber networkGrabber;

		public bool resetGrabInfo;

		private GrabInfo _grabInfo;

		public GrabInfo GrabInfo
		{
			get
			{
				if (resetGrabInfo)
				{
					return default;
				}
				if (grabbedObject)
				{
					_grabInfo.grabbedObjectId = grabbedObject.networkGrabbable.Id;
					_grabInfo.localPositionOffset = grabbedObject.localPositionOffset;
					_grabInfo.localRotationOffset = grabbedObject.localRotationOffset;
				}
				else
				{
					_grabInfo.grabbedObjectId = NetworkBehaviourId.None;
					_grabInfo.ungrabPosition = ungrabPosition;
					_grabInfo.ungrabRotation = ungrabRotation;
					_grabInfo.ungrabVelocity = ungrabVelocity;
					_grabInfo.ungrabAngularVelocity = ungrabAngularVelocity;
				}
				return _grabInfo;
			}
		}

		private void Awake()
		{
			hand = GetComponentInParent<HardwareHand>();
			rig = GetComponentInParent<HardwareRig>();
		}

		private void OnTriggerStay(Collider other)
		{
			if (rig && rig.runner && rig.runner.IsResimulation)
			{
				return;
			}
			if (grabbedObject != null)
			{
				return;
			}
			Grabbable grabbable = lastCheckedCollider == other ? lastCheckColliderGrabbable : other.GetComponentInParent<Grabbable>();
			lastCheckedCollider = other;
			lastCheckColliderGrabbable = grabbable;
			if (grabbable != null && grabbable.currentGrabber == null && hand.isGrabbing)
			{
				Grab(grabbable);
			}
		}

		private void Update()
		{
			if (rig && rig.runner && rig.runner.IsResimulation)
			{
				return;
			}
			if (grabbedObject != null && grabbedObject.currentGrabber != this)
			{
				grabbedObject = null;
			}
			if (grabbedObject != null && !hand.isGrabbing)
			{
				Ungrab(grabbedObject);
			}
		}

		public void Grab(Grabbable grabbable)
		{
			Debug.Log("Try to grab object " + grabbable.gameObject.name + " with " + gameObject.name);
			if (grabbable.Grab(this))
			{
				grabbedObject = grabbable;
			}
		}

		public void Ungrab(Grabbable grabbable)
		{
			Debug.Log("Try to ungrab object " + grabbable.gameObject.name + " with " + gameObject.name);
			if (grabbable.networkGrabbable)
			{
				ungrabPosition = grabbedObject.networkGrabbable.transform.position;
				ungrabRotation = grabbedObject.networkGrabbable.transform.rotation;
				ungrabVelocity = grabbedObject.Velocity;
				ungrabAngularVelocity = grabbedObject.AngularVelocity;
			}
			grabbedObject.Ungrab();
			grabbedObject = null;
		}
	}
}
