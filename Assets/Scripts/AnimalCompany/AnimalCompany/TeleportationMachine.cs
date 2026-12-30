using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class TeleportationMachine : NetworkBehaviour
	{
		public enum TeleportationState
		{
			Ready = 0,
			Activating = 1,
			Recharging = 2
		}

		public float radius = 3f;

		public float activationDelay = 3f;

		public float rechargeDelay = 6f;

		public ParticleSystem chargingParticles;

		public RandomSFX activateSFX;

		public RandomSFX teleportSFX;

		public RandomSFX rechargedSFX;

		public Transform soundTransform;

		public Light chargingLight;

		public float maxLightIntensity = 600f;

		public TerminalKeyInputListener keyInputListener;

		[Networked]
		public float charge { get; private set; }

		[Networked]
		public TeleportationState state { get; private set; }

		private void Start()
		{
			keyInputListener.onKeyInput += HandleKeyInput;
		}

		public override void Render()
		{
			chargingLight.intensity = state == TeleportationState.Activating ? Mathf.Lerp(0f, maxLightIntensity, charge) : 0f;
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (!Object.HasStateAuthority)
			{
				return;
			}
			if (state == TeleportationState.Recharging)
			{
				charge += Time.fixedDeltaTime / rechargeDelay;
				if (charge >= 1f)
				{
					state = TeleportationState.Ready;
					rechargedSFX.Play(transform.position, 1f, SFXPlayMode.LocalAndRemote);
					RPC_RechargeFinished();
					charge = 0f;
				}
			}
			else if (state == TeleportationState.Activating)
			{
				charge += Time.fixedDeltaTime / activationDelay;
				if (charge >= 1f)
				{
					state = TeleportationState.Recharging;
					MasterTeleport();
					RPC_Teleport();
					charge = 0f;
				}
			}
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		private void RPC_RequestActivation()
		{
			if (state == TeleportationState.Ready)
			{
				charge = 0f;
				state = TeleportationState.Activating;
				activateSFX.Play(soundTransform.position, 1f, SFXPlayMode.LocalAndRemote);
				RPC_PlayChargingParticles();
			}
		}

		[Rpc(RpcSources.StateAuthority, RpcTargets.All)]
		private void RPC_PlayChargingParticles()
		{
			chargingParticles.Play();
		}

		private void MasterTeleport()
		{
			Collider[] colliders = Physics.OverlapSphere(transform.position, radius);
			List<GrabbableItem> items = new List<GrabbableItem>();
			foreach (Collider collider in colliders)
			{
				Rigidbody attachedRigidbody = collider.attachedRigidbody;
				if (attachedRigidbody == null)
				{
					continue;
				}
				GrabbableItem item = attachedRigidbody.GetComponent<GrabbableItem>();
				if (item != null)
				{
					items.Add(item);
				}
			}
			if (TeleportTarget.TryGetTeleportTarget(TeleTarget.Lobby_Teleporter, out Transform target))
			{
				foreach (GrabbableItem item in items)
				{
					if (!item.attachedAnchorId.IsValid)
					{
						item.RPC_Teleport(target.transform.position + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), 0f, UnityEngine.Random.Range(-0.5f, 0.5f)));
					}
				}
			}
		}

		[Rpc(RpcSources.StateAuthority, RpcTargets.All)]
		private void RPC_Teleport()
		{
			teleportSFX.Play(soundTransform.position, 1f, SFXPlayMode.LocalOnly);
			Vector3 cameraPosition = Camera.main.transform.position;
			Log.Debug(LogChannel.Player, "Teleporting", new Dictionary<string, object>
			{
				{ "Distance", Vector3.Distance(cameraPosition, transform.position) },
				{ "Position", cameraPosition }
			});
			if (Vector3.Distance(cameraPosition, transform.position) < radius)
			{
				if (TeleportTarget.TryGetTeleportTarget(TeleTarget.Lobby_Teleporter, out Transform target))
				{
					Log.Debug(LogChannel.Player, string.Format("Teleporting to {0}", target.position));
					GorillaLocomotion.Player.Instance.playerController.Respawn(target.position);
					teleportSFX.Play(target.position, 1f, SFXPlayMode.LocalOnly);
				}
				else
				{
					Log.Error(LogChannel.Player, "No teleport target found for TeleportTarget.Lobby_Teleporter");
				}
			}
		}

		[Rpc(RpcSources.StateAuthority, RpcTargets.All)]
		private void RPC_RechargeFinished()
		{
		}

		private void HandleKeyInput(KeyCode keyCode, TerminalKeyType keyType)
		{
			RPC_RequestActivation();
		}

		public void OnDrawGizmos()
		{
			Gizmos.color = Color.blue;
			Gizmos.DrawWireSphere(transform.position, radius);
		}

	}
}
