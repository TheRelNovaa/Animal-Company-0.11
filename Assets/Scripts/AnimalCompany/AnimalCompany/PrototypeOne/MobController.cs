using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.AI;

namespace AnimalCompany.PrototypeOne
{
	public class MobController : NetworkBehaviour, IStateAuthorityChanged
	{
		public enum Status
		{
			Walk = 0,
			Engage = 1,
			Attack = 2
		}

		public enum MobMoveStatus
		{
			None = 0,
			Walking = 1,
			Running = 2
		}

		[SerializeField]
		private Status _status;

		[SerializeField]
		private CharacterController _characterController;

		[SerializeField]
		private NavMeshAgent _navMeshAgent;

		[SerializeField]
		private MobView _mobView;

		[SerializeField]
		private Transform _colliderSight;

		[SerializeField]
		private Transform _colliderNotice;

		[SerializeField]
		private LayerMask _playerLayerMask;

		[SerializeField]
		private LayerMask _environmentLayerMask;

		[SerializeField]
		private float _sightRange = 6f;

		[SerializeField]
		private float _noticeRange = 30f;

		private int _attackDamage = 50;

		private int _currHitIndex;

		private float _attackDelayFirstHit = 0.1f;

		private float _attackDelay = 0.35f;

		private float _attackTimer;

		[SerializeField]
		private float _walkSpeed = 1f;

		[SerializeField]
		private float _runSpeed = 2f;

		[SerializeField]
		private float _maxWalkDistance = 7f;

		[SerializeField]
		private float _maxRunDistance = 10f;

		[SerializeField]
		private float _restTime = 5f;

		private Vector3 _prevPosition;

		private float _currWalkDistance;

		private float _currRunDistance;

		private float _lastTimeRest;

		[SerializeField]
		private NetPlayer _targetPlayer;

		private List<NetPlayer> _playersInSight = new List<NetPlayer>();

		[SerializeField]
		private Transform[] _patrolPoints;

		[SerializeField]
		private int _patrolIndex;

		[SerializeField]
		private RandomSFX _hitSound;

		[SerializeField]
		private RandomSFX _killSound;

		[Networked]
		[OnChangedRender("HandleMoveStatusChanged")]
		public MobMoveStatus MoveStatus { get; set; }

		private void Awake()
		{
			_status = Status.Walk;
			_mobView.SetWalk(false);
			_prevPosition = transform.position;
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (!Object.HasStateAuthority)
			{
				return;
			}
			if (_status == Status.Walk)
			{
				Collider[] colliders = Physics.OverlapSphere(_colliderNotice.position, _noticeRange, _playerLayerMask);
				if (colliders.Length > 0 && _status != Status.Engage)
				{
					_status = Status.Engage;
					_mobView.PlaySoundNotice();
				}
			}
			else if (_status == Status.Engage || _status == Status.Attack)
			{
				Collider[] colliders = Physics.OverlapSphere(_colliderSight.position + _colliderSight.forward * _sightRange * 0.75f, _sightRange, _playerLayerMask, QueryTriggerInteraction.Collide);
				if (colliders.Length > 0)
				{
					_playersInSight.Clear();
					foreach (Collider collider in colliders)
					{
						if (collider.TryGetComponent(out NetPlayer player))
						{
							if (player == _targetPlayer)
							{
								break;
							}
							_playersInSight.Add(player);
						}
					}
					if (_targetPlayer == null && _playersInSight.Count > 0)
					{
						foreach (NetPlayer player in _playersInSight)
						{
							Vector3 direction = player.transform.position - _colliderSight.position;
							float distance = direction.magnitude;
							direction /= distance;
							if (!Physics.Raycast(_colliderSight.position, direction, out RaycastHit hit, distance, _environmentLayerMask))
							{
								_targetPlayer = player;
								break;
							}
							if (_targetPlayer == null)
							{
								Vector3 right = Vector3.Cross(direction, Vector3.up).normalized;
								Vector3[] points = new Vector3[]
								{
									player.transform.position + right * 0.5f + _colliderSight.up * 0.3f,
									player.transform.position + right * -0.5f + _colliderSight.up * 0.3f,
									player.transform.position + right * 0.5f - _colliderSight.up * 0.3f,
									player.transform.position + right * -0.5f - _colliderSight.up * 0.3f
								};
								foreach (Vector3 point in points)
								{
									if (!Physics.Raycast(_colliderSight.position, point - _colliderSight.position, out hit, distance, _environmentLayerMask))
									{
										_targetPlayer = player;
										break;
									}
								}
							}
							if (_targetPlayer != null)
							{
								break;
							}
						}
					}
					if (_targetPlayer != null && _status != Status.Attack)
					{
						_currHitIndex = 0;
						_status = Status.Attack;
						_currRunDistance = 0f;
						_lastTimeRest = Time.time - _restTime;
						_mobView.SetWalk(false);
						MoveStatus = MobMoveStatus.None;
						_navMeshAgent.speed = _runSpeed;
					}
				}
				else
				{
					_targetPlayer = null;
					if (_status == Status.Attack)
					{
						_status = Status.Engage;
						_navMeshAgent.SetDestination(_patrolPoints[_patrolIndex].position);
						_navMeshAgent.speed = _walkSpeed;
					}
				}
			}
			switch (_status)
			{
				case Status.Walk:
				case Status.Engage:
					UpdatePatrol();
					break;
				case Status.Attack:
					UpdateAttack();
					break;
			}
		}

		private void UpdatePatrol()
		{
			if (_patrolPoints.Length == 0)
			{
				return;
			}
			if (Vector3.Distance(_navMeshAgent.transform.position.Flatten(), _patrolPoints[_patrolIndex].position.Flatten()) < 0.3f)
			{
				_patrolIndex++;
				if (_patrolIndex >= _patrolPoints.Length)
				{
					_patrolIndex = 0;
				}
				_mobView.SetWalk(false);
				MoveStatus = MobMoveStatus.None;
				_navMeshAgent.updateRotation = false;
				_navMeshAgent.SetDestination(_navMeshAgent.transform.position);
				_currWalkDistance = 0f;
				_lastTimeRest = Time.time - _restTime;
			}
			if (Time.time - _lastTimeRest < _restTime)
			{
				return;
			}
			if (MoveStatus == MobMoveStatus.None)
			{
				_currHitIndex = 0;
				_mobView.SetWalk(true);
				_mobView.SetWalkSpeed(_walkSpeed);
				MoveStatus = MobMoveStatus.Walking;
				_navMeshAgent.updateRotation = true;
				_navMeshAgent.SetDestination(_patrolPoints[_patrolIndex].position);
			}
			_currWalkDistance += Vector3.Distance(transform.position, _prevPosition);
			_prevPosition = transform.position;
			if (_currWalkDistance >= _maxWalkDistance)
			{
				_mobView.SetWalk(false);
				MoveStatus = MobMoveStatus.None;
				_navMeshAgent.updateRotation = false;
				_navMeshAgent.SetDestination(_navMeshAgent.transform.position);
				_currWalkDistance = 0f;
				_lastTimeRest = Time.time;
			}
		}

		private void UpdateAttack()
		{
			if (_targetPlayer == null || _targetPlayer.isDie)
			{
				_targetPlayer = null;
				MoveStatus = MobMoveStatus.None;
				_status = Status.Engage;
				_currHitIndex = 0;
				return;
			}
			if (Vector3.Distance(transform.position.Flatten(), _targetPlayer.transform.position.Flatten()) < 0.5f)
			{
				if (MoveStatus != MobMoveStatus.None)
				{
					_mobView.SetWalk(false);
					MoveStatus = MobMoveStatus.None;
					_currRunDistance = 0f;
					_lastTimeRest = Time.time - 1f;
					_navMeshAgent.SetDestination(_navMeshAgent.transform.position);
				}
				if (_attackTimer > (_currHitIndex == 0 ? _attackDelayFirstHit : _attackDelay))
				{
					_attackTimer = 0f;
					_targetPlayer.PlayerHit(_attackDamage, transform, _hitSound, _killSound, PrefabGenerator.PrefabType.DeadBody_Poop, "PrototypeMonster", Id);
					_currHitIndex++;
				}
				else
				{
					_attackTimer += Time.deltaTime;
				}
			}
			if (MoveStatus == MobMoveStatus.None && Time.time - _lastTimeRest >= _restTime)
			{
				_mobView.SetWalk(true);
				_mobView.SetWalkSpeed(_runSpeed);
				MoveStatus = MobMoveStatus.Running;
			}
			if (MoveStatus == MobMoveStatus.None)
			{
				return;
			}
			transform.rotation = Quaternion.LookRotation((_targetPlayer.transform.position - transform.position).Flatten().normalized);
			_navMeshAgent.SetDestination(_targetPlayer.transform.position);
			_currRunDistance += Vector3.Distance(transform.position, _prevPosition);
			_prevPosition = transform.position;
			if (_currRunDistance >= _maxRunDistance)
			{
				_mobView.SetWalk(false);
				MoveStatus = MobMoveStatus.None;
				_currRunDistance = 0f;
				_lastTimeRest = Time.time;
				_navMeshAgent.SetDestination(_navMeshAgent.transform.position);
			}
		}

		private void HandleMoveStatusChanged()
		{
			switch (MoveStatus)
			{
				case MobMoveStatus.None:
					_mobView.StopSoundWalk();
					break;
				case MobMoveStatus.Walking:
					_mobView.PlaySoundWalk();
					break;
				case MobMoveStatus.Running:
					_mobView.PlaySoundRun();
					break;
			}
		}

		private void OnDrawGizmos()
		{
			Gizmos.color = Color.red;
			Gizmos.DrawWireSphere(_colliderSight.position + _colliderSight.forward * _sightRange * 0.75f, _sightRange);
			Gizmos.color = Color.yellow;
			Gizmos.DrawWireSphere(_colliderNotice.position, _noticeRange);
		}

		public void StateAuthorityChanged()
		{
			if (Runner.GameMode == GameMode.Shared && HasStateAuthority)
			{
				MoveStatus = MobMoveStatus.None;
				_status = Status.Walk;
				_mobView.SetWalk(false);
			}
		}

	}
}
