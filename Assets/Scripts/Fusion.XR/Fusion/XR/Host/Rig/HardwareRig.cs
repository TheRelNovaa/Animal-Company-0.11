using Fusion;
using Debug = UnityEngine.Debug;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Fusion.Sockets;
using UnityEngine;

namespace Fusion.XR.Host.Rig
{
	public class HardwareRig : MonoBehaviour, INetworkRunnerCallbacks
	{
		public enum RunnerExpectations
		{
			NoRunner = 0,
			PresetRunner = 1,
			DetectRunner = 2
		}

		public HardwareHand leftHand;

		public HardwareHand rightHand;

		public HardwareHeadset headset;

		public NetworkRunner runner;

		public RunnerExpectations runnerExpectations = RunnerExpectations.DetectRunner;

		private bool searchingForRunner;

		[Header("Input interpolation")]
		public bool useInputInterpolation;

		public float interpolationDelay = 0.008f;

		private XRHeadsetInputDevice headsetInputDevice;

		private XRControllerInputDevice leftHandInputDevice;

		private XRControllerInputDevice rightHandInputDevice;

		public float InterpolationDelay => interpolationDelay;

		public async Task<NetworkRunner> FindRunner()
		{
			while (searchingForRunner)
			{
				await Task.Delay(10);
			}
			searchingForRunner = true;
			if (runner == null && runnerExpectations != RunnerExpectations.NoRunner)
			{
				if (runnerExpectations == RunnerExpectations.PresetRunner || NetworkProjectConfig.Global.PeerMode == NetworkProjectConfig.PeerModes.Multiple)
				{
					Debug.LogError("Runner has to be set in the inspector to forward the input");
				}
				else
				{
					runner = FindObjectOfType<NetworkRunner>(true);
					while (searchingForRunner && runner == null)
					{
						if (NetworkRunner.Instances.Count > 0)
						{
							runner = NetworkRunner.Instances[0];
						}
						if (runner == null)
						{
							await Task.Delay(10);
						}
					}
				}
			}
			searchingForRunner = false;
			return runner;
		}

		protected virtual void Awake()
		{
			if (leftHand)
			{
				leftHandInputDevice = leftHand.GetComponentInChildren<XRControllerInputDevice>();
			}
			if (rightHand)
			{
				rightHandInputDevice = rightHand.GetComponentInChildren<XRControllerInputDevice>();
			}
			if (headset)
			{
				headsetInputDevice = headset.GetComponentInChildren<XRHeadsetInputDevice>();
			}
			if (leftHandInputDevice == null || rightHandInputDevice == null || headsetInputDevice == null)
			{
				useInputInterpolation = false;
			}
		}

		public void StartWithRunner(NetworkRunner runner)
		{
			this.runner = runner;
			if (runner)
			{
				runner.AddCallbacks(this);
			}
		}

		private void OnDestroy()
		{
			if (searchingForRunner)
			{
				Debug.LogError("Cancel searching for runner in HardwareRig");
			}
			searchingForRunner = false;
			if (runner)
			{
				runner.RemoveCallbacks(this);
			}
		}

		public virtual void Rotate(float angle)
		{
			transform.RotateAround(headset.transform.position, transform.up, angle);
		}

		public virtual void Teleport(Vector3 position)
		{
			Vector3 headsetOffset = headset.transform.position - transform.position;
			transform.position = new Vector3(position.x - headsetOffset.x, position.y, position.z - headsetOffset.z);
		}

		public virtual IEnumerator FadedTeleport(Vector3 position)
		{
			if (headset.fader)
			{
				yield return headset.fader.FadeIn();
			}
			Teleport(position);
			if (headset.fader)
			{
				yield return headset.fader.WaitBlinkDuration();
			}
			if (headset.fader)
			{
				yield return headset.fader.FadeOut();
			}
		}

		public virtual IEnumerator FadedRotate(float angle)
		{
			if (headset.fader)
			{
				yield return headset.fader.FadeIn();
			}
			Rotate(angle);
			if (headset.fader)
			{
				yield return headset.fader.WaitBlinkDuration();
			}
			if (headset.fader)
			{
				yield return headset.fader.FadeOut();
			}
		}

		public void OnInput(NetworkRunner runner, NetworkInput input)
		{
			RigInput rigInput = default;
			rigInput.playAreaPosition = transform.position;
			rigInput.playAreaRotation = transform.rotation;
			if (useInputInterpolation)
			{
				XRInputDevice.InputDevicePose leftHandPose = leftHandInputDevice.InterpolatedPose(InterpolationDelay);
				XRInputDevice.InputDevicePose rightHandPose = rightHandInputDevice.InterpolatedPose(InterpolationDelay);
				XRInputDevice.InputDevicePose headsetPose = headsetInputDevice.InterpolatedPose(InterpolationDelay);
				rigInput.leftHandPosition = leftHandPose.position;
				rigInput.leftHandRotation = leftHandPose.rotation;
				rigInput.rightHandPosition = rightHandPose.position;
				rigInput.rightHandRotation = rightHandPose.rotation;
				rigInput.headsetPosition = headsetPose.position;
				rigInput.headsetRotation = headsetPose.rotation;
			}
			else
			{
				rigInput.leftHandPosition = leftHand.transform.position;
				rigInput.leftHandRotation = leftHand.transform.rotation;
				rigInput.rightHandPosition = rightHand.transform.position;
				rigInput.rightHandRotation = rightHand.transform.rotation;
				rigInput.headsetPosition = headset.transform.position;
				rigInput.headsetRotation = headset.transform.rotation;
			}
			rigInput.leftHandCommand = leftHand.handCommand;
			rigInput.rightHandCommand = rightHand.handCommand;
			rigInput.leftGrabInfo = leftHand.grabber.GrabInfo;
			rigInput.rightGrabInfo = rightHand.grabber.GrabInfo;
			input.Set(rigInput);
		}

		public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
		{
		}

		public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
		{
		}

		public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
		{
		}

		public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
		{
		}

		public void OnConnectedToServer(NetworkRunner runner)
		{
			this.runner = runner;
		}

		public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
		{
		}

		public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
		{
		}

		public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
		{
		}

		public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message)
		{
		}

		public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
		{
		}

		public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data)
		{
		}

		public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken)
		{
		}

		public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, System.ReadOnlySpan<byte> data)
		{
		}

		public void OnSceneLoadDone(NetworkRunner runner)
		{
		}

		public void OnSceneLoadStart(NetworkRunner runner)
		{
		}

		public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
		{
		}

		public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
		{
		}

		public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, System.ReadOnlySpan<byte> data)
		{
		}

		public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress)
		{
		}
	}
}
