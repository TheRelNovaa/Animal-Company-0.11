using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class LongAisleController : MobController
	{
		public enum Phase
		{
			Spawned = 0,
			Waiting = 1,
			Preparing = 2,
			Charging = 3,
			Stunned = 4,
			Searching = 5
		}

		private const float OFFSET_FROM_END_OF_AISLE = 2.8f;

		private const float TIME_TO_START_CHARGE = 1.5f;

		private const float TIME_TO_FAST_CHARGE = 5f;

		private const float TIME_TO_STOP_CHARGE = 10f;

		private const float TIME_STUNNED = 3f;

		private const float TIME_TO_SEARCHING = 2f;

		private float _timerToStartCharge;

		private float _timerFastCharge;

		private float _timerStunned;

		private float _timerSearching;

		private List<NetPlayer> _playersNotified = new List<NetPlayer>();

		private Vector3 _waitingDirection;

		private Vector3 _chargeDirection;

		private Vector3 _chargeDestination;

		[SerializeField]
		private AisleData _currentAisleData;

		[SerializeField]
		private LayerMask _aisleLayer;

		[SerializeField]
		private RandomSFX _hitWallSFX;

		[SerializeField]
		private AudioSource _audioSourceRun;

		[OnChangedRender("HandlePhaseChanged")]
		[Networked]
		public Phase phase { get; private set; }

		private void HandlePhaseChanged()
		{
			if (_audioSourceRun.isPlaying)
			{
				_audioSourceRun.Stop();
			}
			switch (phase)
			{
				case Phase.Waiting:
					_mobView.SetIdle();
					break;
				case Phase.Preparing:
					_mobView.SetAnticipation();
					break;
				case Phase.Charging:
					_mobView.SetRun();
					_audioSourceRun.Play();
					break;
				case Phase.Searching:
					_mobView.SetSearch();
					break;
			}
			_mobView.SetStun(phase == Phase.Stunned);
		}

		public override void Setup()
		{
			base.Setup();
			_navMeshAgent.updatePosition = true;
			_navMeshAgent.updateRotation = true;
			_navMeshAgent.speed = _mobData.walkSpeed[0];
			_navMeshAgent.isStopped = false;
			SetWaiting();
		}

		private void GetAisleData()
		{
			Collider[] colliders = Physics.OverlapSphere(_viewPoint.position, 0.5f, _aisleLayer);
			AisleObject closestAisle = null;
			float closestDistance = float.MaxValue;
			foreach (Collider collider in colliders)
			{
				if (!collider.TryGetComponent(out AisleObject aisle))
				{
					continue;
				}
				if (targetPlayer == null)
				{
					closestAisle = aisle;
					break;
				}
				float distance = Vector3.Distance(targetPlayer.transform.position, aisle.transform.position);
				if (distance < closestDistance)
				{
					closestAisle = aisle;
					closestDistance = distance;
				}
			}
			if (closestAisle != null)
			{
				_currentAisleData = closestAisle.GetAisleData(OFFSET_FROM_END_OF_AISLE);
			}
		}

		private void Initialize()
		{
			_playersNotified.Clear();
			SetTargetPlayer(null);
			_timerToStartCharge = 0f;
			_timerFastCharge = 0f;
			_timerStunned = 0f;
			_timerSearching = 0f;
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
				case Phase.Waiting:
					UpdateWaiting();
					break;
				case Phase.Preparing:
					UpdatePreparing();
					break;
				case Phase.Charging:
					UpdateCharging();
					break;
				case Phase.Stunned:
					UpdateStunned();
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

		private void SetWaiting()
		{
			phase = Phase.Waiting;
			Initialize();
			GetAisleData();
			_waitingDirection = _currentAisleData.direction;
			_navMeshAgent.SetDestination(_currentAisleData.center);
			_navMeshAgent.isStopped = false;
		}

		private void UpdateWaiting()
		{
			if (this.TryGetPlayersBySound(ref _playersNotified))
			{
				_playersNotified.Sort((a, b) => Vector3.Distance(a.transform.position, transform.position).CompareTo(Vector3.Distance(b.transform.position, transform.position)));
				Vector3 toPlayer = (_playersNotified[0].transform.position - _currentAisleData.center).normalized;
				Vector3 stayPoint = Vector3.Dot(toPlayer, _currentAisleData.direction) > 0f ? _currentAisleData.stayPoints[0] : _currentAisleData.stayPoints[1];
				_waitingDirection = (stayPoint - _currentAisleData.center).normalized;
				if (_navMeshAgent.destination != stayPoint)
				{
					_navMeshAgent.SetDestination(stayPoint);
				}
			}
			if (Vector3.Dot(_waitingDirection, transform.forward) < 0.99f)
			{
				float angle = Vector3.Angle(_waitingDirection, transform.forward);
				transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(_waitingDirection), _mobData.steeringSpeed / angle * Runner.DeltaTime);
			}
			if (this.TryGetPlayersBySight(ref _playersInSight))
			{
				SetPreparing(_playersInSight);
			}
		}

		private void SetPreparing(List<NetPlayer> playersDetected)
		{
			playersDetected.Sort((a, b) => Vector3.Distance(a.transform.position, transform.position).CompareTo(Vector3.Distance(b.transform.position, transform.position)));
			SetTargetPlayer(playersDetected[0]);
			phase = Phase.Preparing;
			_timerToStartCharge = 0f;
			_navMeshAgent.isStopped = true;
			GetAisleData();
			SFXManager.PlaySFXAsRPC(_mobData.encounterSFX, _viewPoint.position, 1f);
		}

		private void UpdatePreparing()
		{
			Vector3 toTarget = (targetPlayer.transform.position - transform.position).normalized;
			_chargeDirection = Vector3.Dot(toTarget, _currentAisleData.direction) > 0f ? _currentAisleData.direction : -_currentAisleData.direction;
			float angle = Vector3.Angle(toTarget, transform.forward);
			transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(_chargeDirection), _mobData.steeringSpeed / angle * Runner.DeltaTime);
			if (_timerToStartCharge >= TIME_TO_START_CHARGE)
			{
				SetCharging();
			}
			else
			{
				_timerToStartCharge += Runner.DeltaTime;
			}
		}

		private void SetCharging()
		{
			phase = Phase.Charging;
			_timerFastCharge = _playersNotified.Count > 0 ? TIME_TO_FAST_CHARGE : 0f;
		}

		private void UpdateCharging()
		{
			float speed = _timerFastCharge >= TIME_TO_FAST_CHARGE ? _mobData.runSpeed[1] : _mobData.runSpeed[0];
			_timerFastCharge += Runner.DeltaTime;
			if (Physics.OverlapSphere(_viewPoint.position, 0.3f, LayerManager.environmentLayer).Length > 0 || _timerFastCharge > TIME_TO_STOP_CHARGE)
			{
				SetStunned();
			}
			else
			{
				_navMeshAgent.Move(speed * _chargeDirection * Runner.DeltaTime);
			}
			Collider[] colliders = Physics.OverlapSphere(transform.position + Vector3.up, _mobData.attackRange, LayerManager.playerLayer);
			foreach (Collider collider in colliders)
			{
				if (collider.TryGetComponent(out NetPlayer player) && !player.isDie)
				{
					Vector3 direction = (player.head.position - transform.position).normalized;
					player.PlayerHit(_mobData.attackDamage, _viewPoint, _mobData.killSFX, _mobData.killSFX, direction * _mobData.attackForce, _mobData.monsterName, Id);
				}
			}
		}

		private void SetStunned()
		{
			phase = Phase.Stunned;
			_timerStunned = 0f;
			SFXManager.PlaySFXAsRPC(_hitWallSFX, _viewPoint.position, 1f);
		}

		private void UpdateStunned()
		{
			if (_timerStunned >= TIME_STUNNED)
			{
				SetSearching();
			}
			else
			{
				_timerStunned += Runner.DeltaTime;
			}
		}

		private void SetSearching()
		{
			phase = Phase.Searching;
			_timerSearching = 0f;
		}

		private void UpdateSearching()
		{
			if (this.TryGetPlayersBySight(ref _playersInSight))
			{
				SetPreparing(_playersInSight);
			}
			else if (_timerSearching >= TIME_TO_SEARCHING)
			{
				SetWaiting();
			}
			else
			{
				_timerSearching += Runner.DeltaTime;
			}
		}

		protected override void OnDrawGizmos()
		{
			base.OnDrawGizmos();
			Gizmos.color = ColorManager.attackRangeColor;
			Gizmos.DrawWireSphere(transform.position + Vector3.up, _mobData.attackRange);
		}

	}
}
