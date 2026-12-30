using System.Linq;
using System;
using System.Collections.Generic;
using AnimalCompany.GameGen;
using Fusion;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class MobController : NetworkBehaviour, IDamageable, IStateAuthorityChanged, IGenMobSpawnable
	{
		private const float TIME_TO_CHANGE_TARGET_NODE = 60f;

		private const float DIST_TO_CORNER = 1.5f;

		private const float DIST_TO_CORNER_SQR = 2.25f;

		public static Action<MobController, bool> onMobDie;

		protected float _timerHoldAtNavPoint;

		protected float _timePastSinceLastNavPointChanged;

		protected bool _isHoldAtNavPoint;

		protected bool _isHoldAtNavPointChanged;

		[Header("References")]
		[SerializeField]
		protected MobData _mobData;

		[SerializeField]
		protected MobView _mobView;

		[SerializeField]
		protected Transform _viewPoint;

		[SerializeField]
		protected Transform _hearingPoint;

		protected int viewDistanceIndex;

		[SerializeField]
		[Header("NavMeshAgent")]
		protected NavMeshAgent _navMeshAgent;

		[SerializeField]
		protected bool _isFlying;

		[SerializeField]
		protected bool _isChangeTargetPlayerRandomlyWhenLost = true;

		protected NavMeshPath _navMeshPath;

		[Header("NavZone")]
		public int zoneId;

		[SerializeField]
		private NavZone? _navZone;

		[SerializeField]
		private NavZone _navZoneInspector;

		private List<NavPoint> visitedPoints = new List<NavPoint>();

		private List<NavPoint> unvisitedPoints = new List<NavPoint>();

		[SerializeField]
		private NavPoint _nodeCurrent;

		[SerializeField]
		private NavPoint _nodeNext;

		[SerializeField]
		[Header("Target")]
		private NetPlayer _targetPlayer;

		protected List<NetPlayer> _playersInSight = new List<NetPlayer>(8);

		[Header("VFX")]
		[SerializeField]
		private bool _disableViewWhenDie = true;

		private List<NavPoint> _pointsInRange = new List<NavPoint>();

		private const float DEBUG_THRESHOLD = 0.2f;

		private float _timeUpdateStart;

		protected Action<string> _onUpdateFinish;

		private bool _isInitialized;

		private static HashSet<MobController> _spawnedMobs = new HashSet<MobController>();

		[Networked]
		[OnChangedRender("HandleIsDieChanged")]
		public bool isDie { get; set; }

		[Networked]
		private TickTimer _timerRevive { get; set; }

		[Networked]
		public int health { get; set; }

		[Networked]
		public float angerMeter { get; set; }

		[Networked]
		public float navAgentSpeed { get; set; }

		[Networked]
		public float navAgentAngularSpeed { get; set; }

		[Networked]
		public float searchPrecision { get; set; }

		[Networked]
		public float searchWidth { get; set; }

		[Networked]
		public int targetPlayerID { get; set; }

		[Networked]
		public float _timerToChasing { get; set; }

		[Networked]
		public float _timerToSearching { get; set; }

		[Networked]
		public float _timerAttackInterval { get; set; }

		public MobData data => _mobData;

		public MobView view => _mobView;

		public Transform viewPoint => _viewPoint;

		public Transform hearingPoint => _hearingPoint;

		public float viewDistance => _mobData.viewDistance[viewDistanceIndex];

		public NavZone navZone
		{
			get
			{
				if (!_navZone.HasValue)
				{
					if (!GlobalNavZones.TryGetNavZone(zoneId, out NavZone zone))
					{
						Log.Error(string.Format("Mob Controller is unable to find a NavZone for ID{0}. We don't really handle this rn. PLZ FIX IMMEDIATLY", zoneId));
					}
					else
					{
						_navZone = zone;
					}
				}
				_navZoneInspector = _navZone.Value;
				return _navZone.Value;
			}
		}

		public NetPlayer targetPlayer => _targetPlayer;

		[Networked]
		public Vector3 _targetPosition { get; set; }

		protected Dictionary<uint, NetPlayer> _spawnedPlayers => NetPlayer.spawnedPlayers;

		protected float deltaTime => Runner.DeltaTime;

		protected bool _updateValid => !isDie;

		public static IEnumerable<MobController> spawnedMobs => _spawnedMobs;

		public void GenGraphSetup(int navZone)
		{
			zoneId = navZone;
		}

		private void OnUpdateFinish(string phase)
		{
			if (GameManager.isDebug)
			{
				float duration = (Time.realtimeSinceStartup - _timeUpdateStart) * 1000f;
				if (duration > DEBUG_THRESHOLD)
				{
					Debug.LogWarning("[Perf][" + name + "] Update (" + phase + "): " + duration.ToString("N2") + " ms");
				}
			}
		}

		private void Awake()
		{
			NetworkManager.onPlayerLeft += HandlePlayerLeft;
		}

		private void OnDestroy()
		{
			NetworkManager.onPlayerLeft -= HandlePlayerLeft;
			_spawnedMobs.Remove(this);
		}

		public virtual void HandlePlayerLeft(PlayerRef player)
		{
			if (Runner != null && Runner.Exists(Object) && HasStateAuthority && player.PlayerId == targetPlayerID)
			{
				SetTargetPlayer(null);
			}
		}

		public override void Spawned()
		{
			base.Spawned();
			try
			{
				Setup();
			}
			catch (Exception exception)
			{
				Log.Error("Error setting up MobController", exception);
			}
			if (GameManager.isDebug)
			{
				_onUpdateFinish = OnUpdateFinish;
			}
			_spawnedMobs.Add(this);
		}

		public override void Despawned(NetworkRunner runner, bool hasState)
		{
			base.Despawned(runner, hasState);
			if (GameManager.isDebug)
			{
				_onUpdateFinish = null;
			}
			_spawnedMobs.Remove(this);
		}

		public virtual void Setup()
		{
			if (_isInitialized)
			{
				return;
			}
			if (HasStateAuthority)
			{
				isDie = false;
				health = _mobData.health;
				angerMeter = 0f;
				navAgentSpeed = _mobData.walkSpeed[0];
				navAgentAngularSpeed = _mobData.steeringSpeed;
				searchPrecision = _mobData.searchPrecision[0];
				searchWidth = _mobData.searchWidth[0];
			}
			InitializeNavMeshAgent();
			ResetNavMeshAgent();
			_mobView.Setup(this);
			if (navZone.navPoints.Length == 0)
			{
				Log.Error("Mobcontroller has a navZone with no points. It was likely incorrectly instantiated.");
			}
			HandleIsDieChanged();
			_isInitialized = true;
		}

		protected void Respawn(Vector3 position)
		{
			transform.position = position;
			ResetNavMeshAgent();
		}

		private void InitializeNavMeshAgent()
		{
			_navMeshAgent.enabled = HasStateAuthority;
			_navMeshAgent.speed = navAgentSpeed;
			_navMeshAgent.angularSpeed = navAgentAngularSpeed;
		}

		private void ResetNavMeshAgent()
		{
			_navMeshAgent.Warp(transform.position);
			_navMeshAgent.ResetPath();
			_navMeshAgent.velocity = Vector3.zero;
		}

		public override void FixedUpdateNetwork()
		{
			if (isDie && _timerRevive.Expired(Runner))
			{
				isDie = false;
			}
			if (!isDie && GameManager.isDebug)
			{
				_timeUpdateStart = Time.realtimeSinceStartup;
			}
		}

		public virtual void StateAuthorityChanged()
		{
			if (Runner.GameMode != GameMode.Shared)
			{
				return;
			}
			if (HasStateAuthority)
			{
				_nodeCurrent = null;
				_nodeNext = null;
			}
			InitializeNavMeshAgent();
		}

		protected virtual void SetupNavMeshValues(bool isStopped, float speed, float searchPrecision, float searchWidth)
		{
			_navMeshAgent.isStopped = isStopped;
			_navMeshAgent.updatePosition = !isStopped;
			_navMeshAgent.updateRotation = !isStopped;
			SetNavAgentSpeed(speed);
			this.searchPrecision = searchPrecision;
			this.searchWidth = searchWidth;
		}

		protected virtual void SetNavAgentSpeed(float speed)
		{
			navAgentSpeed = speed;
			_navMeshAgent.speed = speed;
		}

		protected virtual void SetNavAgentAngularSpeed(float speed)
		{
			navAgentAngularSpeed = speed;
			_navMeshAgent.angularSpeed = speed;
		}

		protected virtual void HandleIsDieChanged()
		{
			if (!isDie)
			{
				if (_isInitialized)
				{
					HandleRevive();
				}
			}
			else
			{
				HandleDie();
				if (_disableViewWhenDie)
				{
					NetworkVFX.PlayVFXLocal(NetworkVFXType.MeatExplosion_1, transform.position, Quaternion.identity);
				}
			}
			if (_disableViewWhenDie)
			{
				_mobView.gameObject.SetActive(!isDie);
			}
		}

		public void SetDie(bool isDie)
		{
			this.isDie = isDie;
		}

		protected virtual void HandleDie()
		{
			if (HasStateAuthority)
			{
				_timerRevive = TickTimer.CreateFromSeconds(Runner, _mobData.timeRevive);
				_navMeshAgent.ResetPath();
				_navMeshAgent.velocity = Vector3.zero;
			}
			onMobDie?.Invoke(this, HasStateAuthority);
		}

		protected virtual void HandleRevive()
		{
			if (HasStateAuthority)
			{
				_timerRevive = TickTimer.None;
				health = _mobData.health;
				if (_mobData.isRespawnInRandomNavPoint && TryGetRandomNavPoint(out NavPoint navPoint))
				{
					Respawn(navPoint.position);
				}
			}
			_mobView.Initialize();
		}

		private bool TryGetRandomNavPoint(out NavPoint navPoint)
		{
			navPoint = navZone.GetRandomPoint();
			return navPoint != null;
		}

		private void ResetNavPointsVisited()
		{
			visitedPoints.Clear();
			unvisitedPoints.Clear();
			unvisitedPoints.AddRange(navZone.navPoints);
		}

		private bool TryGetRandomNodeInRange(Vector3 position, float range, out NavPoint targetNode)
		{
			targetNode = null;
			_pointsInRange.Clear();
			Collider[] colliders = Physics.OverlapSphere(position, range, LayerManager.navPointLayer);
			for (int i = 0; i < colliders.Length; i++)
			{
				if (colliders[i].TryGetComponent(out NavPoint navPoint) && unvisitedPoints.Contains(navPoint))
				{
					_pointsInRange.Add(navPoint);
				}
			}
			if (_pointsInRange.Count > 0)
			{
				targetNode = _pointsInRange[UnityEngine.Random.Range(0, _pointsInRange.Count)];
			}
			return targetNode != null;
		}

		private NavPoint FindClosestNodeFromPosition(Vector3 position)
		{
			float closestDistance = float.MaxValue;
			NavPoint closestNode = null;
			foreach (NavPoint navPoint in unvisitedPoints)
			{
				float distance = (position - navPoint.position).sqrMagnitude;
				if (distance < closestDistance)
				{
					closestDistance = distance;
					closestNode = navPoint;
				}
			}
			if (closestNode == null)
			{
				closestNode = navZone.GetRandomPoint();
				ResetNavPointsVisited();
			}
			return closestNode;
		}

		private void MarkExploredNodesInRange(Vector3 position, float range)
		{
			Collider[] colliders = Physics.OverlapSphere(position, range, LayerManager.navPointLayer);
			for (int i = 0; i < colliders.Length; i++)
			{
				if (colliders[i].TryGetComponent(out NavPoint navPoint) && unvisitedPoints.Contains(navPoint))
				{
					unvisitedPoints.Remove(navPoint);
					visitedPoints.Add(navPoint);
				}
			}
		}

		public virtual void SetRoamingTarget(bool initialize = false)
		{
			Vector3 position = _nodeCurrent != null ? _nodeCurrent.position : _viewPoint.position;
			if (initialize)
			{
				ResetNavPointsVisited();
				_nodeCurrent = FindClosestNodeFromPosition(_viewPoint.position);
			}
			else
			{
				_nodeCurrent = _nodeNext != null ? _nodeNext : FindClosestNodeFromPosition(_viewPoint.position);
			}
			MarkExploredNodesInRange(_nodeCurrent.position, searchPrecision);
			if (unvisitedPoints.Count == 0)
			{
				ResetNavPointsVisited();
			}
			_nodeNext = FindClosestNodeFromPosition(position);
			HandleTargetNavPointChanged();
		}

		public virtual void SetRoamingTarget(Vector3 position)
		{
			ResetNavPointsVisited();
			_nodeCurrent = FindClosestNodeFromPosition(position);
			MarkExploredNodesInRange(_nodeCurrent.position, searchPrecision);
			_nodeNext = FindClosestNodeFromPosition(_nodeCurrent.position);
			HandleTargetNavPointChanged();
		}

		private void HandleTargetNavPointChanged()
		{
			_navMeshAgent.SetDestination(_nodeCurrent.position);
			if (_isFlying)
			{
				CalculatePathToCurrentNode();
			}
			_timePastSinceLastNavPointChanged = 0f;
		}

		public virtual void UpdateRoaming()
		{
			_timePastSinceLastNavPointChanged += deltaTime;
			if (_timePastSinceLastNavPointChanged > TIME_TO_CHANGE_TARGET_NODE)
			{
				_timePastSinceLastNavPointChanged = 0f;
				SetRoamingTarget();
				if (_isFlying)
				{
					UpdateRoamingPath();
				}
			}
			if (_nodeCurrent == null || _nodeNext == null)
			{
				SetRoamingTarget(true);
			}
			_isHoldAtNavPointChanged = false;
			if (Vector3.Distance(_nodeCurrent.position, _viewPoint.position) >= searchPrecision)
			{
				return;
			}
			if (!_isHoldAtNavPoint)
			{
				_isHoldAtNavPoint = true;
				_isHoldAtNavPointChanged = true;
			}
			_timerHoldAtNavPoint += deltaTime;
			if (_timerHoldAtNavPoint > _mobData.timeHoldAtNavPoint)
			{
				_timerHoldAtNavPoint = 0f;
				_isHoldAtNavPoint = false;
				_isHoldAtNavPointChanged = true;
				SetRoamingTarget();
			}
		}

		public virtual void UpdateRoamingPath()
		{
			if ((transform.position - _targetPosition).sqrMagnitude >= DIST_TO_CORNER_SQR)
			{
				return;
			}
			NavMeshHit hit;
			_navMeshAgent.Warp(transform.position);
			if (!_navMeshAgent.isOnNavMesh && !_navMeshAgent.isOnOffMeshLink)
			{
				if (NavMesh.Raycast(transform.position, transform.position - Vector3.up * 10f, out hit, NavMesh.AllAreas))
				{
					_navMeshAgent.Warp(hit.position);
				}
			}
			if (!_navMeshAgent.isOnNavMesh && !_navMeshAgent.isOnOffMeshLink)
			{
				_navMeshAgent.Warp(_targetPosition);
			}
			if (!_navMeshAgent.isOnNavMesh && !_navMeshAgent.isOnOffMeshLink)
			{
				if (NavMesh.Raycast(_targetPosition, _targetPosition - Vector3.up * 10f, out hit, NavMesh.AllAreas))
				{
					_navMeshAgent.Warp(hit.position);
				}
			}
			if (_navMeshAgent.isOnNavMesh || _navMeshAgent.isOnOffMeshLink)
			{
				CalculatePathToCurrentNode();
				return;
			}
			_targetPosition = _nodeCurrent.position;
		}

		protected virtual void CalculatePathToCurrentNode()
		{
			if (_navMeshPath == null)
			{
				_navMeshPath = new NavMeshPath();
			}
			_navMeshAgent.CalculatePath(_nodeCurrent.position, _navMeshPath);
			Vector3[] corners = _navMeshPath.corners;
			for (int i = 0; i < corners.Length; i++)
			{
				if ((transform.position - corners[i]).sqrMagnitude > DIST_TO_CORNER_SQR)
				{
					_targetPosition = corners[i];
					return;
				}
			}
			_targetPosition = _nodeCurrent.position;
		}

		public virtual void SetTargetPlayer(NetPlayer netPlayer)
		{
			_targetPlayer = netPlayer;
			targetPlayerID = netPlayer != null ? (int)netPlayer.Object.Id.Raw : -1;
		}

		protected virtual void UpdateChasing()
		{
			if (_targetPlayer != null && _targetPlayer.isDie)
			{
				SetTargetPlayer(null);
			}
			if (_targetPlayer == null && targetPlayerID > 0)
			{
				if (!NetPlayer.TryGetPlayerByID((uint)targetPlayerID, out _targetPlayer))
				{
					targetPlayerID = -1;
				}
			}
			this.GetPlayersBySight(ref _playersInSight);
			if (_targetPlayer != null && _playersInSight.Contains(_targetPlayer))
			{
				_timerToChasing = 0f;
			}
			else if (_isChangeTargetPlayerRandomlyWhenLost)
			{
				SetTargetPlayer(_playersInSight.Count < 1 ? null : _playersInSight[UnityEngine.Random.Range(0, _playersInSight.Count)]);
			}
			if (_targetPlayer != null)
			{
				_targetPosition = _targetPlayer.transform.position;
			}
		}

		[Rpc(RpcSources.All, RpcTargets.All)]
		public virtual void RPC_Hit(int damage)
		{
			if (HasStateAuthority)
			{
				health -= damage;
				if (health < 1)
				{
					health = 0;
					isDie = true;
					return;
				}
			}
			_mobView.SetHit();
		}

		public virtual void Hit(int damage, Vector3 position, RandomSFX hitSound, RandomSFX killSound, Vector3 force, string hitName, NetworkBehaviourId source)
		{
			RPC_Hit(damage);
		}

		[Rpc(RpcSources.StateAuthority, RpcTargets.All)]
		protected virtual void RPC_SetViewIdle()
		{
			_mobView.SetIdle();
		}

		[Rpc(RpcSources.StateAuthority, RpcTargets.All)]
		protected virtual void RPC_SetViewWalk(float speed)
		{
			_mobView.SetWalk(speed);
		}

		protected virtual void OnDrawGizmos()
		{
			Gizmos.color = ColorManager.hearingRangeColor;
			Gizmos.DrawWireSphere(_hearingPoint.position, _mobData.hearingDistance);
			Gizmos.color = ColorManager.viewRangeColor;
			Gizmos.DrawLine(_viewPoint.position, _viewPoint.position + _viewPoint.forward * _mobData.viewDistance[0]);
			float halfFov = _mobData.fov * 0.5f;
			Vector3 leftDirection = Quaternion.AngleAxis(-halfFov, Vector3.up) * _viewPoint.forward;
			Vector3 rightDirection = Quaternion.AngleAxis(halfFov, Vector3.up) * _viewPoint.forward;
			Gizmos.DrawLine(_viewPoint.position, _viewPoint.position + leftDirection * _mobData.viewDistance[0]);
			Gizmos.DrawLine(_viewPoint.position, _viewPoint.position + rightDirection * _mobData.viewDistance[0]);
			Gizmos.color = ColorManager.viewPointColor;
			Gizmos.DrawSphere(_viewPoint.position, 0.15f);
			Gizmos.color = ColorManager.navMeshDestinationColor;
			Gizmos.DrawSphere(_navMeshAgent.destination, 0.25f);
			if (!Application.isPlaying)
			{
				return;
			}
			if (_nodeCurrent != null)
			{
				Gizmos.color = ColorManager.searchingLineColor;
				Gizmos.DrawLine(_viewPoint.position, _nodeCurrent.position);
				Gizmos.DrawSphere(_nodeCurrent.position, 0.2f);
				if (_nodeNext != null)
				{
					Gizmos.color = ColorManager.serachingLineNextColor;
					Gizmos.DrawLine(_nodeCurrent.position, _nodeNext.position);
					Gizmos.DrawSphere(_nodeNext.position, 0.2f);
				}
			}
			Gizmos.color = ColorManager.targetPositionColor;
			Gizmos.DrawWireSphere(_targetPosition, 0.5f);
		}

		protected virtual void OnDrawGizmosSelected()
		{
			if (!Application.isPlaying)
			{
				return;
			}
			foreach (NavPoint navPoint in visitedPoints)
			{
				Gizmos.color = Color.gray;
				Gizmos.DrawSphere(navPoint.position, 0.1f);
			}
			foreach (NavPoint navPoint in unvisitedPoints)
			{
				Gizmos.color = Color.green;
				Gizmos.DrawSphere(navPoint.position, 0.1f);
			}
			Gizmos.color = ColorManager.searchPrecisionColor;
			Gizmos.DrawWireSphere(_viewPoint.position, searchPrecision);
			Gizmos.color = ColorManager.searchWidthColor;
			Gizmos.DrawWireSphere(_viewPoint.position, searchWidth);
		}

	}
}
