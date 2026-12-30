using Fusion;
using UnityEngine;
using UnityEngine.AI;

namespace AnimalCompany
{
	public class PrototypeSlenderController : NetworkBehaviour, IStateAuthorityChanged
	{
		public enum SlenderState
		{
			Idle = 0,
			Attacking = 1,
			Retreat = 2
		}

		public RandomSFX footstepSFX;

		public RandomSFX killSFX;

		public Animator animator;

		public LayerMask playerLayer;

		public NavMeshAgent navAgent;

		public Transform retreatPoint;

		public NetPlayer targetPlayer;

		[Tooltip("How far from the retreatPoint before begin to retreat")]
		public float range;

		[Tooltip("How close a player needs to get to wake it up")]
		public float awakeRange = 5f;

		public float killRange = 1.25f;

		[Networked]
		public SlenderState state { get; set; }

		public override void Spawned()
		{
			state = SlenderState.Idle;
		}

		public override void FixedUpdateNetwork()
		{
			if (!Object.HasStateAuthority)
			{
				return;
			}
			switch (state)
			{
				case SlenderState.Idle:
					UpdateIdle();
					break;
				case SlenderState.Attacking:
					UpdateAttacking();
					break;
				case SlenderState.Retreat:
					UpdateRetreat();
					break;
			}
		}

		private void UpdateIdle()
		{
			animator.SetBool("Moving", false);
			navAgent.isStopped = true;
			Collider[] colliders = Physics.OverlapSphere(transform.position, awakeRange, playerLayer);
			foreach (Collider collider in colliders)
			{
				if (collider.gameObject.TryGetComponent(out NetPlayer netPlayer))
				{
					targetPlayer = netPlayer;
					state = SlenderState.Attacking;
					return;
				}
			}
		}

		private void UpdateAttacking()
		{
			animator.SetBool("Moving", true);
			if (targetPlayer == null)
			{
				state = SlenderState.Idle;
				return;
			}
			if (!targetPlayer.isDie)
			{
				if (animator.GetCurrentAnimatorStateInfo(0).IsName("SlenderWalkInPlace"))
				{
					navAgent.SetDestination(targetPlayer.transform.position);
					navAgent.isStopped = false;
				}
				else
				{
					navAgent.isStopped = true;
				}
				if (Vector3.Distance(transform.position, targetPlayer.transform.position) > awakeRange * 1.5f)
				{
					state = SlenderState.Retreat;
				}
				if (Vector3.Distance(transform.position, targetPlayer.transform.position) < killRange)
				{
					animator.SetTrigger("Attack");
					targetPlayer.PlayerHit(100, transform, killSFX, killSFX, "Slender", Id);
					state = SlenderState.Retreat;
				}
				if (Vector3.Distance(transform.position, retreatPoint.position) <= range)
				{
					return;
				}
			}
			targetPlayer = null;
			state = SlenderState.Retreat;
		}

		private void UpdateRetreat()
		{
			animator.SetBool("Moving", true);
			if (Vector3.Distance(transform.position, retreatPoint.position) < 1f)
			{
				state = SlenderState.Idle;
			}
			else if (animator.GetCurrentAnimatorStateInfo(0).IsName("SlenderWalkInPlace"))
			{
				navAgent.SetDestination(retreatPoint.position);
				navAgent.isStopped = false;
			}
			else
			{
				navAgent.isStopped = true;
			}
		}

		public void AnimationFootstep()
		{
			SFXManager.PlaySFX(footstepSFX, transform.position, 1f);
		}

		public void OnDrawGizmos()
		{
			if (retreatPoint != null)
			{
				Gizmos.color = Color.red;
				Gizmos.DrawWireSphere(retreatPoint.position, range);
			}
			Gizmos.color = Color.green;
			Gizmos.DrawWireSphere(transform.position, awakeRange);
		}

		public void StateAuthorityChanged()
		{
			if (Runner.GameMode == GameMode.Shared && HasStateAuthority)
			{
				state = SlenderState.Idle;
			}
		}

	}
}
