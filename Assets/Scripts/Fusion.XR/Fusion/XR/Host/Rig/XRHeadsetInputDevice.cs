using UnityEngine;
using UnityEngine.XR;

namespace Fusion.XR.Host.Rig
{
	public class XRHeadsetInputDevice : XRInputDevice
	{
		[Header("Camera options")]
		public bool preventAutoXRCameraTracking = true;

		protected override InputDeviceCharacteristics DesiredCharacteristics => InputDeviceCharacteristics.HeadMounted | InputDeviceCharacteristics.TrackedDevice;

		private void Awake()
		{
			if (preventAutoXRCameraTracking && TryGetComponent(out Camera headsetCamera))
			{
				XRDevice.DisableAutoXRCameraTracking(headsetCamera, true);
			}
		}
	}
}
