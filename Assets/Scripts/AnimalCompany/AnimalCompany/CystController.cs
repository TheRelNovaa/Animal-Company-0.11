using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class CystController : NetworkBehaviour, IDamageable
	{
		private const float MAX_TETHER_DIST = 15f;

		private const int MAX_HP = 100;

		private const float RESPAWN_TIME = 20f;

		public GameObject view;

		public Transform lookAtTransform;

		public Transform eyeTransform;

		public Transform spikeTransform;

		public RandomSFX tetherAttachSFX;

		public RandomSFX tetherBreakSFX;

		public RandomSFX wakeupSFX;

		private double lastWakeupTime;

		public RandomSFX sleepSFX;

		public RandomSFX attackSFX;

		public RandomSFX dieSFX;

		public List<CystTether> tethers;

		private float checkForAttachTimer;

		[Networked]
		[Capacity(10)]
		public NetworkArray<Vector3> tetherAttachmentPoints => default;

		[Networked]
		private NetPlayer target { get; set; }

		[Networked]
		private bool attacked { get; set; }

		[Networked]
		private Vector3 attackVector { get; set; }

		[Networked]
		private float attackTimer { get; set; }

		[Networked]
		private int health { get; set; }

		[OnChangedRender("HandleIsDieChanged")]
		[Networked]
		private bool isDie { get; set; }

		[Networked]
		private TickTimer respawnTimer { get; set; }

		public override void Spawned()
		{
			base.Spawned();
			if (!HasStateAuthority)
			{
				return;
			}
			health = MAX_HP;
			view.SetActive(true);
			for (int i = 0; i < tethers.Count; i++)
			{
				tetherAttachmentPoints.Set(i, Vector3.zero);
			}
			for (int i = 0; i < tethers.Count; i++)
			{
				AttachTether(tethers[i]);
			}
		}

		public void BreakTether(CystTether tether, NetPlayer player)
		{
			if (HasStateAuthority)
			{
				BreakTetherInternal(tether, player);
			}
			else
			{
				RPC_ServerBreakTether(tethers.IndexOf(tether), player.playerID);
			}
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_ServerBreakTether(int id, uint playerID)
		{
			if (NetPlayer.TryGetPlayerByID(playerID, out NetPlayer player))
			{
				BreakTetherInternal(tethers[id], player);
			}
		}

		public void BreakTetherInternal(CystTether tether, NetPlayer player)
		{
			tetherAttachmentPoints.Set(tethers.IndexOf(tether), Vector3.zero);
			tetherBreakSFX.Play(transform.position, 1f);
			if (attackTimer < 2f)
			{
				if (Time.timeAsDouble - lastWakeupTime > 1.25)
				{
					wakeupSFX.Play(transform.position, 1f);
				}
				lastWakeupTime = Time.timeAsDouble;
				target = player;
				attackTimer = 0f;
			}
		}

		public void AttachTether(CystTether tether)
		{
			Ray ray = new Ray(transform.position, UnityEngine.Random.onUnitSphere);
			if (Physics.Raycast(ray, out RaycastHit hit, MAX_TETHER_DIST, LayerManager.environmentLayer, QueryTriggerInteraction.Ignore))
			{
				Vector3 localPoint = transform.InverseTransformPoint(hit.point);
				tetherAttachmentPoints.Set(tethers.IndexOf(tether), localPoint);
				tetherAttachSFX.Play(transform.position, 1f);
			}
		}

		private void ResetAllTethers()
		{
			for (int i = 0; i < tethers.Count; i++)
			{
				tetherAttachmentPoints.Set(i, Vector3.zero);
				tethers[i].transform.localScale = new Vector3(1f, 1f, 0f);
				tethers[i].transform.rotation = Quaternion.identity;
			}
		}

		public override void FixedUpdateNetwork()
		{
			if (isDie)
			{
				if (!respawnTimer.ExpiredOrNotRunning(Runner))
				{
					return;
				}
				health = MAX_HP;
				view.SetActive(true);
				isDie = false;
				respawnTimer = TickTimer.None;
			}
			float deltaTime = Runner.DeltaTime;
			if (target == null)
			{
				eyeTransform.localPosition = Vector3.Lerp(eyeTransform.localPosition, Vector3.zero, deltaTime);
				lookAtTransform.rotation = Quaternion.Lerp(lookAtTransform.rotation, Quaternion.Euler(-90f, 0f, 0f), deltaTime);
				spikeTransform.localScale = Vector3.Lerp(spikeTransform.localScale, new Vector3(1f, 1f, 0f), deltaTime * 12f);
			}
			else
			{
				attackTimer += deltaTime;
				if (attackTimer < 2f)
				{
					eyeTransform.localPosition = Vector3.Lerp(eyeTransform.localPosition, new Vector3(0f, 0f, 0.5f), deltaTime * 2f);
					Quaternion targetRotation = Quaternion.LookRotation(target.transform.position - transform.position);
					lookAtTransform.rotation = Quaternion.Lerp(lookAtTransform.rotation, targetRotation, deltaTime * 4f * attackTimer);
				}
				else
				{
					if (!attacked)
					{
						attacked = true;
						Ray ray = new Ray(transform.position, (target.transform.position - transform.position).normalized);
						bool isHit = Physics.Raycast(ray, out RaycastHit hit, MAX_TETHER_DIST, LayerManager.environmentLayer, QueryTriggerInteraction.Ignore);
						float targetDistance = Vector3.Distance(target.transform.position, transform.position);
						attackVector = isHit ? hit.point - transform.position : (target.transform.position - transform.position).normalized * MAX_TETHER_DIST;
						if (targetDistance < (isHit ? hit.distance : MAX_TETHER_DIST))
						{
							target.Hit(500, target.transform.position, null, null, attackVector.normalized * 10f, "Cyst Spike", Id);
						}
						attackSFX.Play(transform.position, 1f);
					}
					Quaternion attackRotation = Quaternion.LookRotation(attackVector);
					lookAtTransform.rotation = attackRotation;
					spikeTransform.rotation = attackRotation;
					spikeTransform.localScale = Vector3.Lerp(spikeTransform.localScale, new Vector3(1f, 1f, attackVector.magnitude), deltaTime * 12f);
					if (attackTimer >= 3f)
					{
						target = null;
						attacked = false;
						attackTimer = 0f;
						sleepSFX.Play(transform.position, 1f);
					}
				}
			}
			for (int i = 0; i < tethers.Count; i++)
			{
				Transform tetherTransform = tethers[i].transform;
				Vector3 attachmentPoint = tetherAttachmentPoints.Get(i);
				if (attachmentPoint == Vector3.zero)
				{
					tetherTransform.localScale = Vector3.Lerp(tetherTransform.localScale, new Vector3(3f, 3f, 0f), deltaTime * 8f);
				}
				else
				{
					tetherTransform.localScale = Vector3.Lerp(tetherTransform.localScale, new Vector3(3f, 3f, attachmentPoint.magnitude + 0.1f), deltaTime * 9f);
					tetherTransform.localRotation = Quaternion.LookRotation(attachmentPoint);
				}
			}
			checkForAttachTimer -= deltaTime;
			if (checkForAttachTimer > 0f)
			{
				return;
			}
			checkForAttachTimer = 2f;
			for (int i = 0; i < tethers.Count; i++)
			{
				if (tetherAttachmentPoints.Get(i) == Vector3.zero)
				{
					AttachTether(tethers[i]);
					break;
				}
			}
		}

		public void Hit(int damage, Vector3 position, RandomSFX hitSound, RandomSFX killSound, Vector3 force, string hitName, NetworkBehaviourId source)
		{
			if (!isDie)
			{
				RPC_Hit(damage);
			}
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_Hit(int damage)
		{
			if (!isDie)
			{
				health -= damage;
				if (health <= 0)
				{
					Die();
				}
			}
		}

		private void Die()
		{
			if (isDie)
			{
				return;
			}
			isDie = true;
			dieSFX.Play(transform.position, 1f);
			NetworkVFX.PlayVFX(NetworkVFXType.MeatExplosion_1, transform.position, Quaternion.identity);
			respawnTimer = TickTimer.CreateFromSeconds(Runner, RESPAWN_TIME);
			attackTimer = 0f;
			target = null;
			attacked = false;
			ResetAllTethers();
		}

		private void HandleIsDieChanged()
		{
			view.SetActive(!isDie);
		}

		private void OnDrawGizmosSelected()
		{
			Gizmos.color = Color.yellow;
			for (int i = 0; i < 5; i++)
			{
				Ray ray = new Ray(transform.position, UnityEngine.Random.onUnitSphere);
				if (Physics.Raycast(ray, out RaycastHit hit, MAX_TETHER_DIST, LayerManager.environmentLayer))
				{
					Gizmos.DrawLine(transform.position, hit.point);
				}
			}
		}

	}
}
