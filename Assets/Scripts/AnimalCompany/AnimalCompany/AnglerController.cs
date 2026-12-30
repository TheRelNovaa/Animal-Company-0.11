using System.Collections.Generic;
using System.Linq;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class AnglerController : MobController
	{
		public enum Phase
		{
			Spawned = 0,
			Roaming = 1,
			LightDetected = 2,
			AroundLight = 3,
			Anticipation = 4,
			Chasing = 5,
			Die = 6
		}

		[SerializeField]
		private Flashlight _targetFlashlight;

		private const float TIME_AROUNDLIGHT_SHORT = 3f;

		private const float TIME_AROUNDLIGHT = 10f;

		private const float TIME_ANTICIPATION = 1.3f;

		private const float TIME_TO_HOLD_AFTER_ATTACK = 1f;

		[SerializeField]
		private AnglerView _anglerView;

		[OnChangedRender("HandlePhaseChanged")]
		[Networked]
		public Phase phase { get; private set; }

		[Networked]
		public float timerAroundLight { get; set; }

		[Networked]
		public float timerAnticipation { get; set; }

		private Vector3 _attackPosition => _viewPoint.position;

		public override void Setup()
		{
			base.Setup();
			if (HasStateAuthority)
			{
				SetRoaming();
			}
			_navMeshAgent.updatePosition = true;
			_navMeshAgent.updateRotation = true;
			HandlePhaseChanged();
		}

		protected override void HandleRevive()
		{
			base.HandleRevive();
			if (HasStateAuthority)
			{
				SetRoaming();
			}
		}

		protected override void HandleDie()
		{
			base.HandleDie();
			if (HasStateAuthority)
			{
				phase = Phase.Die;
			}
		}

		public virtual void SetTargetFlashlight(Flashlight flashlight)
		{
			_targetFlashlight = flashlight;
		}

		private void HandlePhaseChanged()
		{
			switch (phase)
			{
				case Phase.Roaming:
				case Phase.AroundLight:
					_mobView.SetWalk();
					break;
				case Phase.LightDetected:
					_mobView.SetWalk();
					_anglerView.PlayFoundLightSound();
					break;
				case Phase.Anticipation:
					_mobView.SetAnticipation();
					break;
				case Phase.Chasing:
					_mobView.SetRun();
					break;
			}
			_anglerView.PlayRunningSound(phase == Phase.Chasing);
			_anglerView.SetAnimSpeed(phase == Phase.Chasing);
			_anglerView.SetGlow(phase == Phase.Anticipation || phase == Phase.Chasing, phase == Phase.Anticipation);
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
				case Phase.LightDetected:
					UpdateLightDetected();
					break;
				case Phase.AroundLight:
					UpdateAroundLight();
					break;
				case Phase.Anticipation:
					UpdateAnticipation();
					break;
				case Phase.Chasing:
					UpdateChasing();
					break;
			}
			_onUpdateFinish?.Invoke(phase.ToString());
		}

		private void SetRoaming()
		{
			phase = Phase.Roaming;
			SetTargetPlayer(null);
			SetupNavMeshValues(false, _mobData.walkSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			SetRoamingTarget(true);
			viewDistanceIndex = 0;
		}

		public override void UpdateRoaming()
		{
			base.UpdateRoaming();
			if (MobDetectionUtil.TryGetAnyLightBySight(_viewPoint.position, _viewPoint.forward, _mobData.hearingDistance, out Flashlight flashlight))
			{
				SetTargetFlashlight(flashlight);
				SetLightDetected(flashlight.transform.position);
				return;
			}
			if (this.TryGetPlayersInRange(_viewPoint.position, _mobData.viewDistance[0], out List<NetPlayer> players))
			{
				foreach (NetPlayer player in players)
				{
					SetAnticipation(player);
					break;
				}
			}
		}

		private void SetLightDetected(Vector3 lightPosition)
		{
			phase = Phase.LightDetected;
			SetTargetPlayer(null);
			SetupNavMeshValues(false, _mobData.walkSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			viewDistanceIndex = 0;
			_targetPosition = lightPosition;
			_navMeshAgent.SetDestination(_targetPosition);
		}

		private void UpdateLightDetected()
		{
			if (this.TryGetPlayersInRange(_viewPoint.position, _mobData.viewDistance[0], out List<NetPlayer> players))
			{
				foreach (NetPlayer player in players)
				{
					SetAnticipation(player);
					return;
				}
			}
			float distance = 1f;
			if (_targetFlashlight != null)
			{
				Vector3 lightToMob = _viewPoint.position - _targetFlashlight.transform.position;
				distance = lightToMob.magnitude;
				if (_targetFlashlight.grabbable.isAttached && distance < _targetFlashlight.light.range && Vector3.Angle(lightToMob / distance, _targetFlashlight.transform.forward) < _targetFlashlight.light.spotAngle * 0.5f)
				{
					SetAnticipation(_targetFlashlight.transform.position);
					return;
				}
			}
			if (_targetFlashlight == null || distance >= _mobData.viewDistance[0])
			{
				if (MobDetectionUtil.TryGetAnyLightBySight(_viewPoint.position, _viewPoint.forward, _mobData.hearingDistance, out Flashlight flashlight))
				{
					SetTargetFlashlight(flashlight);
					_targetPosition = flashlight.transform.position;
				}
				else
				{
					SetTargetFlashlight(null);
				}
			}
			if (phase != Phase.LightDetected)
			{
				return;
			}
			MoveToTargetPosition();
			if ((_targetPosition - transform.position).sqrMagnitude < 2f)
			{
				if (_targetFlashlight != null)
				{
					SetAroundLight();
				}
				else
				{
					SetRoaming();
				}
			}
		}

		private void SetAroundLight()
		{
			phase = Phase.AroundLight;
			SetTargetPlayer(null);
			SetupNavMeshValues(false, _mobData.walkSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			viewDistanceIndex = 0;
			timerAroundLight = 0f;
		}

		private void UpdateAroundLight()
		{
			if (this.TryGetPlayersInRange(_viewPoint.position, _mobData.viewDistance[0], out List<NetPlayer> players))
			{
				foreach (NetPlayer player in players)
				{
					SetAnticipation(player);
					return;
				}
			}
			if (_targetFlashlight == null || Vector3.Distance(_targetFlashlight.transform.position, _viewPoint.position) >= _mobData.viewDistance[0])
			{
				if (!MobDetectionUtil.TryGetAnyLightBySight(_viewPoint.position, _viewPoint.forward, _mobData.hearingDistance, out Flashlight flashlight))
				{
					SetTargetFlashlight(null);
					SetRoaming();
					return;
				}
				if (flashlight != _targetFlashlight)
				{
					SetTargetFlashlight(flashlight);
					SetLightDetected(flashlight.transform.position);
					return;
				}
			}
			timerAroundLight += deltaTime;
			if (timerAroundLight >= TIME_AROUNDLIGHT)
			{
				timerAroundLight = 0f;
				if (_targetFlashlight != null)
				{
					_targetFlashlight.isOn = false;
				}
				SetRoaming();
				return;
			}
			if (phase == Phase.AroundLight)
			{
				_navMeshAgent.SetDestination(_targetPosition + GetCircle(0.5f, 1f));
			}
		}

		private Vector3 GetCircle(float radius, float speed)
		{
			return new Vector3(Mathf.Cos(timerAroundLight * speed) * radius, 0f, Mathf.Sin(timerAroundLight * speed) * radius);
		}

		private void SetAnticipation(NetPlayer player)
		{
			SetTargetPlayer(player);
			if (player != null)
			{
				_targetPosition = player.transform.position;
			}
			SetAnticipation();
		}

		private void SetAnticipation(Vector3 targetPosition)
		{
			SetTargetPlayer(null);
			_targetPosition = targetPosition;
			SetAnticipation();
		}

		private void SetAnticipation()
		{
			phase = Phase.Anticipation;
			SetupNavMeshValues(true, 0f, _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			viewDistanceIndex = 1;
			timerAnticipation = 0f;
			_timerToChasing = 0f;
		}

		private void UpdateAnticipation()
		{
			base.UpdateChasing();
			FaceDirection((_targetPosition - transform.position).normalized);
			timerAnticipation += deltaTime;
			if (timerAnticipation >= TIME_ANTICIPATION)
			{
				SetChasing(targetPlayer);
			}
		}

		private void SetChasing(NetPlayer player)
		{
			phase = Phase.Chasing;
			SetTargetPlayer(player);
			if (player != null)
			{
				_targetPosition = player.transform.position;
			}
			SetupNavMeshValues(false, _mobData.runSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			viewDistanceIndex = 1;
			timerAroundLight = 0f;
			_timerAttackInterval = _mobData.attackSpeed;
		}

		protected override void UpdateChasing()
		{
			if (!MobDetectionUtil.TryGetLightsBySight(_viewPoint.position, _viewPoint.forward, _mobData.hearingDistance, out List<Flashlight> flashlights))
			{
				SetTargetFlashlight(null);
				timerAroundLight = 0f;
			}
			else
			{
				if (_targetFlashlight == null || !flashlights.Contains(_targetFlashlight))
				{
					flashlights.Sort((a, b) => Vector3.Distance(a.transform.position, transform.position).CompareTo(Vector3.Distance(b.transform.position, transform.position)));
					SetTargetFlashlight(flashlights[0]);
				}
				if (_targetFlashlight != null)
				{
					Vector3 lightPosition = _targetFlashlight.transform.position;
					_targetPosition = Vector3.Distance(lightPosition, _viewPoint.position) < _mobData.viewDistance[0] ? GetCircle(0.5f, 1f) + lightPosition : lightPosition;
				}
				float duration = flashlights.Count < 2 ? TIME_AROUNDLIGHT_SHORT : TIME_AROUNDLIGHT;
				timerAroundLight += deltaTime;
				if (timerAroundLight >= duration)
				{
					timerAroundLight = 0f;
					if (_targetFlashlight != null)
					{
						_targetFlashlight.isOn = false;
						SetTargetFlashlight(null);
					}
					if (this.TryGetPlayersBySight(ref _playersInSight))
					{
						SetTargetPlayer(_playersInSight[0]);
						_targetPosition = targetPlayer.transform.position;
					}
				}
			}
			if (_targetFlashlight == null)
			{
				base.UpdateChasing();
			}
			_timerAttackInterval += deltaTime;
			if (_timerAttackInterval > TIME_TO_HOLD_AFTER_ATTACK && _navMeshAgent.isStopped)
			{
				_navMeshAgent.isStopped = false;
			}
			if (targetPlayer != null)
			{
				Vector3 offset = targetPlayer.transform.position - _viewPoint.position;
				float height = Mathf.Abs(offset.y);
				offset.y = 0f;
				if (_timerAttackInterval >= _mobData.attackSpeed && offset.sqrMagnitude < _mobData.attackRangeSqr && height < _mobData.attackRange)
				{
					_timerAttackInterval = 0f;
					_navMeshAgent.isStopped = true;
					targetPlayer.PlayerHit(_mobData.attackDamage, transform, _mobData.hitSFX, _mobData.killSFX, _mobData.monsterName, Id);
					RPC_PlayAttackAnimation();
				}
			}
			else if (_targetFlashlight == null)
			{
				_timerToChasing += deltaTime;
				if (_timerToChasing >= _mobData.timeChasing)
				{
					SetRoaming();
				}
			}
			if (phase == Phase.Chasing)
			{
				MoveToTargetPosition();
			}
		}

		[Rpc(RpcSources.StateAuthority, RpcTargets.All)]
		private void RPC_PlayAttackAnimation()
		{
			_mobView.SetAttack();
		}

		protected override void OnDrawGizmos()
		{
			base.OnDrawGizmos();
			Gizmos.color = ColorManager.attackRangeColor;
			Gizmos.DrawWireSphere(_attackPosition, _mobData.attackRange);
		}


				private void FaceDirection(Vector3 direction)
				{
					Vector3 flatDirection = new Vector3(direction.x, 0f, direction.z).normalized;
					float angle = Vector3.Angle(flatDirection, transform.forward);
					transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flatDirection), _mobData.steeringSpeed / angle * deltaTime);
				}

				private void MoveToTargetPosition()
				{
					if (!_navMeshAgent.pathPending)
					{
						_navMeshAgent.SetDestination(_targetPosition);
						return;
					}
					Vector3 direction = (_targetPosition - transform.position).normalized;
					FaceDirection(direction);
					_navMeshAgent.Move(direction * _navMeshAgent.speed * deltaTime);
				}
	}
}
