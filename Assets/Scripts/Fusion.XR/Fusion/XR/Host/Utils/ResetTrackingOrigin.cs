using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fusion.XR.Host.Utils
{
	public class ResetTrackingOrigin : MonoBehaviour
	{
		public enum Status
		{
			Unknown = 0,
			FixNotRequired = 1,
			FixRequiredHeadsetNotDetected = 2,
			FixBeingApplied = 3,
			FixFinished = 4
		}

		public float fixDuration = 3f;

		private float fixElapsedTime;

		public List<string> unityVersionRequiringFixing = new List<string> { "2021.3.32f1" };

		public InputActionProperty headsetAvailableAction;

		public Status status;

		public bool HeadsetDetected => headsetAvailableAction.action.ReadValue<int>() != 0;

		private void Awake()
		{
			headsetAvailableAction.EnableWithDefaultXRBindings(new List<string> { "<XRHMD>/trackingState" });
		}

		private void Start()
		{
			if (unityVersionRequiringFixing.Contains(UnityEngine.Application.unityVersion))
			{
				Debug.LogError(string.Format("[ResetTrackingOrigin] The <a href=\"https://forum.unity.com/threads/update-com-unity-xr-openxr-from-1-8-2-to-1-9-1-changes-tracking-origin.1515263/\">OpenXR 1.9.1 floor tracking issue</a> fix is required for this version of Unity ({0}). The XR Rig TrackingOriginMode will be tweak for {1} seconds.", UnityEngine.Application.unityVersion, (int)fixDuration));
				Debug.Log("Looking for headset...");
				status = Status.FixRequiredHeadsetNotDetected;
			}
			else
			{
				Debug.LogWarning("[ResetTrackingOrigin] The <a href=\"https://forum.unity.com/threads/update-com-unity-xr-openxr-from-1-8-2-to-1-9-1-changes-tracking-origin.1515263/\">OpenXR 1.9.1 floor tracking issue</a> fix is not know to be required for this version of Unity (" + UnityEngine.Application.unityVersion + "). If you're camera appears in the floot, add this version of Unity to ResetTrackingOrigin unityVersionRequiringFixing list of version to fix.");
				status = Status.FixNotRequired;
			}
		}

		private void Update()
		{
			if (status == Status.FixRequiredHeadsetNotDetected && HeadsetDetected)
			{
				Debug.Log("Floor tracking origin fix start");
				status = Status.FixBeingApplied;
			}
			if (status != Status.FixBeingApplied)
			{
				return;
			}
			if (fixElapsedTime < fixDuration)
			{
				FixfloorOrigin();
				fixElapsedTime += Time.deltaTime;
			}
			else
			{
				fixElapsedTime = -1f;
				Debug.Log("Floor tracking origin fix stop");
				status = Status.FixFinished;
			}
		}

		private void FixfloorOrigin()
		{
			List<UnityEngine.XR.XRInputSubsystem> subsystems = new List<UnityEngine.XR.XRInputSubsystem>();
			SubsystemManager.GetInstances(subsystems);
			foreach (UnityEngine.XR.XRInputSubsystem subsystem in subsystems)
			{
				subsystem.TrySetTrackingOriginMode(UnityEngine.XR.TrackingOriginModeFlags.Device);
				subsystem.TrySetTrackingOriginMode(UnityEngine.XR.TrackingOriginModeFlags.Floor);
			}
		}
	}
}
