using UnityEngine;
using UnityEngine.XR;

namespace Fusion.XR.Host.Rig
{
	public class XRControllerInputDevice : XRInputDevice
	{
		public enum ControllerSide
		{
			Left = 0,
			Right = 1
		}

		[Header("Hand type")]
		public ControllerSide side;

		protected override InputDeviceCharacteristics DesiredCharacteristics
		{
			get
			{
				InputDeviceCharacteristics controller = InputDeviceCharacteristics.TrackedDevice | InputDeviceCharacteristics.Controller;
				return controller | (side == ControllerSide.Left ? InputDeviceCharacteristics.Left : InputDeviceCharacteristics.Right);
			}
		}
	}
}
