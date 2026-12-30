using Fusion;
using UnityEngine;
using UnityEngine.AI;

namespace AnimalCompany.PrototypeOne
{
	public class MobControllerDog : NetworkBehaviour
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

		private const float PLAYER_NOISE_THRESHOLD = 0.4f;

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
		private float _sightRange = 5f;

		[SerializeField]
		private float _noticeRange = 30f;

		[SerializeField]
		private float _attackRange = 1f;

		private int _attackDamage = 20;

		private float _attackDelay = 0.2f;

		private float _attackTimer;

		[SerializeField]
		private float _walkSpeed = 2f;

		[SerializeField]
		private float _runSpeed = 4f;

		[SerializeField]
		private float _maxWalkDistance = 7f;

		[SerializeField]
		private float _maxRunDistance = 10f;

		[SerializeField]
		private float _restTime = 5f;

		private Vector3 _prevPosition;

		private float _currWalkDistance;

		private float _currRunDistance;

		private float _currRestTime = 5f;

		[SerializeField]
		private NetPlayer _targetPlayer;

		private Vector3 _targetPosition;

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
			if (!Object.HasStateAuthority)
			{
				return;
			}
			if (_status == Status.Walk)
			{
				Collider[] colliders = Physics.OverlapSphere(_colliderNotice.position, _noticeRange, _playerLayerMask);
				foreach (Collider collider in colliders)
				{
					if (collider.gameObject.TryGetComponent(out NetPlayer player))
					{
						_status = Status.Engage;
						_targetPlayer = player;
						_mobView.PlaySoundNotice();
						break;
					}
				}
			}
			else if (_status == Status.Engage || _status == Status.Attack)
			{
				Collider[] colliders = Physics.OverlapSphere(_colliderSight.position, _sightRange, _playerLayerMask);
				if (colliders.Length > 0)
				{
					foreach (Collider collider in colliders)
					{
						if (collider.gameObject.TryGetComponent(out NetPlayer player))
						{
							_targetPlayer = player;
							if (player.playerVolume > PLAYER_NOISE_THRESHOLD)
							{
								_targetPosition = _targetPlayer.transform.position;
								_status = Status.Attack;
								_currRunDistance = 0f;
								_currRestTime = 0f;
								_mobView.SetWalk(true);
								MoveStatus = MobMoveStatus.Running;
								_navMeshAgent.updateRotation = true;
								_navMeshAgent.speed = _runSpeed;
								_navMeshAgent.SetDestination(_targetPosition);
							}
						}
					}
				}
				else
				{
					_targetPlayer = null;
					if (_status == Status.Attack)
					{
						_status = Status.Engage;
						_currRunDistance = 0f;
						_currRestTime = 0f;
						_mobView.SetWalk(false);
						MoveStatus = MobMoveStatus.None;
						_navMeshAgent.speed = _runSpeed;
						_navMeshAgent.SetDestination(transform.position);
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
			AttackPlayer();
		}

		private void UpdatePatrol()
		{
			if (_patrolPoints.Length == 0)
			{
				return;
			}
			if (Vector3.Distance(_navMeshAgent.transform.position.Flatten(), _patrolPoints[_patrolIndex].position.Flatten()) < 0.1f)
			{
				_patrolIndex++;
				if (_patrolIndex >= _patrolPoints.Length)
				{
					_patrolIndex = 0;
				}
				_mobView.SetWalk(false);
				MoveStatus = MobMoveStatus.None;
				_navMeshAgent.updateRotation = true;
				_navMeshAgent.SetDestination(_navMeshAgent.transform.position);
				_currWalkDistance = 0f;
				_currRestTime = _restTime;
			}
			if (_currRestTime > 0f)
			{
				_currRestTime -= Time.deltaTime;
				return;
			}
			if (!_mobView.isWalking)
			{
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
				_navMeshAgent.updateRotation = true;
				_navMeshAgent.SetDestination(_navMeshAgent.transform.position);
				_currWalkDistance = 0f;
				_currRestTime = _restTime;
			}
		}

		private void UpdateAttack()
		{
			if (_targetPlayer == null)
			{
				_status = Status.Engage;
				return;
			}
			if (_currRestTime >= 0f)
			{
				_currRestTime -= Time.deltaTime;
				return;
			}
			if (Vector3.Distance(transform.position.Flatten(), _targetPosition.Flatten()) < 0.1f)
			{
				_navMeshAgent.updateRotation = true;
				_currWalkDistance = 0f;
				_currRunDistance = 0f;
				_status = Status.Engage;
			}
			if (!_mobView.isWalking)
			{
				_mobView.SetWalk(true);
				_mobView.SetWalkSpeed(_runSpeed);
				MoveStatus = MobMoveStatus.Running;
			}
			transform.rotation = Quaternion.LookRotation((_targetPosition - transform.position).Flatten().normalized);
			_navMeshAgent.SetDestination(_targetPosition);
			_currRunDistance += Vector3.Distance(transform.position, _prevPosition);
			_prevPosition = transform.position;
			if (_currRunDistance >= _maxRunDistance)
			{
				_mobView.SetWalk(false);
				MoveStatus = MobMoveStatus.None;
				_currRunDistance = 0f;
				_currRestTime = _restTime;
				_navMeshAgent.SetDestination(_navMeshAgent.transform.position);
			}
			if (Vector3.Distance(transform.position.Flatten(), _targetPosition.Flatten()) < 0.1f)
			{
				_mobView.SetWalk(false);
				MoveStatus = MobMoveStatus.None;
				_currRunDistance = 0f;
				_currRestTime = _restTime;
				_navMeshAgent.SetDestination(_navMeshAgent.transform.position);
			}
		}

		private void AttackPlayer()
		{
			if (_targetPlayer == null)
			{
				return;
			}
			if (Vector3.Distance(transform.position.Flatten(), _targetPlayer.transform.position.Flatten()) < _attackRange)
			{
				if (_attackTimer > _attackDelay)
				{
					_attackTimer = 0f;
					_targetPlayer.PlayerHit(_attackDamage, transform, _hitSound, _killSound, "PrototypeMonsterDog", Id);
				}
				else
				{
					_attackTimer += Time.deltaTime;
				}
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
			Gizmos.DrawWireSphere(_colliderSight.position, _sightRange);
			Gizmos.color = Color.yellow;
			Gizmos.DrawWireSphere(_colliderNotice.position, _noticeRange);
		}

	}
}
