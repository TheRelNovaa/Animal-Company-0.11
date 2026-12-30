using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class RedGreenController : MobController
	{
		public enum Phase
		{
			Spawned = 0,
			Standing = 1,
			Anticipating = 2,
			Charging = 3,
			BackToPosition = 4,
			Die = 5
		}

		private const float SAFE_BUFFER = 1.2f;

		[SerializeField]
		[Header("Timers")]
		private Vector2 _lightSwitchIntervalGreen = new Vector2(5f, 5f);

		[SerializeField]
		private Vector2 _lightSwitchIntervalRed = new Vector2(3f, 4.5f);

		private const float TIME_ANTICIPATING = 1f;

		[Header("References")]
		[SerializeField]
		private RedGreenView _redGreenView;

		private const float MOVE_DISTANCE_THRESHOLD_SQRT = 0.003025f;

		private Dictionary<NetPlayer, Vector3[]> _previousPositions = new Dictionary<NetPlayer, Vector3[]>();

		[OnChangedRender("HandlePhaseChanged")]
		[Networked]
		public Phase phase { get; private set; }

		[Networked]
		public Vector3 spawnedPosition { get; private set; }

		[OnChangedRender("HandleLightChanged")]
		[Networked]
		public bool isGreen { get; private set; }

		[Networked]
		public float switchLightTimer { get; private set; }

		[Networked]
		public float switchLightInterval { get; private set; }

		[Networked]
		public float timerAnticipating { get; private set; }

		private Vector3 _attackSphereCenter => _viewPoint.position + Vector3.up * 0.3f;

		private float _attackSphereRadius => _mobData.attackRange * 0.5f;

		private void HandleLightChanged()
		{
			_redGreenView.SetLightColor(isGreen);
		}

		private void HandlePhaseChanged()
		{
			switch (phase)
			{
				case Phase.Standing:
					_mobView.SetIdle();
					_redGreenView.PlayBackToStandSound();
					break;
				case Phase.Anticipating:
					_mobView.SetAnticipation();
					_redGreenView.PlayAnticipationSound();
					break;
				case Phase.Charging:
					_mobView.SetRun();
					break;
				case Phase.BackToPosition:
					_mobView.SetWalk();
					break;
			}
			_redGreenView.PlayRunningSound(phase == Phase.Charging);
			_redGreenView.PlayWalkingSound(phase == Phase.BackToPosition);
			_redGreenView.SetSawRotation(phase != Phase.Standing);
			_redGreenView.SetLightEvil(phase == Phase.Anticipating || phase == Phase.Charging);
		}

		public override void Setup()
		{
			base.Setup();
			if (Object.HasStateAuthority)
			{
				spawnedPosition = transform.position;
				Initialize();
				SetStanding();
			}
			HandlePhaseChanged();
		}

		protected override void HandleRevive()
		{
			base.HandleRevive();
			if (Object.HasStateAuthority)
			{
				Initialize();
				SetStanding();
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
				case Phase.Standing:
					UpdateStanding();
					break;
				case Phase.Anticipating:
					UpdateAnticipating();
					break;
				case Phase.Charging:
					UpdateCharging();
					break;
				case Phase.BackToPosition:
					UpdateBackToPosition();
					break;
			}
			if (GameManager.isDebug)
			{
				_onUpdateFinish?.Invoke(phase.ToString());
			}
		}

		private void SetStanding()
		{
			phase = Phase.Standing;
			SetupNavMeshValues(true, _mobData.walkSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			_previousPositions.Clear();
			isGreen = true;
			switchLightTimer = 0f;
			switchLightInterval = UnityEngine.Random.Range(_lightSwitchIntervalGreen.x, _lightSwitchIntervalGreen.y);
		}

		private void UpdateStanding()
		{
			switchLightTimer += deltaTime;
			if (switchLightTimer > switchLightInterval)
			{
				isGreen = !isGreen;
				switchLightTimer -= switchLightInterval;
				switchLightInterval = isGreen
					? UnityEngine.Random.Range(_lightSwitchIntervalGreen.x, _lightSwitchIntervalGreen.y)
					: UnityEngine.Random.Range(_lightSwitchIntervalRed.x, _lightSwitchIntervalRed.y);
				if (!isGreen)
				{
					_previousPositions.Clear();
				}
			}
			if (!isGreen && switchLightTimer > SAFE_BUFFER)
			{
				UpdateDetectingPlayer();
			}
		}

		private void UpdateDetectingPlayer(bool shorterAnticipating = false)
		{
			if (!this.TryGetPlayersInRange(spawnedPosition, _mobData.viewDistance[0], out List<NetPlayer> players))
			{
				return;
			}
			foreach (NetPlayer player in players)
			{
				if (player.isDie)
				{
					continue;
				}
				Vector3 headPosition = player.head.position;
				Vector3 handLeftPosition = player.handLeft.position;
				Vector3 handRightPosition = player.handRight.position;
				if (_previousPositions.ContainsKey(player))
				{
					Vector3[] previousPositions = _previousPositions[player];
					if ((headPosition - previousPositions[0]).sqrMagnitude > MOVE_DISTANCE_THRESHOLD_SQRT
						|| (handLeftPosition - previousPositions[1]).sqrMagnitude > MOVE_DISTANCE_THRESHOLD_SQRT
						|| (handRightPosition - previousPositions[2]).sqrMagnitude > MOVE_DISTANCE_THRESHOLD_SQRT)
					{
						if (MobDetectionUtil.IsTargetInLineOfSight(_viewPoint.position + Vector3.up, headPosition))
						{
							SetAnticipating(player, shorterAnticipating ? 0.5f : 0f);
							break;
						}
					}
					_previousPositions[player] = new Vector3[] { player.head.position, player.handLeft.position, player.handRight.position };
				}
				else
				{
					_previousPositions.Add(player, new Vector3[] { player.head.position, player.handLeft.position, player.handRight.position });
				}
			}
		}

		private void SetAnticipating(NetPlayer targetPlayer, float startTimer = 0f)
		{
			phase = Phase.Anticipating;
			SetTargetPlayer(targetPlayer);
			SetupNavMeshValues(true, _mobData.walkSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			timerAnticipating = startTimer;
		}

		private void UpdateAnticipating()
		{
			timerAnticipating += deltaTime;
			if (timerAnticipating > TIME_ANTICIPATING)
			{
				SetCharging();
			}
		}

		private void SetCharging()
		{
			phase = Phase.Charging;
			if (targetPlayer == null)
			{
				SetStanding();
				return;
			}
			_timerToChasing = 0f;
			SetupNavMeshValues(false, _mobData.runSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			Vector3 direction = (targetPlayer.transform.position - transform.position).Flatten().normalized;
			transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
		}

		private void UpdateCharging()
		{
			if (targetPlayer == null || targetPlayer.isDie)
			{
				SetBackToPosition();
				return;
			}
			Vector3 toTarget = (targetPlayer.transform.position - transform.position).Flatten().normalized;
			float angle = Vector3.Angle(toTarget, transform.forward);
			transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toTarget), _mobData.steeringSpeed / angle * deltaTime);
			_navMeshAgent.SetDestination(transform.position + transform.forward * 10f);
			if (_navMeshAgent.pathPending)
			{
				_navMeshAgent.Move(transform.forward * _mobData.runSpeed[0] * deltaTime);
			}
			foreach (NetPlayer player in this.GetPlayersInRange(_attackSphereCenter, _attackSphereRadius))
			{
				if (targetPlayer == player)
				{
					Vector3 direction = (player.head.position - transform.position).normalized;
					player.PlayerHit(_mobData.attackDamage, _viewPoint, _mobData.killSFX, _mobData.killSFX, direction * _mobData.attackForce, _mobData.monsterName, Id);
				}
			}
			if (Vector3.Distance(spawnedPosition, transform.position) > _mobData.hearingDistance)
			{
				SetBackToPosition();
			}
		}

		private void SetBackToPosition()
		{
			phase = Phase.BackToPosition;
			SetupNavMeshValues(false, _mobData.walkSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			_navMeshAgent.SetDestination(spawnedPosition);
			_previousPositions.Clear();
		}

		private void UpdateBackToPosition()
		{
			UpdateDetectingPlayer(true);
			if (Vector3.Distance(transform.position, spawnedPosition) < 0.1f)
			{
				SetStanding();
			}
		}

		public override void HandlePlayerLeft(PlayerRef player)
		{
			if (NetPlayer.TryGetPlayerByID((uint)player.PlayerId, out NetPlayer netPlayer) && _previousPositions.ContainsKey(netPlayer))
			{
				_previousPositions.Remove(netPlayer);
			}
		}

		public override void StateAuthorityChanged()
		{
			base.StateAuthorityChanged();
			if (Runner.GameMode == GameMode.Shared && HasStateAuthority)
			{
				_previousPositions.Clear();
			}
		}

		protected override void OnDrawGizmos()
		{
			base.OnDrawGizmos();
			Gizmos.color = ColorManager.attackRangeColor;
			Gizmos.DrawWireSphere(_attackSphereCenter, _attackSphereRadius);
			Gizmos.color = ColorManager.viewRangeColor;
			Gizmos.DrawWireSphere(Application.isPlaying ? spawnedPosition : _viewPoint.position, _mobData.viewDistance[0]);
		}

	}
}
