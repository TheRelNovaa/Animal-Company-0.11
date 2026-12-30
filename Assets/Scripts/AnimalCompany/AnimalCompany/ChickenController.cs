using System.Collections.Generic;
using System.Linq;
using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class ChickenController : MobController
	{
		public enum Phase
		{
			Spawned = 0,
			Incubating = 1,
			Noticed = 2,
			Chasing = 3,
			BackToNest = 4,
			Searching = 5,
			Die = 6
		}

		private const int MAX_EGG_SPAWN_COUNT = 10;

		private const float TIME_TO_SPAWN_EGG = 600f;

		private const float RANGE_TO_NOTICE = 12f;

		private const float RANGE_TO_START_CHASE = 6f;

		private const float RANGE_TO_BACK_TO_NEST = 35f;

		private const float SAFE_DISTANCE_FROM_NEST_TO_EGG_SQR = 1f;

		[SerializeField]
		private ChickenView _chickenView;

		[SerializeField]
		private RandomSFX _angrySFX;

		[SerializeField]
		[Header("Nest")]
		private GameObject _nestPrefab;

		[SerializeField]
		private GameObject _nestInstance;

		[SerializeField]
		[Header("Egg")]
		private GameObject _eggPrefab;

		[SerializeField]
		private Transform _eggTransform;

		private Collider[] _chickenColliders;

		[Networked]
		[OnChangedRender("HandlePhaseChanged")]
		public Phase phase { get; private set; }

		[OnChangedRender("HandleEggIDChanged")]
		[Networked]
		public NetworkId eggID { get; private set; }

		[Networked]
		public Vector3 nestPosition { get; private set; }

		[Networked]
		private TickTimer _timerToSpawnEgg { get; set; }

		private Vector3 _attackPosition => transform.position + (transform.forward + Vector3.up) * _mobData.attackRange * 0.8f;

		private float distanceToNest => Vector3.Distance(transform.position, nestPosition);

		private Vector3 _eggSpawnPosition => nestPosition + Vector3.up * 0.35f;

		private Quaternion _eggSpawnRotation => Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);

		private bool GetIsEggStolen()
		{
			if (_eggTransform == null)
			{
				return true;
			}
			return (nestPosition - _eggTransform.position).sqrMagnitude > SAFE_DISTANCE_FROM_NEST_TO_EGG_SQR;
		}

		private void HandlePhaseChanged()
		{
			switch (phase)
			{
				case Phase.Incubating:
				case Phase.Noticed:
					_mobView.SetIdle();
					break;
				case Phase.Chasing:
				case Phase.Searching:
					_mobView.SetRun();
					break;
				case Phase.BackToNest:
					_mobView.SetWalk();
					break;
			}
			bool isAngry = phase == Phase.Noticed || phase == Phase.Chasing;
			_chickenView.SetTeethVisible(isAngry);
			_chickenView.SetHeadLookAt(isAngry);
			_chickenView.PlayRunningSound(phase == Phase.Chasing || phase == Phase.Searching || phase == Phase.BackToNest, phase == Phase.Chasing ? 1f : 0.15f);
		}

		private void HandleEggIDChanged()
		{
			if (Runner.TryFindObject(eggID, out NetworkObject egg))
			{
				_eggTransform = egg.transform;
			}
		}

		private void OnDestroy()
		{
			if (_nestInstance != null)
			{
				Destroy(_nestInstance);
			}
		}

		public override void Setup()
		{
			base.Setup();
			_chickenColliders = GetComponentsInChildren<Collider>();
			if (Object.HasStateAuthority)
			{
				_timerAttackInterval = _mobData.attackSpeed;
				_timerToSpawnEgg = TickTimer.None;
				nestPosition = transform.position;
				SpawnEggIfNecessary(true);
				SetIncubating();
			}
			_nestInstance = Instantiate(_nestPrefab, nestPosition, Quaternion.identity);
			_navMeshAgent.updatePosition = true;
			_navMeshAgent.updateRotation = true;
			HandlePhaseChanged();
			HandleEggIDChanged();
		}

		protected override void HandleRevive()
		{
			base.HandleRevive();
			Respawn(nestPosition);
			if (Object.HasStateAuthority)
			{
				SetBackToNest();
			}
		}

		protected override void HandleDie()
		{
			base.HandleDie();
			if (Object.HasStateAuthority)
			{
				phase = Phase.Die;
			}
		}

		private void SpawnEggIfNecessary(bool initialize = false)
		{
			if (!initialize)
			{
				if (_eggTransform != null)
				{
					return;
				}
				if (!_timerToSpawnEgg.Expired(Runner))
				{
					return;
				}
			}
			_timerToSpawnEgg = TickTimer.None;
			SpawnEgg(_eggSpawnPosition, _eggSpawnRotation);
			if (phase == Phase.Searching)
			{
				SetBackToNest();
			}
		}

		private void SpawnEgg(Vector3 position, Quaternion rotation)
		{
			Runner.Spawn(_eggPrefab, position, rotation, Object.InputAuthority, (runner, o) =>
			{
				foreach (Collider eggCollider in o.GetComponentsInChildren<Collider>())
				{
					foreach (Collider chickenCollider in _chickenColliders)
					{
						Physics.IgnoreCollision(eggCollider, chickenCollider);
					}
				}
				eggID = o.Id;
			});
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (isDie)
			{
				return;
			}
			switch (phase)
			{
				case Phase.Incubating:
					UpdateIncubating();
					break;
				case Phase.Noticed:
					UpdateNoticed();
					break;
				case Phase.Chasing:
					UpdateChasing();
					break;
				case Phase.BackToNest:
					UpdateBackToNest();
					break;
				case Phase.Searching:
					UpdateSearching();
					SpawnEggIfNecessary();
					break;
			}
			if (GameManager.isDebug)
			{
				_onUpdateFinish?.Invoke(phase.ToString());
			}
		}

		private void SetIncubating()
		{
			phase = Phase.Incubating;
			SetTargetPlayer(null);
			SetupNavMeshValues(true, 0f, _mobData.searchPrecision[0], _mobData.searchWidth[0]);
		}

		private void UpdateIncubating()
		{
			if (this.TryGetPlayersInRange(nestPosition, RANGE_TO_NOTICE, out List<NetPlayer> players))
			{
				if (players.Count > 1)
				{
					players.Sort((a, b) => Vector3.Distance(a.transform.position, nestPosition).CompareTo(Vector3.Distance(b.transform.position, nestPosition)));
				}
				SetNoticed(players[0]);
			}
		}

		private void SetNoticed(NetPlayer targetPlayer)
		{
			phase = Phase.Noticed;
			SetTargetPlayer(targetPlayer);
			SetupNavMeshValues(true, 0f, _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			SFXManager.PlaySFXAsRPC(_mobData.encounterSFX, transform.position, 1f);
		}

		private void UpdateNoticed()
		{
			if (targetPlayer != null)
			{
				if (targetPlayer.isDie)
				{
					SetTargetPlayer(null);
				}
				else
				{
					if (this.TryGetPlayersInRange(nestPosition, RANGE_TO_START_CHASE, out List<NetPlayer> playersToChase))
					{
						SetChasing(playersToChase.Contains(targetPlayer) ? targetPlayer : playersToChase[UnityEngine.Random.Range(0, playersToChase.Count)]);
						return;
					}
					if (this.TryGetPlayersInRange(nestPosition, RANGE_TO_NOTICE, out List<NetPlayer> _))
					{
						return;
					}
					if (distanceToNest >= 0.1f)
					{
						SetBackToNest();
						return;
					}
				}
			}
			SetIncubating();
		}

		private void SetChasing(NetPlayer targetPlayer)
		{
			phase = Phase.Chasing;
			_timerAttackInterval = _mobData.attackSpeed;
			SetTargetPlayer(targetPlayer);
			_targetPosition = targetPlayer.transform.position;
			SetupNavMeshValues(false, _mobData.runSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
		}

		protected override void UpdateChasing()
		{
			if (targetPlayer != null)
			{
				if (targetPlayer.isDie)
				{
					SetTargetPlayer(null);
					SetBackToNest();
					return;
				}
				if (!GetIsEggStolen() && distanceToNest > RANGE_TO_BACK_TO_NEST)
				{
					SetBackToNest();
					return;
				}
			}
			base.UpdateChasing();
			_timerAttackInterval += Runner.DeltaTime;
			if (targetPlayer != null)
			{
				Vector3 flatOffset = _attackPosition.Flatten() - targetPlayer.transform.position.Flatten();
				float heightDistance = Mathf.Abs(_attackPosition.y - targetPlayer.transform.position.y);
				if (_timerAttackInterval >= _mobData.attackSpeed && heightDistance < _mobData.attackRange && flatOffset.sqrMagnitude < _mobData.attackRangeSqr)
				{
					_timerAttackInterval = 0f;
					targetPlayer.PlayerHit(_mobData.attackDamage, transform, _mobData.hitSFX, _mobData.killSFX, _mobData.monsterName, Id);
				}
			}
			else
			{
				_timerToChasing += Runner.DeltaTime;
				if (_timerToChasing >= _mobData.timeChasing)
				{
					SetBackToNest();
				}
			}
			if (phase != Phase.Chasing)
			{
				return;
			}
			if (!_navMeshAgent.pathPending)
			{
				_navMeshAgent.SetDestination(_targetPosition);
			}
			else
			{
				Vector3 direction = (_targetPosition - transform.position).normalized;
				Vector3 flatDirection = direction.Flatten().normalized;
				float angle = Vector3.Angle(flatDirection, transform.forward);
				transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flatDirection), _mobData.steeringSpeed / angle * Runner.DeltaTime);
				_navMeshAgent.Move(direction * _navMeshAgent.speed * Runner.DeltaTime);
			}
		}

		private void SetBackToNest()
		{
			phase = Phase.BackToNest;
			SetTargetPlayer(null);
			_timerToChasing = 0f;
			SetupNavMeshValues(false, _mobData.walkSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			_navMeshAgent.SetDestination(nestPosition);
		}

		private void UpdateBackToNest()
		{
			if (this.TryGetPlayersInRange(nestPosition, RANGE_TO_NOTICE, out List<NetPlayer> players))
			{
				SetChasing(players[UnityEngine.Random.Range(0, players.Count)]);
			}
			else if (distanceToNest < 0.1f)
			{
				SetIncubating();
			}
			else if (distanceToNest < RANGE_TO_NOTICE && GetIsEggStolen())
			{
				SetSearching();
			}
		}

		private void SetSearching()
		{
			phase = Phase.Searching;
			_timerToSpawnEgg = TickTimer.CreateFromSeconds(Runner, TIME_TO_SPAWN_EGG);
			SetupNavMeshValues(false, _mobData.runSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			SetRoamingTarget(true);
			SFXManager.PlaySFXAsRPC(_angrySFX, transform.position, 1f);
		}

		private void UpdateSearching()
		{
			if (this.TryGetPlayersBySight(ref _playersInSight))
			{
				SetChasing(_playersInSight[UnityEngine.Random.Range(0, _playersInSight.Count)]);
				return;
			}
			if (Vector3.Distance(transform.position, nestPosition) < RANGE_TO_START_CHASE && !GetIsEggStolen())
			{
				SetBackToNest();
				return;
			}
			UpdateRoaming();
		}

		protected override void OnDrawGizmos()
		{
			base.OnDrawGizmos();
			if (!Application.isPlaying)
			{
				return;
			}
			Gizmos.color = ColorManager.attackRangeColor;
			Gizmos.DrawWireSphere(_attackPosition, _mobData.attackRange);
			Gizmos.color = new Color(1f, 0.5f, 0f);
			Gizmos.DrawWireSphere(nestPosition, RANGE_TO_NOTICE);
			Gizmos.color = Color.red;
			Gizmos.DrawWireSphere(nestPosition, RANGE_TO_START_CHASE);
		}

	}
}
