using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class BomberController : MobController
	{
		public enum Phase
		{
			Spawned = 0,
			Roaming = 1,
			Chasing = 2,
			Anticipating = 3,
			Searching = 4,
			Die = 5
		}

		[SerializeField]
		private BomberView _bomberView;

		[SerializeField]
		private Explosion _explosionPrefab;

		[OnChangedRender("HandlePhaseChanged")]
		[Networked]
		public Phase phase { get; private set; }

		private float EXPLOSION_DELAY => _mobData.attackSpeed;

		[Networked]
		public float timerAnticipating { get; private set; }

		private void HandlePhaseChanged()
		{
			switch (phase)
			{
				case Phase.Roaming:
					_mobView.SetWalk(1f);
					_bomberView.SetFootstepVolume(0.5f);
					break;
				case Phase.Chasing:
				case Phase.Searching:
					_mobView.SetRun(_mobData.runSpeed[0] / _mobData.walkSpeed[0]);
					_bomberView.SetFootstepVolume(1f);
					break;
				case Phase.Anticipating:
					_mobView.SetAnticipation();
					SFXManager.PlaySFX(_mobData.hitSFX, transform.position, 1f);
					break;
				case Phase.Die:
					_bomberView.SetFootstepVolume(0.5f);
					break;
			}
			_bomberView.SetEmission(phase == Phase.Anticipating);
		}

		public override void Setup()
		{
			base.Setup();
			_navMeshAgent.updatePosition = true;
			_navMeshAgent.updateRotation = true;
			if (Object.HasStateAuthority)
			{
				Initialize();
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

		private void Initialize()
		{
			SetTargetPlayer(null);
			_timerToChasing = 0f;
			_timerToSearching = 0f;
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
				case Phase.Chasing:
					UpdateChasing();
					break;
				case Phase.Anticipating:
					UpdateAnticipating();
					break;
				case Phase.Searching:
					UpdateSearching();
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
			}
		}

		private void SetChasing(Vector3 targetPosition)
		{
			phase = Phase.Chasing;
			_timerToChasing = 0f;
			_targetPosition = targetPosition;
			SetupNavMeshValues(false, _mobData.runSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			SFXManager.PlaySFXAsRPC(_mobData.encounterSFX, transform.position, 1f);
		}

		protected override void UpdateChasing()
		{
			base.UpdateChasing();
			if (this.TryGetPlayersInRange(_viewPoint.position, _mobData.attackRange, out List<NetPlayer> _))
			{
				SetAnticipating();
			}
			if (targetPlayer == null)
			{
				Vector3 toTarget = _viewPoint.position - _targetPosition;
				_timerToChasing += deltaTime;
				if (_timerToChasing >= _mobData.timeChasing)
				{
					SetRoaming();
				}
				else if (toTarget.sqrMagnitude < _mobData.attackRangeSqr)
				{
					SetSearching();
				}
			}
			if (phase == Phase.Chasing)
			{
				_navMeshAgent.SetDestination(_targetPosition);
			}
		}

		private void SetAnticipating()
		{
			phase = Phase.Anticipating;
			timerAnticipating = 0f;
			SetupNavMeshValues(true, _mobData.runSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
		}

		private void UpdateAnticipating()
		{
			timerAnticipating += deltaTime;
			if (timerAnticipating >= EXPLOSION_DELAY)
			{
				Explode();
			}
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
			}
			else if (this.TryGetPlayersBySight(ref _playersInSight))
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

		private void Explode()
		{
			Runner.Spawn(_explosionPrefab, _viewPoint.position, Quaternion.identity);
			SetDie(true);
		}

		protected override void HandleDie()
		{
			base.HandleDie();
			if (Object.HasStateAuthority)
			{
				phase = Phase.Die;
				_navMeshAgent.isStopped = true;
			}
		}

		protected override void OnDrawGizmos()
		{
			base.OnDrawGizmos();
			Gizmos.color = ColorManager.bodyRangeColor;
			Gizmos.DrawWireSphere(_viewPoint.position, _mobData.bodySize);
			Gizmos.color = ColorManager.attackRangeColor;
			Gizmos.DrawWireSphere(_viewPoint.position, _mobData.attackRange);
		}

	}
}
