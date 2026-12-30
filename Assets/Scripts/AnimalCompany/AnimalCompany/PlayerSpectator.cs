using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using AnimalCompany.GorillaLocomotion;
using UnityEngine;
using UnityEngine.SpatialTracking;
using UnityEngine.XR.Interaction.Toolkit;

namespace AnimalCompany
{
	public class PlayerSpectator : MonoBehaviour
	{
		[SerializeField]
		[Header("References")]
		private PlayerView _playerView;

		[SerializeField]
		private Player _gorillaPlayer;

		[SerializeField]
		private XRController _xrControllerLeft;

		[SerializeField]
		private XRController _xrControllerRight;

		[SerializeField]
		private Camera _cameraHead;

		[SerializeField]
		private Camera _cameraSpectator;

		[SerializeField]
		private Transform _spectatorRoot;

		[SerializeField]
		private TrackedPoseDriver _trackedPoseDriverHead;

		[SerializeField]
		private TrackedPoseDriver _trackedPoseDriverSpectator;

		private void Awake()
		{
			_cameraSpectator.enabled = false;
			_trackedPoseDriverSpectator.enabled = false;
		}

		public IEnumerator SetSpectatorCamera(bool isSpectator, Vector3 cameraPosition = default(Vector3), Vector3 cameraForward = default(Vector3))
		{
			if (!isSpectator)
			{
				_playerView.SetIsLocalPlayer(true);
				_cameraHead.enabled = true;
				_cameraSpectator.enabled = false;
			}
			_trackedPoseDriverHead.enabled = !isSpectator;
			_trackedPoseDriverSpectator.enabled = isSpectator;
			_xrControllerLeft.enabled = !isSpectator;
			_xrControllerRight.enabled = !isSpectator;
			yield return null;
			if (!isSpectator)
			{
				yield break;
			}
			_gorillaPlayer.Rotate(cameraForward);
			Vector3 forward = cameraForward.Flatten().normalized;
			Vector3 spectatorForward = _cameraSpectator.transform.forward.Flatten().normalized;
			_spectatorRoot.Rotate(Vector3.up, Vector3.SignedAngle(spectatorForward, forward, Vector3.up));
			_spectatorRoot.position = cameraPosition - forward * 3.5f + Vector3.up + (_spectatorRoot.position - _cameraSpectator.transform.position);
			_cameraHead.enabled = false;
			_cameraSpectator.enabled = true;
			_playerView.SetIsLocalPlayer(false);
		}
	}
}
