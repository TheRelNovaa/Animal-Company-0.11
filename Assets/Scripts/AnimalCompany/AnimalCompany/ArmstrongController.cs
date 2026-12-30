using System.Linq;
using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class ArmstrongController : MobController
	{
		public enum Phase
		{
			Spawned = 0,
			Roaming = 1,
			Finding = 2,
			Chasing = 3,
			Searching = 4,
			PunchAndHold = 5,
			Die = 6
		}

		private const float TIME_TO_FINDING = 10f;

		private float _timerToFinding;

		private float _timerToHoldAfterPunch;

		private const float ORIGINAL_WALK_SPEED = 1.7f;

		[SerializeField]
		private ArmstrongView _armstrongView;

		[OnChangedRender("HandlePhaseChanged")]
		[Networked]
		public Phase phase { get; private set; }

		private float _timeToHoldAfterPunch => _mobData.attackSpeed;

		private Vector3 _attackSphereCenter => _viewPoint.position + _viewPoint.forward * _mobData.attackRange * 0.5f + Vector3.up * -0.3f;

		private float _attackSphereRadius => _mobData.attackRange * 0.5f;

		private void HandlePhaseChanged()
		{
			switch (phase)
			{
				case Phase.Roaming:
					_mobView.SetWalk(_mobData.walkSpeed[0] / ORIGINAL_WALK_SPEED);
					_armstrongView.SetHeadMoving(true, 0.4f);
					_armstrongView.SetFootstepVolume(0.5f);
					break;
				case Phase.Finding:
					_mobView.SetWalk(_mobData.walkSpeed[1] / ORIGINAL_WALK_SPEED);
					_armstrongView.SetHeadMoving(true, 1.5f);
					_armstrongView.SetFootstepVolume(0.6f);
					break;
				case Phase.Chasing:
					_mobView.SetRun(_mobData.runSpeed[0] / ORIGINAL_WALK_SPEED);
					_armstrongView.SetHeadMoving(false);
					_armstrongView.SetFootstepVolume(1f);
					break;
				case Phase.Searching:
					_mobView.SetRun(_mobData.runSpeed[0] / ORIGINAL_WALK_SPEED);
					_armstrongView.SetHeadMoving(true, 1.5f);
					_armstrongView.SetFootstepVolume(1f);
					break;
				case Phase.PunchAndHold:
					_mobView.SetAttack();
					_armstrongView.SetHeadMoving(false);
					_armstrongView.SetFootstepVolume(0.5f);
					break;
			}
		}

		public override void Setup()
		{
			base.Setup();
			_navMeshAgent.updatePosition = true;
			_navMeshAgent.updateRotation = true;
			if (Object.HasStateAuthority)
			{
				SetRoaming();
			}
			HandlePhaseChanged();
		}

		protected override void HandleRevive()
		{
			base.HandleRevive();
			if (Object.HasStateAuthority)
			{
				Initialize();
				SetRoaming();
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

		private void Initialize()
		{
			SetTargetPlayer(null);
			_timerToFinding = 0f;
			_timerToChasing = 0f;
			_timerToSearching = 0f;
			_timerToHoldAfterPunch = 0f;
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (!_updateValid)
			{
				return;
			}
			switch (phase)
			{
				case Phase.Roaming:
					UpdateRoaming();
					break;
				case Phase.Finding:
					UpdateFinding();
					break;
				case Phase.Chasing:
					UpdateChasing();
					break;
				case Phase.Searching:
					UpdateSearching();
					break;
				case Phase.PunchAndHold:
					UpdatePunchAndHold();
					break;
			}
			if (GameManager.isDebug)
			{
				_onUpdateFinish?.Invoke(phase.ToString());
			}
		}

		private void SetRoaming()
		{
			phase = Phase.Roaming;
			SetupNavMeshValues(false, _mobData.walkSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			SetRoamingTarget(true);
		}

		public override void UpdateRoaming()
		{
			base.UpdateRoaming();
			if (this.TryGetPlayersBySight(ref _playersInSight))
			{
				SetTargetPlayer(_playersInSight[UnityEngine.Random.Range(0, _playersInSight.Count)]);
				SetChasing(targetPlayer.transform.position);
				return;
			}
			if (this.TryGetPlayersBySound(ref _playersInSight))
			{
				float chaseDistance = _mobData.viewDistance[0] * 0.5f;
				NetPlayer closePlayer = _playersInSight.FirstOrDefault(player => Vector3.Distance(player.transform.position, _viewPoint.position) < chaseDistance);
				if (closePlayer != null)
				{
					SetTargetPlayer(closePlayer);
					SetChasing(closePlayer.transform.position);
				}
				else
				{
					SetFinding();
				}
			}
			if (_isHoldAtNavPointChanged)
			{
				if (_isHoldAtNavPoint)
				{
					RPC_SetViewIdle();
				}
				else
				{
					RPC_SetViewWalk(_mobData.walkSpeed[0] / ORIGINAL_WALK_SPEED);
				}
			}
		}

		private void SetFinding()
		{
			phase = Phase.Finding;
			_timerToFinding = 0f;
			_navMeshAgent.isStopped = false;
			SetupNavMeshValues(false, _mobData.walkSpeed[1], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
		}

		private void UpdateFinding()
		{
			_timerToFinding += deltaTime;
			if (_timerToFinding >= TIME_TO_FINDING)
			{
				SetRoaming();
			}
			else
			{
				UpdateRoaming();
			}
			if (_isHoldAtNavPointChanged)
			{
				if (_isHoldAtNavPoint)
				{
					RPC_SetViewIdle();
				}
				else
				{
					RPC_SetViewWalk(_mobData.walkSpeed[1] / ORIGINAL_WALK_SPEED);
				}
			}
		}

		private void SetChasing(Vector3 targetPosition)
		{
			phase = Phase.Chasing;
			_timerToChasing = 0f;
			_targetPosition = targetPosition;
			SetupNavMeshValues(false, _mobData.runSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
		}

		protected override void UpdateChasing()
		{
			base.UpdateChasing();
			float sqrDistance = (_viewPoint.position - _targetPosition).sqrMagnitude;
			if (targetPlayer != null && !targetPlayer.isDie && sqrDistance < _mobData.attackRangeSqr)
			{
				SetPunchAndHold(targetPlayer);
				return;
			}
			_timerToChasing += deltaTime;
			if (_timerToChasing >= _mobData.timeChasing)
			{
				SetRoaming();
			}
			else if (sqrDistance < _mobData.attackRangeSqr)
			{
				SetSearching();
			}
			_navMeshAgent.SetDestination(_targetPosition);
		}

		private void SetSearching()
		{
			phase = Phase.Searching;
			_timerToSearching = 0f;
			SetupNavMeshValues(false, _mobData.runSpeed[0], _mobData.searchPrecision[1], _mobData.searchWidth[1]);
			SetRoamingTarget(_targetPosition);
		}

		private void UpdateSearching()
		{
			_timerToSearching += deltaTime;
			if (_timerToSearching >= _mobData.timeSearching)
			{
				SetRoaming();
				return;
			}
			if (this.TryGetPlayersBySight(ref _playersInSight))
			{
				SetTargetPlayer(_playersInSight[UnityEngine.Random.Range(0, _playersInSight.Count)]);
				_targetPosition = targetPlayer.transform.position;
				SetChasing(_targetPosition);
			}
			else
			{
				UpdateRoaming();
			}
		}

		private void SetPunchAndHold(NetPlayer targetPlayer)
		{
			phase = Phase.PunchAndHold;
			_timerToHoldAfterPunch = 0f;
			SetupNavMeshValues(true, _mobData.runSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			Vector3 toTarget = targetPlayer.transform.position - transform.position;
			toTarget.y = 0f;
			transform.rotation = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
			SFXManager.PlaySFXAsRPC(_mobData.attackSFX, transform.position, 1f);
			foreach (NetPlayer player in this.GetPlayersInRange(_attackSphereCenter, _attackSphereRadius))
			{
				if (targetPlayer == player)
				{
					Vector3 direction = (player.head.position - transform.position).normalized;
					player.PlayerHit(_mobData.attackDamage, _viewPoint, _mobData.killSFX, _mobData.killSFX, direction * _mobData.attackForce, _mobData.monsterName, Id);
				}
			}
		}

		private void UpdatePunchAndHold()
		{
			_timerToHoldAfterPunch += deltaTime;
			if (_timerToHoldAfterPunch < _timeToHoldAfterPunch)
			{
				return;
			}
			if (this.TryGetPlayersBySight(ref _playersInSight))
			{
				SetTargetPlayer(_playersInSight[UnityEngine.Random.Range(0, _playersInSight.Count)]);
				SetChasing(targetPlayer.transform.position);
			}
			else
			{
				SetRoaming();
			}
		}

		protected override void OnDrawGizmos()
		{
			base.OnDrawGizmos();
			Gizmos.color = ColorManager.attackRangeColor;
			Gizmos.DrawWireSphere(_attackSphereCenter, _attackSphereRadius);
		}

	}
}
