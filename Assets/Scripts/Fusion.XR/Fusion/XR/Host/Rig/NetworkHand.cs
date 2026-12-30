using UnityEngine;

namespace Fusion.XR.Host.Rig
{
	[DefaultExecutionOrder(110)]
	[RequireComponent(typeof(NetworkTransform))]
	public class NetworkHand : NetworkBehaviour
	{
		public const int EXECUTION_ORDER = 110;

		[HideInInspector]
		public NetworkTransform networkTransform;

		public RigPart side;

		private NetworkRig rig;

		private IHandRepresentation handRepresentation;

		private ChangeDetector changeDetector;

		[Networked]
		public HandCommand HandCommand { get; set; }

		public bool IsLocalNetworkRig => rig.IsLocalNetworkRig;

		public HardwareHand LocalHardwareHand
		{
			get
			{
				if (!IsLocalNetworkRig)
				{
					return null;
				}
				return side == RigPart.LeftController ? rig.hardwareRig.leftHand : rig.hardwareRig.rightHand;
			}
		}

		private void Awake()
		{
			rig = GetComponentInParent<NetworkRig>();
			networkTransform = GetComponent<NetworkTransform>();
			handRepresentation = GetComponentInChildren<IHandRepresentation>();
		}

		public override void Spawned()
		{
			base.Spawned();
			changeDetector = GetChangeDetector(ChangeDetector.Source.SnapshotFrom);
		}

		public override void Render()
		{
			base.Render();
			if (IsLocalNetworkRig)
			{
				UpdateRepresentationWithLocalHardwareState();
				return;
			}
			foreach (string change in changeDetector.DetectChanges(this))
			{
				if (change == nameof(HandCommand))
				{
					UpdateHandRepresentationWithNetworkState();
				}
			}
		}

		private void UpdateHandRepresentationWithNetworkState()
		{
			handRepresentation?.SetHandCommand(HandCommand);
		}

		private void UpdateRepresentationWithLocalHardwareState()
		{
			handRepresentation?.SetHandCommand(LocalHardwareHand.handCommand);
		}
	}
}
