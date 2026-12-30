using Debug = UnityEngine.Debug;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Fusion.XR.Host.Rig;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fusion.XR.Host.Locomotion
{
	[RequireComponent(typeof(HardwareRig))]
	public class RigLocomotion : MonoBehaviour
	{
		[Header("Snap turn")]
		public InputActionProperty leftControllerTurnAction;

		public InputActionProperty rightControllerTurnAction;

		public float debounceTime = 0.5f;

		public float snapDegree = 45f;

		public float rotationInputThreshold = 0.5f;

		[Tooltip("Automatically found if not set")]
		[Header("Teleportation")]
		public List<RayBeamer> teleportBeamers;

		private bool rotating;

		private float timeStarted;

		private HardwareRig rig;

		public LayerMask locomotionLayerMask = 0;

		private ILocomotionValidationHandler locomotionValidationHandler;

		private void Awake()
		{
			rig = GetComponentInParent<HardwareRig>();
			locomotionValidationHandler = GetComponentInParent<ILocomotionValidationHandler>();
			if (teleportBeamers.Count == 0)
			{
				teleportBeamers = new List<RayBeamer>(GetComponentsInChildren<RayBeamer>());
			}
			foreach (RayBeamer beamer in teleportBeamers)
			{
				beamer.onRelease.AddListener(OnBeamRelease);
			}
			List<string> bindings = new List<string> { "joystick" };
			leftControllerTurnAction.EnableWithDefaultXRBindings(leftBindings: bindings);
			rightControllerTurnAction.EnableWithDefaultXRBindings(rightBindings: bindings);
		}

		private void Start()
		{
			if (locomotionLayerMask == 0)
			{
				Debug.LogError("RigLocomotion: for locomotion to be possible, at least one layer has to be added to locomotionLayerMask, add used on locomotion surface colliders");
			}
		}

		protected virtual void Update()
		{
			CheckSnapTurn();
		}

		protected virtual void CheckSnapTurn()
		{
			if (rotating)
			{
				return;
			}
			if (timeStarted > 0f)
			{
				// wait a bit before accepting the next turn
				if (timeStarted + debounceTime < Time.time)
				{
					timeStarted = 0f;
				}
				return;
			}
			float leftTurn = leftControllerTurnAction.action.ReadValue<Vector2>().x;
			float rightTurn = rightControllerTurnAction.action.ReadValue<Vector2>().x;
			if (Mathf.Abs(leftTurn) > rotationInputThreshold)
			{
				timeStarted = Time.time;
				StartCoroutine(Rotate(leftTurn < 0f ? -snapDegree : snapDegree));
			}
			else if (Mathf.Abs(rightTurn) > rotationInputThreshold)
			{
				timeStarted = Time.time;
				StartCoroutine(Rotate(rightTurn < 0f ? -snapDegree : snapDegree));
			}
		}

		private IEnumerator Rotate(float angle)
		{
			timeStarted = Time.time;
			rotating = true;
			yield return rig.FadedRotate(angle);
			rotating = false;
		}

		public virtual bool ValidLocomotionSurface(Collider surfaceCollider)
		{
			return locomotionLayerMask == (locomotionLayerMask | (1 << surfaceCollider.gameObject.layer));
		}

		protected virtual void OnBeamRelease(Collider lastHitCollider, Vector3 position)
		{
			if (!enabled)
			{
				return;
			}
			if (locomotionValidationHandler != null)
			{
				Vector3 headsetInRig = rig.transform.InverseTransformPoint(rig.headset.transform.position);
				Vector3 newHeadsetPosition = position + headsetInRig.y * rig.transform.up;
				if (!locomotionValidationHandler.CanMoveHeadset(newHeadsetPosition))
				{
					return;
				}
			}
			if (ValidLocomotionSurface(lastHitCollider))
			{
				StartCoroutine(rig.FadedTeleport(position));
			}
		}
	}
}
