using Fusion;
using System;
using System.Collections.Generic;
using Fusion.Addons.Physics;
using Fusion.XR.Host.Rig;
using UnityEngine;

namespace Fusion.XR.Host.Grabbing
{
	[RequireComponent(typeof(PhysicsGrabbable))]
	[DefaultExecutionOrder(130)]
	public class NetworkPhysicsGrabbable : NetworkGrabbable, IInputAuthorityLost
	{
		[Serializable]
		public struct PseudoHapticFeedbackConfiguration
		{
			public bool enablePseudoHapticFeedback;

			public float minNonContactingDissonance;

			public float minContactingDissonance;

			public float maxDissonanceDistance;

			public float vibrationDuration;
		}

		[HideInInspector]
		public NetworkTransform networkRigidbody;

		private ChangeDetector changeDetector;

		[Header("Feedback configuration")]
		public PseudoHapticFeedbackConfiguration pseudoHapticFeedbackConfiguration = new PseudoHapticFeedbackConfiguration
		{
			enablePseudoHapticFeedback = true,
			minNonContactingDissonance = 0.05f,
			minContactingDissonance = 0.005f,
			maxDissonanceDistance = 0.6f,
			vibrationDuration = 0.06f
		};

		[HideInInspector]
		public bool isPseudoHapticDisplayed;

		[HideInInspector]
		public PhysicsGrabbable grabbable;

		private bool willReceiveInputAuthority;

		private RigPart previousGrabbingSide;

		private float inputAuthorityChangeRequestTime;

		private Tick inputAuthorityChangeRequestTick;

		private GrabInfo incomingGrabInfo;

		private NetworkGrabber incomingGrabber;

		private Dictionary<(PlayerRef player, RigPart side), NetworkGrabber> cachedGrabbers = new Dictionary<(PlayerRef player, RigPart side), NetworkGrabber>();

		[Networked]
		public DetailedGrabInfo DetailedGrabInfo { get; set; }

		[Networked]
		private NetworkBool IsColliding { get; set; }

		[Networked]
		private Vector3 PidLastError { get; set; }

		[Networked]
		private Vector3 PidErrorIntegration { get; set; }

		public override NetworkGrabber CurrentGrabber
		{
			get
			{
				if (willReceiveInputAuthority)
				{
					return incomingGrabber;
				}
				return DetailedGrabInfo.grabbingUser == PlayerRef.None ? null : GrabberForId(DetailedGrabInfo.grabberId);
			}
		}

		private void Awake()
		{
			networkRigidbody = GetComponent<NetworkTransform>();
			grabbable = GetComponent<PhysicsGrabbable>();
		}

		public override void Grab(NetworkGrabber newGrabber, GrabInfo newGrabInfo)
		{
			if (Object.InputAuthority != newGrabber.Object.InputAuthority)
			{
				if (newGrabber.Object.InputAuthority == Runner.LocalPlayer)
				{
					willReceiveInputAuthority = true;
					inputAuthorityChangeRequestTime = Time.time;
					inputAuthorityChangeRequestTick = Runner.Tick;
					incomingGrabInfo = newGrabInfo;
					incomingGrabber = newGrabber;
				}
				if (Object.HasStateAuthority)
				{
					Object.AssignInputAuthority(newGrabber.Object.InputAuthority);
				}
			}
			cachedGrabbers[(newGrabber.Object.InputAuthority, newGrabber.hand.side)] = newGrabber;
		}

		public override void Ungrab(NetworkGrabber previousGrabber, GrabInfo newGrabInfo)
		{
		}

		private void AdaptRenderTimeFrame(NetworkGrabber grabber)
		{
		}

		public override void Spawned()
		{
			base.Spawned();
			Runner.SetIsSimulated(Object, true);
			changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
			if (IsGrabbed)
			{
				DidGrab();
			}
		}

		public virtual void Follow(Transform followedTransform, float elapsedTime, bool isColliding)
		{
			if (grabbable.followMode == PhysicsGrabbable.FollowMode.PID)
			{
				grabbable.pid.errorIntegration = PidErrorIntegration;
				grabbable.pid.lastError = PidLastError;
			}
			grabbable.Follow(followedTransform, elapsedTime, isColliding);
			if (grabbable.followMode == PhysicsGrabbable.FollowMode.PID)
			{
				PidErrorIntegration = grabbable.pid.errorIntegration;
				PidLastError = grabbable.pid.lastError;
			}
		}

		public NetworkGrabber GrabberForSideAndPlayer(PlayerRef player, RigPart side)
		{
			return cachedGrabbers.ContainsKey((player, side)) ? cachedGrabbers[(player, side)] : null;
		}

		public NetworkGrabber GrabberForId(NetworkBehaviourId id)
		{
			return Runner.TryFindBehaviour(id, out NetworkGrabber grabber) ? grabber : null;
		}

		public override void FixedUpdateNetwork()
		{
			if (willReceiveInputAuthority && (Object.HasInputAuthority || Time.time - inputAuthorityChangeRequestTime > 1f))
			{
				willReceiveInputAuthority = false;
			}
			PlayerRef previousUser = DetailedGrabInfo.grabbingUser;
			NetworkBehaviourId previousGrabberId = DetailedGrabInfo.grabberId;
			bool wasGrabbed = previousUser != PlayerRef.None;
			GrabInfo grabInfo = default;
			NetworkGrabber grabber = null;
			bool isGrabbing = false;
			bool storeRelease = false;
			bool triggerCallbacks = true;
			if (willReceiveInputAuthority && Runner.Tick > inputAuthorityChangeRequestTick)
			{
				grabInfo = incomingGrabInfo;
				storeRelease = true;
				triggerCallbacks = false;
			}
			else if (GetInput(out RigInput input))
			{
				if (input.leftGrabInfo.grabbedObjectId == Id)
				{
					isGrabbing = true;
					grabInfo = input.leftGrabInfo;
					grabber = GrabberForSideAndPlayer(Object.InputAuthority, RigPart.LeftController);
					previousGrabbingSide = RigPart.LeftController;
				}
				else if (input.rightGrabInfo.grabbedObjectId == Id)
				{
					isGrabbing = true;
					grabInfo = input.rightGrabInfo;
					grabber = GrabberForSideAndPlayer(Object.InputAuthority, RigPart.RightController);
					previousGrabbingSide = RigPart.RightController;
				}
				else if (wasGrabbed && previousGrabbingSide != RigPart.None)
				{
					grabInfo = previousGrabbingSide == RigPart.LeftController ? input.leftGrabInfo : input.rightGrabInfo;
				}
			}
			else
			{
				grabInfo = DetailedGrabInfo.grabInfo;
				if (DetailedGrabInfo.grabbingUser != PlayerRef.None)
				{
					isGrabbing = true;
					grabber = GrabberForId(DetailedGrabInfo.grabberId);
				}
			}
			if (isGrabbing)
			{
				AdaptRenderTimeFrame(grabber);
				grabbable.localPositionOffset = grabInfo.localPositionOffset;
				grabbable.localRotationOffset = grabInfo.localRotationOffset;
				Follow(grabber.transform, Runner.DeltaTime, IsColliding);
				if ((!wasGrabbed || grabber.Id != previousGrabberId) && !Object.IsProxy)
				{
					DetailedGrabInfo = new DetailedGrabInfo { grabbingUser = grabber.Object.InputAuthority, grabberId = grabber.Id, grabInfo = grabInfo };
				}
			}
			else if (wasGrabbed)
			{
				if (storeRelease || !Object.IsProxy)
				{
					DetailedGrabInfo = new DetailedGrabInfo { grabbingUser = PlayerRef.None, grabberId = previousGrabberId, grabInfo = grabInfo };
				}
				grabbable.rb.velocity = grabInfo.ungrabVelocity;
				grabbable.rb.angularVelocity = grabInfo.ungrabAngularVelocity;
			}
			if (triggerCallbacks && Runner.IsForward)
			{
				TriggerCallbacksOnForwardGrabbingChanges();
			}
			IsColliding = false;
		}

		private void TriggerCallbacksOnForwardGrabbingChanges()
		{
			foreach (string change in changeDetector.DetectChanges(this, out NetworkBehaviourBuffer previousBuffer, out NetworkBehaviourBuffer currentBuffer))
			{
				if (change != nameof(DetailedGrabInfo))
				{
					continue;
				}
				PropertyReader<DetailedGrabInfo> reader = GetPropertyReader<DetailedGrabInfo>(nameof(DetailedGrabInfo));
				(DetailedGrabInfo previous, DetailedGrabInfo current) = reader.Read(previousBuffer, currentBuffer);
				bool wasGrabbed = previous.grabbingUser != PlayerRef.None;
				bool isNowGrabbed = current.grabbingUser != PlayerRef.None;
				if (isNowGrabbed && !wasGrabbed)
				{
					DidGrab();
				}
				if (!isNowGrabbed && wasGrabbed)
				{
					NetworkGrabber lastGrabber = GrabberForId(previous.grabberId);
					if (previous.grabbingUser == Runner.LocalPlayer && lastGrabber != null && lastGrabber.hand.LocalHardwareHand != null)
					{
						lastGrabber.hand.LocalHardwareHand.localHandRepresentation?.DisplayMesh(false);
					}
					DidUngrab(GrabberForId(previous.grabberId));
				}
			}
		}

		public override void Render()
		{
			base.Render();
			if (Object.InputAuthority != Runner.LocalPlayer)
			{
				grabbable.isGrabbed = IsGrabbed;
			}
			if (!IsGrabbed || willReceiveInputAuthority)
			{
				return;
			}
			// put the visible hand where it holds the interpolated object
			Transform handTransform = CurrentGrabber.hand.transform;
			Transform grabbableTransform = networkRigidbody.transform;
			handTransform.rotation = grabbableTransform.rotation * Quaternion.Inverse(grabbable.localRotationOffset);
			handTransform.position = grabbableTransform.position - (handTransform.TransformPoint(grabbable.localPositionOffset) - handTransform.position);
			ApplyPseudoHapticFeedback();
		}

		private void OnCollisionStay(Collision collision)
		{
			if (Object)
			{
				IsColliding = true;
			}
		}

		private void ApplyPseudoHapticFeedback()
		{
			if (!pseudoHapticFeedbackConfiguration.enablePseudoHapticFeedback || !IsGrabbed || DetailedGrabInfo.grabbingUser != Runner.LocalPlayer)
			{
				return;
			}
			HardwareHand localHand = CurrentGrabber.hand.LocalHardwareHand;
			if (localHand.localHandRepresentation == null)
			{
				return;
			}
			float dissonance = Vector3.Distance(CurrentGrabber.hand.transform.position, localHand.transform.position);
			isPseudoHapticDisplayed = IsColliding && dissonance > pseudoHapticFeedbackConfiguration.minContactingDissonance;
			localHand.localHandRepresentation.DisplayMesh(isPseudoHapticDisplayed);
			if (isPseudoHapticDisplayed)
			{
				localHand.SendHapticImpulse(Mathf.Clamp01(dissonance / pseudoHapticFeedbackConfiguration.maxDissonanceDistance), pseudoHapticFeedbackConfiguration.vibrationDuration);
			}
		}

		public void InputAuthorityLost()
		{
			Runner.SetIsSimulated(Object, true);
		}
	}
}
