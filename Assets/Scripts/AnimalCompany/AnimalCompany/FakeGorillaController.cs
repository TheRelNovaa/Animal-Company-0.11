using System.Linq;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class FakeGorillaController : MobController
	{
		public class BounceRequest
		{
			public bool isRequested;

			public float timeRequested;

			public float timeToBounce = 0.2f;

			public Vector3 hitPosition;

			public Vector3 hitNormal;

			public bool ShouldPerformBounce()
			{
				if (!isRequested || Time.time - timeRequested < timeToBounce)
				{
					return false;
				}
				isRequested = false;
				return true;
			}
		}

		public enum Phase
		{
			Spawned = 0,
			Roaming = 1,
			Awared = 2,
			ChasingLoot = 3,
			ChasingPlayer = 4,
			Searching = 5,
			Die = 6
		}

		private static readonly Vector2 BOUNCE_FORCE = new Vector2(0.5f, 2f);

		private const float MIN_JUMP_HEIGHT = 0f;

		private const float MAX_JUMP_HEIGHT = 3f;

		private const float MAX_MAGNITUDE = 48f;

		private const float TIME_TO_REACH_TARGET = 50f;

		private const int MAX_PLAYER_TRACKED = 8;

		private const float TIME_TO_LOSE_ANGRY = 10f;

		private static readonly Vector2 TIME_TO_GET_ANGRY_WITH_LOOT = new Vector2(1f, 3f);

		private static readonly Vector2 TIME_TO_GET_ANGRY_WITHOUT_LOOT = new Vector2(4f, 10f);

		private const float DISTANCE_TO_CHASE_PLAYER = 30f;

		[SerializeField]
		[Header("Fake Gorilla Controller")]
		[Space(10f)]
		private Collider _bodyCollider;

		[SerializeField]
		private SphereCollider _contactCollider;

		[SerializeField]
		private Collider[] _childColliders;

		[SerializeField]
		private Rigidbody _rigidbody;

		[SerializeField]
		private Transform _centerPoint;

		[Header("Fake GorillaView")]
		[SerializeField]
		[Space(5f)]
		private FakeGorillaView _fakeGorillaView;

		[SerializeField]
		private Transform[] _armTargetTransforms;

		private List<RaycastHit> _contactPoints = new List<RaycastHit>(8);

		private BounceRequest[] _bounceRequests = new BounceRequest[2];

		private Vector3 _forceHit;

		[OnChangedRender("HandlePhaseChanged")]
		[Networked]
		public Phase phase { get; private set; }

		[Networked]
		public Color playerColor { get; private set; }

		[Networked]
		public Vector3 positionAngry { get; private set; }

		public float RADIUS_BODY => ((SphereCollider)_bodyCollider).radius;

		public float RADIUS_ARM_RANGE => _contactCollider.radius;

		private float _timeToLoseAnger => Runner.DeltaTime / TIME_TO_LOSE_ANGRY;

		[Networked]
		[UnitySerializeField]
		[Capacity(8)]
		private NetworkDictionary<uint, float> _angerMetersByPlayerId => default;

		private Vector3 _attackPosition => _viewPoint.position;

		private bool _isMad => phase == Phase.ChasingLoot || phase == Phase.ChasingPlayer || phase == Phase.Searching;

		[ContextMenu("GetChildColliders")]
		public void GetChildColliders()
		{
			_childColliders = GetComponentsInChildren<Collider>(true);
		}

		private void Awake()
		{
			for (int i = 0; i < _childColliders.Length; i++)
			{
				Physics.IgnoreCollision(_contactCollider, _childColliders[i]);
			}
			_bounceRequests = new BounceRequest[2];
			for (int i = 0; i < _bounceRequests.Length; i++)
			{
				_bounceRequests[i] = new BounceRequest();
			}
		}

		public override void Setup()
		{
			base.Setup();
			if (HasStateAuthority)
			{
				SetRoaming();
				CalculatePathToCurrentNode();
				playerColor = UnityEngine.Random.ColorHSV(0f, 1f, 0.5f, 1f, 0.5f, 0.8f);
			}
			_fakeGorillaView.SetupAvatar(playerColor, _isMad);
			HandlePhaseChanged();
		}

		public override void RPC_Hit(int damage)
		{
			base.RPC_Hit(damage);
			if (!HasStateAuthority || health < 1)
			{
				return;
			}
			List<NetPlayer> players = this.GetPlayersInRange(_viewPoint.position, _mobData.viewDistance[1]);
			players.Sort((a, b) => Vector3.Distance(a.transform.position, _viewPoint.position).CompareTo(Vector3.Distance(b.transform.position, _viewPoint.position)));
			NetPlayer closestPlayer = players.FirstOrDefault(player => !player.isDie);
			if (closestPlayer != null)
			{
				SetChasingPlayer(closestPlayer);
			}
		}

		public override void Hit(int damage, Vector3 position, RandomSFX hitSound, RandomSFX killSound, Vector3 force, string hitName, NetworkBehaviourId source)
		{
			RPC_Hit(damage);
			_forceHit = force;
		}

		protected override void HandleRevive()
		{
			base.HandleRevive();
			_fakeGorillaView.SetRevive();
			if (HasStateAuthority)
			{
				SetRoaming();
			}
		}

		protected override void HandleDie()
		{
			_fakeGorillaView.SetDie(_forceHit);
			base.HandleDie();
			if (HasStateAuthority)
			{
				phase = Phase.Die;
			}
		}

		private void HandlePhaseChanged()
		{
			switch (phase)
			{
				case Phase.ChasingLoot:
				case Phase.ChasingPlayer:
				case Phase.Searching:
					_mobView.SetRun();
					break;
				case Phase.Roaming:
				case Phase.Awared:
					_mobView.SetWalk();
					break;
			}
			if (!isDie)
			{
				_fakeGorillaView.SetMad(_isMad);
			}
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (isDie)
			{
				return;
			}
			foreach (KeyValuePair<uint, float> angerMeterByPlayer in _angerMetersByPlayerId)
			{
				_angerMetersByPlayerId.Set(angerMeterByPlayer.Key, angerMeterByPlayer.Value - _timeToLoseAnger);
			}
			switch (phase)
			{
				case Phase.Roaming:
					UpdateRoaming();
					break;
				case Phase.Awared:
					UpdateAwared();
					break;
				case Phase.ChasingLoot:
					UpdateChasingLoot();
					break;
				case Phase.ChasingPlayer:
					UpdateChasingPlayer();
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

		private void UpdateGorillaMoveToTarget(Vector3 targetPosition, float forceToTarget = 0f)
		{
			for (int i = 0; i < 2; i++)
			{
				if (_bounceRequests[i].ShouldPerformBounce())
				{
					ApplyBounceForce(targetPosition, _bounceRequests[i].hitPosition, _bounceRequests[i].hitNormal);
				}
			}
			MobDetectionUtil.GetContactPoints(ref _contactPoints, _contactCollider, _centerPoint.position, _centerPoint.rotation, RADIUS_BODY, LayerManager.environmentLayer);
			Vector3 direction = targetPosition - _centerPoint.position;
			if (_contactPoints.Count < 1)
			{
				if (Physics.Raycast(_centerPoint.position, direction, out RaycastHit hit, _contactCollider.radius, LayerManager.environmentLayer))
				{
					RequestMoveToTarget(hit.point, hit.normal, targetPosition);
				}
			}
			else
			{
				Vector3 averagePoint = Vector3.zero;
				Vector3 averageNormal = Vector3.zero;
				foreach (RaycastHit contactPoint in _contactPoints)
				{
					averagePoint += contactPoint.point;
					averageNormal += contactPoint.normal;
				}
				averagePoint /= _contactPoints.Count;
				RequestMoveToTarget(averagePoint, averageNormal.normalized, targetPosition);
			}
			Vector3 velocity = _rigidbody.velocity;
			float force = forceToTarget;
			if (!Physics.Raycast(transform.position, Vector3.down, out _, 6f, LayerManager.environmentLayer))
			{
				force += 2f;
			}
			Debug.DrawLine(transform.position, transform.position - Vector3.up * 6f);
			_rigidbody.velocity = velocity + direction.Flatten() * force * deltaTime;
			Vector3 lookDirection = direction.Flatten().normalized;
			float angle = Vector3.Angle(lookDirection, transform.forward);
			transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDirection), _mobData.steeringSpeed / angle * Time.deltaTime);
		}

		private void RequestMoveToTarget(Vector3 hitPosition, Vector3 hitNormal, Vector3 targetPosition)
		{
			Vector3 direction = (targetPosition - _centerPoint.position).normalized;
			int armIndex = Vector3.Dot(direction, _centerPoint.right) >= 0f ? 1 : 0;
			if (_bounceRequests[armIndex].isRequested)
			{
				return;
			}
			_bounceRequests[armIndex].isRequested = true;
			_bounceRequests[armIndex].timeRequested = Time.time;
			_bounceRequests[armIndex].hitPosition = hitPosition;
			_bounceRequests[armIndex].hitNormal = hitNormal;
			_bounceRequests[armIndex].timeToBounce = Vector3.Distance(_armTargetTransforms[armIndex].position, targetPosition) / TIME_TO_REACH_TARGET;
		}

		private void ApplyBounceForce(Vector3 targetPosition, Vector3 hitPosition, Vector3 hitNormal)
		{
			RaycastHit hit;
			bool foundPath = true;
			if (Physics.Linecast(_centerPoint.position, targetPosition, out hit, LayerManager.environmentLayer))
			{
				foundPath = false;
				for (int i = 0; i < 5; i++)
				{
					Vector3 candidate = targetPosition;
					switch (i)
					{
						case 0:
							candidate = targetPosition + _centerPoint.up;
							break;
						case 1:
							candidate = targetPosition + _centerPoint.right + _centerPoint.up * 0.3f;
							break;
						case 2:
							candidate = targetPosition - _centerPoint.right + _centerPoint.up * 0.3f;
							break;
						case 3:
							candidate = targetPosition + _centerPoint.forward + _centerPoint.up * 0.3f;
							break;
						case 4:
							candidate = targetPosition - _centerPoint.forward + _centerPoint.up * 0.3f;
							break;
					}
					if (Physics.Linecast(candidate, targetPosition, out hit, LayerManager.environmentLayer))
					{
						foundPath = true;
						targetPosition = candidate;
						break;
					}
				}
			}
			Vector3 offset = targetPosition - _centerPoint.position;
			Vector3 direction = offset.normalized;
			float jumpHeight = offset.y + 1f;
			bool isGrounded = Physics.Raycast(transform.position, Vector3.down, out hit, 6f, LayerManager.environmentLayer);
			if (offset.y > 0f && !isGrounded)
			{
				jumpHeight += 3f;
			}
			jumpHeight = Mathf.Clamp(jumpHeight, MIN_JUMP_HEIGHT, MAX_JUMP_HEIGHT);
			float jumpVelocity = Mathf.Sqrt(2f * Mathf.Abs(jumpHeight * Physics.gravity.y));
			float speed = navAgentSpeed;
			float sideForce;
			if (offset.y <= -1f)
			{
				sideForce = foundPath ? 1f : 0.6f;
			}
			else
			{
				sideForce = offset.y > 3f ? 3f : 1f;
			}
			Vector3 velocity = new Vector3(direction.x * speed, jumpVelocity, direction.z * speed);
			velocity += _centerPoint.right * sideForce * UnityEngine.Random.Range(-1f, 1f);
			velocity += hitNormal * UnityEngine.Random.Range(BOUNCE_FORCE.x, BOUNCE_FORCE.y);
			float dot = Vector3.Dot(hitNormal, velocity);
			if (dot < 0f)
			{
				velocity += hitNormal * (dot * -2f);
			}
			_rigidbody.velocity = velocity;
		}

		private void SetRoaming()
		{
			phase = Phase.Roaming;
			SetTargetPlayer(null);
			SetupNavMeshValues(true, _mobData.walkSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			SetRoamingTarget(true);
			viewDistanceIndex = 0;
		}

		public override void UpdateRoaming()
		{
			if (!this.TryGetPlayersBySight(ref _playersInSight))
			{
				base.UpdateRoaming();
				UpdateRoamingPath();
				UpdateGorillaMoveToTarget(_targetPosition);
				return;
			}
			SetAwared(_playersInSight);
		}

		private void SetAwared(List<NetPlayer> players)
		{
			phase = Phase.Awared;
			SetTargetPlayer(null);
			SetupNavMeshValues(true, _mobData.walkSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			foreach (NetPlayer player in players)
			{
				if (player.isDie)
				{
					continue;
				}
				uint playerId = player.Object.Id.Raw;
				if (_angerMetersByPlayerId.Count < MAX_PLAYER_TRACKED && !_angerMetersByPlayerId.ContainsKey(playerId))
				{
					_angerMetersByPlayerId.Add(playerId, 0f);
				}
			}
			viewDistanceIndex = 1;
		}

		private bool IsPlayerHoldingLoot(NetPlayer player)
		{
			for (int i = 0; i < 2; i++)
			{
				GrabbableItem item = player.anchors[i].grabbableItem;
				if (item != null && (item.itemData.type & ItemData.Type.Loot) != 0)
				{
					return true;
				}
			}
			return false;
		}

		private void UpdateAwared()
		{
			List<NetPlayer> players = this.GetPlayersInRange(_viewPoint.position, _mobData.viewDistance[1]);
			if (players.Count == 0)
			{
				SetRoaming();
				return;
			}
			List<uint> playerIdsToRemove = new List<uint>();
			foreach (KeyValuePair<uint, float> angerMeterByPlayer in _angerMetersByPlayerId)
			{
				if (!NetPlayer.TryGetPlayerByID(angerMeterByPlayer.Key, out NetPlayer player) || angerMeterByPlayer.Value <= 0f || player.isDie)
				{
					playerIdsToRemove.Add(angerMeterByPlayer.Key);
				}
			}
			foreach (uint playerId in playerIdsToRemove)
			{
				_angerMetersByPlayerId.Remove(playerId);
			}
			foreach (NetPlayer player in players)
			{
				if (!player.isDie && !_angerMetersByPlayerId.ContainsKey(player.Object.Id.Raw))
				{
					_angerMetersByPlayerId.Add(player.Object.Id.Raw, 0.15f);
				}
			}
			foreach (KeyValuePair<uint, float> angerMeterByPlayer in _angerMetersByPlayerId)
			{
				if (!NetPlayer.TryGetPlayerByID(angerMeterByPlayer.Key, out NetPlayer player))
				{
					continue;
				}
				bool isHoldingLoot = IsPlayerHoldingLoot(player);
				Vector2 timeToGetAngry = isHoldingLoot ? TIME_TO_GET_ANGRY_WITH_LOOT : TIME_TO_GET_ANGRY_WITHOUT_LOOT;
				float anger = angerMeterByPlayer.Value + Runner.DeltaTime / UnityEngine.Random.Range(timeToGetAngry.x, timeToGetAngry.y) + _timeToLoseAnger;
				_angerMetersByPlayerId.Set(angerMeterByPlayer.Key, anger);
				if (anger >= _mobData.angerMeterToAttack)
				{
					if (isHoldingLoot)
					{
						SetChasingLoot(player);
					}
					else
					{
						SetChasingPlayer(player);
					}
					return;
				}
			}
			base.UpdateRoaming();
			UpdateRoamingPath();
			UpdateGorillaMoveToTarget(_targetPosition);
		}

		private void SetChasingLoot(NetPlayer player)
		{
			SetChasing(player);
			phase = Phase.ChasingLoot;
			_isChangeTargetPlayerRandomlyWhenLost = false;
		}

		private void SetChasingPlayer(NetPlayer player)
		{
			SetChasing(player);
			phase = Phase.ChasingPlayer;
			_isChangeTargetPlayerRandomlyWhenLost = true;
		}

		private void SetChasing(NetPlayer player)
		{
			SetTargetPlayer(player);
			SetupNavMeshValues(true, _mobData.runSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			_targetPosition = player.transform.position;
			_timerAttackInterval = _mobData.attackSpeed;
			_timerToChasing = 0f;
			positionAngry = player.transform.position;
			viewDistanceIndex = 1;
		}

		protected override void UpdateChasing()
		{
			base.UpdateChasing();
			_timerAttackInterval += Runner.DeltaTime;
			if (_timerAttackInterval >= _mobData.attackSpeed)
			{
				foreach (NetPlayer player in this.GetPlayersInRange(_viewPoint.position, _mobData.attackRange))
				{
					if (!player.isDie)
					{
						_timerAttackInterval = 0f;
						targetPlayer.PlayerHit(_mobData.attackDamage, transform, _mobData.hitSFX, _mobData.killSFX, _mobData.monsterName, Id);
					}
				}
			}
			if (targetPlayer == null)
			{
				_timerToChasing += Runner.DeltaTime;
				if (_timerToChasing >= _mobData.timeChasing)
				{
					SetRoaming();
					return;
				}
				if (Vector3.Distance(_viewPoint.position, _targetPosition) < _mobData.searchPrecision[0] && _timerToChasing >= _mobData.timeSearching)
				{
					SetSearching();
				}
			}
			UpdateGorillaMoveToTarget(_targetPosition, 5f);
		}

		private void UpdateChasingLoot()
		{
			if (targetPlayer != null)
			{
				if (targetPlayer.isDie || (!IsPlayerHoldingLoot(targetPlayer) && MobDetectionUtil.IsTargetInLineOfSight(_viewPoint.position, targetPlayer.transform.position)))
				{
					_angerMetersByPlayerId.Clear();
					SetRoaming();
					return;
				}
			}
			UpdateChasing();
		}

		private void UpdateChasingPlayer()
		{
			UpdateChasing();
			if (Vector3.Distance(positionAngry, transform.position) > DISTANCE_TO_CHASE_PLAYER)
			{
				_angerMetersByPlayerId.Clear();
				SetRoaming();
			}
		}

		private void SetSearching()
		{
			phase = Phase.Searching;
			_timerToSearching = 0f;
			SetupNavMeshValues(true, _mobData.runSpeed[0], _mobData.searchPrecision[0], _mobData.searchWidth[0]);
			SetRoamingTarget(_targetPosition);
			viewDistanceIndex = 1;
		}

		private void UpdateSearching()
		{
			_timerToSearching += Runner.DeltaTime;
			if (_timerToSearching >= _mobData.timeSearching)
			{
				SetRoaming();
				return;
			}
			if (this.TryGetPlayersBySight(ref _playersInSight))
			{
				if (_isChangeTargetPlayerRandomlyWhenLost)
				{
					SetChasingPlayer(_playersInSight[UnityEngine.Random.Range(0, _playersInSight.Count)]);
					return;
				}
				if (_playersInSight.Contains(targetPlayer))
				{
					SetChasingLoot(targetPlayer);
					return;
				}
			}
			base.UpdateRoaming();
			UpdateRoamingPath();
			UpdateGorillaMoveToTarget(_targetPosition);
		}

		protected override void OnDrawGizmos()
		{
			base.OnDrawGizmos();
			Gizmos.color = ColorManager.attackRangeColor;
			Gizmos.DrawWireSphere(_viewPoint.position, _mobData.attackRange);
			Gizmos.color = new Color(1f, 0.5f, 0f, 1f);
			Gizmos.DrawWireSphere(_centerPoint.position, RADIUS_BODY);
			Gizmos.color = Color.yellow;
			Gizmos.DrawWireSphere(_centerPoint.position, _contactCollider.radius);
			if (_contactPoints != null && _contactPoints.Count > 0)
			{
				Gizmos.color = Color.green;
				foreach (RaycastHit contactPoint in _contactPoints)
				{
					Gizmos.DrawSphere(contactPoint.point, 0.1f);
				}
			}
			if (Application.isPlaying)
			{
				Gizmos.color = Color.red;
				Gizmos.DrawWireSphere(_targetPosition, 0.2f);
				Gizmos.DrawSphere(_targetPosition, 0.15f);
				Gizmos.DrawLine(_centerPoint.position, _targetPosition);
			}
			if (_navMeshPath != null)
			{
				Gizmos.color = Color.red;
				foreach (Vector3 corner in _navMeshPath.corners)
				{
					Gizmos.DrawSphere(corner, 0.1f);
				}
			}
		}

	}
}
