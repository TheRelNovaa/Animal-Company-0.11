using System.Collections.Generic;
using Fusion.XR.Host.Grabbing;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace Fusion.XR.Host.Rig
{
	public class HardwareHand : MonoBehaviour
	{
		public RigPart side;

		public HandCommand handCommand;

		public bool isGrabbing;

		public Grabber grabber;

		[Header("Hand pose input")]
		public InputActionProperty thumbAction;

		public InputActionProperty gripAction;

		public InputActionProperty triggerAction;

		public InputActionProperty indexAction;

		public int handPose;

		[Header("Hand interaction input")]
		public InputActionProperty grabAction;

		public float grabThreshold = 0.5f;

		public bool updateGrabWithAction = true;

		public NetworkTransform networkTransform;

		public IHandRepresentation localHandRepresentation;

		private UnityEngine.XR.InputDevice? _device;

		private bool supportImpulse;

		public UnityEngine.XR.InputDevice? Device
		{
			get
			{
				if (!_device.HasValue)
				{
					InputDeviceCharacteristics characteristics = InputDeviceCharacteristics.TrackedDevice | InputDeviceCharacteristics.Controller
						| (side == RigPart.LeftController ? InputDeviceCharacteristics.Left : InputDeviceCharacteristics.Right);
					List<UnityEngine.XR.InputDevice> devices = new List<UnityEngine.XR.InputDevice>();
					InputDevices.GetDevicesWithCharacteristics(characteristics, devices);
					if (devices.Count > 0)
					{
						UnityEngine.XR.InputDevice device = devices[0];
						_device = device;
						if (device.TryGetHapticCapabilities(out HapticCapabilities capabilities))
						{
							supportImpulse = capabilities.supportsImpulse;
						}
					}
				}
				return _device;
			}
		}

		private void Awake()
		{
			thumbAction.EnableWithDefaultXRBindings(side, new List<string> { "thumbstickTouched", "primaryTouched", "secondaryTouched" });
			gripAction.EnableWithDefaultXRBindings(side, new List<string> { "grip" });
			triggerAction.EnableWithDefaultXRBindings(side, new List<string> { "trigger" });
			indexAction.EnableWithDefaultXRBindings(side, new List<string> { "triggerTouched" });
			gripAction.EnableWithDefaultXRBindings(side, new List<string> { "grip" });
			grabAction.EnableWithDefaultXRBindings(side, new List<string> { "grip" });
			grabber = GetComponentInChildren<Grabber>();
			localHandRepresentation = GetComponentInChildren<IHandRepresentation>();
			networkTransform = GetComponent<NetworkTransform>();
		}

		protected virtual void Update()
		{
			handCommand.thumbTouchedCommand = thumbAction.action.ReadValue<float>();
			handCommand.indexTouchedCommand = indexAction.action.ReadValue<float>();
			handCommand.gripCommand = gripAction.action.ReadValue<float>();
			handCommand.triggerCommand = triggerAction.action.ReadValue<float>();
			handCommand.poseCommand = handPose;
			handCommand.pinchCommand = 0f;
			if (updateGrabWithAction)
			{
				isGrabbing = grabAction.action.ReadValue<float>() > grabThreshold;
			}
			localHandRepresentation?.SetHandCommand(handCommand);
		}

		public void SendHapticImpulse(float amplitude, float duration, uint channel = 0u)
		{
			if (Device.HasValue)
			{
				UnityEngine.XR.InputDevice device = Device.Value;
				if (supportImpulse)
				{
					device.SendHapticImpulse(channel, amplitude, duration);
				}
			}
		}

		public void SendHapticBuffer(byte[] buffer, uint channel = 0u)
		{
			if (Device.HasValue)
			{
				UnityEngine.XR.InputDevice device = Device.Value;
				if (supportImpulse)
				{
					device.SendHapticBuffer(channel, buffer);
				}
			}
		}
	}
}
