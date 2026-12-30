using Fusion;
using Fusion.XR.Host.Rig;
using UnityEngine;

namespace Fusion.XR.Host.Grabbing
{
	[RequireComponent(typeof(NetworkHand))]
	[DefaultExecutionOrder(120)]
	public class NetworkGrabber : NetworkBehaviour
	{
		public enum GrabbingKind
		{
			KinematicOnly = 0,
			PhysicsAndKinematic = 1
		}

		public const int EXECUTION_ORDER = 120;

		public GrabbingKind supportedgrabbingKind = GrabbingKind.PhysicsAndKinematic;

		private NetworkGrabbable grabbedObject;

		public NetworkTransform networkTransform;

		public NetworkHand hand;

		private ChangeDetector changeDetector;

		[Networked]
		public GrabInfo GrabInfo { get; set; }

		private void Awake()
		{
			networkTransform = GetComponent<NetworkTransform>();
			hand = GetComponentInParent<NetworkHand>();
		}

		public override void Spawned()
		{
			base.Spawned();
			if (hand.IsLocalNetworkRig)
			{
				hand.LocalHardwareHand.grabber.networkGrabber = this;
			}
			changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
			HandleGrabInfoChange(GrabInfo);
			if (supportedgrabbingKind == GrabbingKind.PhysicsAndKinematic)
			{
				Runner.SetIsSimulated(Object, true);
			}
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (!Runner.IsForward)
			{
				return;
			}
			foreach (string change in changeDetector.DetectChanges(this))
			{
				if (change == nameof(GrabInfo))
				{
					HandleGrabInfoChange(GrabInfo);
				}
			}
		}

		private void HandleGrabInfoChange(GrabInfo newGrabInfo)
		{
			if (grabbedObject != null)
			{
				grabbedObject.Ungrab(this, newGrabInfo);
				grabbedObject = null;
			}
			if (newGrabInfo.grabbedObjectId != NetworkBehaviourId.None && Object.Runner.TryFindBehaviour(newGrabInfo.grabbedObjectId, out NetworkGrabbable newGrabbedObject))
			{
				grabbedObject = newGrabbedObject;
				if (grabbedObject != null)
				{
					grabbedObject.Grab(this, newGrabInfo);
				}
			}
		}
	}
}
