using System.Collections.Generic;
using Fusion.Tools;
using UnityEngine;
using UnityEngine.XR;

namespace Fusion.XR.Host.Rig
{
	public class XRInputDevice : MonoBehaviour
	{
		public struct InputDevicePose : ICopiable<InputDevicePose>
		{
			public Vector3 position;

			public Quaternion rotation;

			public void CopyValuesFrom(InputDevicePose source)
			{
				position = source.position;
				rotation = source.rotation;
			}
		}

		public const int INTERPOLATION_BUFFER_SIZE = 20;

		[SerializeField]
		[Header("Detected input device")]
		private bool isDeviceFound;

		public InputDevice device;

		[Header("Synchronisation")]
		public bool shouldSynchDevicePosition = true;

		[Header("Positioning timing")]
		public bool updateOnAfterInputSystemUpdate = true;

		public TimedRingbuffer<InputDevicePose> ringBuffer = new TimedRingbuffer<InputDevicePose>(INTERPOLATION_BUFFER_SIZE);

		private InputDevicePose latestPose;

		protected virtual InputDeviceCharacteristics DesiredCharacteristics => InputDeviceCharacteristics.TrackedDevice;

		protected void OnEnable()
		{
			UnityEngine.InputSystem.InputSystem.onAfterUpdate += OnAfterInputSystemUpdate;
		}

		protected void OnDisable()
		{
			UnityEngine.InputSystem.InputSystem.onAfterUpdate -= OnAfterInputSystemUpdate;
		}

		public void OnAfterInputSystemUpdate()
		{
			if (updateOnAfterInputSystemUpdate)
			{
				UpdatePosition();
			}
			latestPose.position = transform.position;
			latestPose.rotation = transform.rotation;
			ringBuffer.Add(latestPose, Time.time);
		}

		public InputDevicePose InterpolatedPose(float delay = 0.3f)
		{
			InterpolationInfo<InputDevicePose> info = ringBuffer.InterpolateInfo(Time.time - delay);
			switch (info.status)
			{
				case InterpolationStatus.ValidFromTo:
					return new InputDevicePose
					{
						position = Vector3.Lerp(info.from.position, info.to.position, info.alpha),
						rotation = Quaternion.Slerp(info.from.rotation, info.to.rotation, info.alpha)
					};
				case InterpolationStatus.ValidTo:
					return info.to;
				case InterpolationStatus.ValidFrom:
					return info.from;
				default:
					return latestPose;
			}
		}

		public virtual void DetectDevice()
		{
			if (isDeviceFound)
			{
				return;
			}
			foreach (InputDevice foundDevice in DeviceLookup())
			{
				isDeviceFound = true;
				device = foundDevice;
				break;
			}
		}

		public virtual List<InputDevice> DeviceLookup()
		{
			List<InputDevice> devices = new List<InputDevice>();
			InputDevices.GetDevicesWithCharacteristics(DesiredCharacteristics, devices);
			return devices;
		}

		protected virtual void Update()
		{
			UpdatePosition();
		}

		protected void UpdatePosition()
		{
			if (!shouldSynchDevicePosition)
			{
				return;
			}
			DetectDevice();
			if (!isDeviceFound)
			{
				return;
			}
			if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out Vector3 position))
			{
				transform.localPosition = position;
			}
			if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out Quaternion rotation))
			{
				transform.localRotation = rotation;
			}
		}
	}
}
