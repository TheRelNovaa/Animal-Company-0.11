using Fusion.XR.Host.Grabbing;
using UnityEngine;

namespace Fusion.XR.Host.Rig
{
	[DefaultExecutionOrder(100)]
	[RequireComponent(typeof(NetworkTransform))]
	public class NetworkRig : NetworkBehaviour
	{
		public const int EXECUTION_ORDER = 100;

		public HardwareRig hardwareRig;

		public NetworkHand leftHand;

		public NetworkHand rightHand;

		public NetworkHeadset headset;

		public NetworkGrabber leftGrabber;

		public NetworkGrabber rightGrabber;

		[HideInInspector]
		public NetworkTransform networkTransform;

		public bool IsLocalNetworkRig => Object.HasInputAuthority;

		private void Awake()
		{
			networkTransform = GetComponent<NetworkTransform>();
			leftGrabber = leftHand.GetComponent<NetworkGrabber>();
			rightGrabber = rightHand.GetComponent<NetworkGrabber>();
		}

		public override void Spawned()
		{
			base.Spawned();
			if (IsLocalNetworkRig)
			{
				hardwareRig = FindObjectOfType<HardwareRig>();
				if (hardwareRig == null)
				{
					Debug.LogError("Missing HardwareRig in the scene");
				}
			}
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (!GetInput(out RigInput input))
			{
				return;
			}
			transform.position = input.playAreaPosition;
			transform.rotation = input.playAreaRotation;
			leftHand.transform.position = input.leftHandPosition;
			leftHand.transform.rotation = input.leftHandRotation;
			rightHand.transform.position = input.rightHandPosition;
			rightHand.transform.rotation = input.rightHandRotation;
			headset.transform.position = input.headsetPosition;
			headset.transform.rotation = input.headsetRotation;
			leftHand.HandCommand = input.leftHandCommand;
			rightHand.HandCommand = input.rightHandCommand;
			leftGrabber.GrabInfo = input.leftGrabInfo;
			rightGrabber.GrabInfo = input.rightGrabInfo;
		}

		public override void Render()
		{
			base.Render();
			if (!IsLocalNetworkRig)
			{
				return;
			}
			transform.position = hardwareRig.transform.position;
			transform.rotation = hardwareRig.transform.rotation;
			leftHand.transform.position = hardwareRig.leftHand.transform.position;
			leftHand.transform.rotation = hardwareRig.leftHand.transform.rotation;
			rightHand.transform.position = hardwareRig.rightHand.transform.position;
			rightHand.transform.rotation = hardwareRig.rightHand.transform.rotation;
			headset.transform.position = hardwareRig.headset.transform.position;
			headset.transform.rotation = hardwareRig.headset.transform.rotation;
		}
	}
}
