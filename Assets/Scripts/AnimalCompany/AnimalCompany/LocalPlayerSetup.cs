using System;
using Fusion.XR.Host.Desktop;
using Fusion;
using Fusion.XR.Host.Rig;
using UnityEngine;

namespace AnimalCompany
{
	public class LocalPlayerSetup : MonoBehaviour
	{
		public bool enableQWOPEditorControls = true;

		public GameObject playerRig;

		private HardwareRig _hardwareRig;

		private void Start()
		{
			if (Application.isEditor && enableQWOPEditorControls)
			{
				playerRig.GetComponent<GorillaQWOPController>().enabled = true;
				playerRig.GetComponent<MouseCamera>().enabled = true;
			}
			_hardwareRig = playerRig.GetComponent<HardwareRig>();
			NetworkManager.onConnected = (Action<NetworkRunner>)Delegate.Combine(NetworkManager.onConnected, new Action<NetworkRunner>(OnConnected));
		}

		private void OnDestroy()
		{
			if (NetworkManager.instance != null)
			{
				NetworkManager.onConnected = (Action<NetworkRunner>)Delegate.Remove(NetworkManager.onConnected, new Action<NetworkRunner>(OnConnected));
			}
		}

		private void OnConnected(NetworkRunner runner)
		{
			_hardwareRig.StartWithRunner(runner);
		}
	}
}
