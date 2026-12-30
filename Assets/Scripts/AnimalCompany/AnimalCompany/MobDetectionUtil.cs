using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany
{
	public static class MobDetectionUtil
	{
		private static readonly List<NetPlayer> _cachedPlayers = new List<NetPlayer>(8);

		private static readonly Collider[] _cachedColliders = new Collider[8];

		private static RaycastHit[] _lightsBySight = new RaycastHit[8];

		public static bool TryGetPlayersBySight(this MobController mob, ref List<NetPlayer> players)
		{
			mob.GetPlayersBySight(ref players);
			return players.Count > 0;
		}

		public static void GetPlayersBySight(this MobController mob, ref List<NetPlayer> players)
		{
			players.Clear();
			float viewDistance = mob.viewDistance;
			float minDot = Mathf.Cos(mob.data.fov * 0.5f * Mathf.Deg2Rad);
			Vector3 viewPosition = mob.viewPoint.position;
			Vector3 viewDirection = mob.viewPoint.forward;
			foreach (NetPlayer player in NetPlayer.spawnedPlayers.Values)
			{
				if (player.isDie)
				{
					continue;
				}
				Vector3 viewToTarget = player.transform.position - viewPosition;
				float sqrDistance = viewToTarget.sqrMagnitude;
				if (sqrDistance > viewDistance * viewDistance)
				{
					continue;
				}
				if (sqrDistance < 1.44f)
				{
					players.Add(player);
					continue;
				}
				Vector3 direction = viewToTarget.normalized;
				if (Vector3.Dot(viewDirection, direction) > minDot && IsTargetInLineOfSight(viewPosition, direction, Mathf.Sqrt(sqrDistance)))
				{
					players.Add(player);
				}
			}
		}

		public static bool IsTargetInLineOfSight(Vector3 viewPosition, Vector3 targetPosition)
		{
			Vector3 viewToTarget = targetPosition - viewPosition;
			float distance = viewToTarget.magnitude;
			return IsTargetInLineOfSight(viewPosition, viewToTarget / distance, distance);
		}

		public static bool IsTargetInLineOfSight(Vector3 viewPosition, Vector3 viewToTargetDirection, float viewToTargetDistance)
		{
			return !Physics.Raycast(viewPosition, viewToTargetDirection, out RaycastHit hit, viewToTargetDistance, LayerManager.environmentLayer);
		}

		public static bool TryGetPlayersBySound(this MobController mob, ref List<NetPlayer> players)
		{
			players.Clear();
			Vector3 hearingPosition = mob.hearingPoint.position;
			float hearingDistance = mob.data.hearingDistance;
			float hearingSensitivity = mob.data.hearingSensitivity;
			foreach (NetPlayer player in NetPlayer.spawnedPlayers.Values)
			{
				if (!player.isDie && (player.transform.position - hearingPosition).sqrMagnitude < hearingDistance * hearingDistance && player.playerVolume > hearingSensitivity)
				{
					players.Add(player);
				}
			}
			return players.Count > 0;
		}

		public static bool TryGetPlayersInRange(this MobController mob, Vector3 center, float range, out List<NetPlayer> players)
		{
			players = mob.GetPlayersInRange(center, range);
			return players.Count > 0;
		}

		public static List<NetPlayer> GetPlayersInRange(this MobController mob, Vector3 center, float range)
		{
			_cachedPlayers.Clear();
			int count = Mathf.Min(Physics.OverlapSphereNonAlloc(center, range, _cachedColliders, LayerManager.playerLayer), _cachedColliders.Length);
			for (int i = 0; i < count; i++)
			{
				if (_cachedColliders[i].TryGetComponent(out NetPlayer player) && !player.isDie)
				{
					_cachedPlayers.Add(player);
				}
			}
			return _cachedPlayers;
		}

		public static bool TryGetLightsBySight(Vector3 viewPoint, Vector3 viewDirection, float viewRange, out List<Flashlight> flashlightsOutput)
		{
			flashlightsOutput = new List<Flashlight>();
			int count = Mathf.Min(Physics.SphereCastNonAlloc(viewPoint - viewDirection * 2f, 1.5f, viewDirection, _lightsBySight, viewRange + 2f, LayerManager.lightColliderLayer), _lightsBySight.Length);
			for (int i = 0; i < count; i++)
			{
				RaycastHit hit = _lightsBySight[i];
				if (hit.collider != null && hit.collider.TryGetComponent(out LightCollider lightCollider) && lightCollider.flashlight != null && lightCollider.flashlight.isOn)
				{
					if (hit.point == Vector3.zero || IsTargetInLineOfSight(viewPoint, hit.point))
					{
						flashlightsOutput.Add(lightCollider.flashlight);
					}
				}
			}
			return flashlightsOutput.Count > 0;
		}

		public static bool TryGetAnyLightBySight(Vector3 viewPoint, Vector3 viewDirection, float viewRange, out Flashlight flashlightOutput)
		{
			flashlightOutput = null;
			int count = Mathf.Min(Physics.SphereCastNonAlloc(viewPoint - viewDirection * 2f, 1.5f, viewDirection, _lightsBySight, viewRange + 2f, LayerManager.lightColliderLayer), _lightsBySight.Length);
			for (int i = 0; i < count; i++)
			{
				RaycastHit hit = _lightsBySight[i];
				if (hit.collider != null && hit.collider.TryGetComponent(out LightCollider lightCollider) && lightCollider.flashlight != null && lightCollider.flashlight.isOn)
				{
					if (hit.point == Vector3.zero)
					{
						flashlightOutput = lightCollider.flashlight;
					}
					else if (IsTargetInLineOfSight(viewPoint, hit.point))
					{
						flashlightOutput = lightCollider.flashlight;
						return true;
					}
				}
			}
			return flashlightOutput != null;
		}

		public static bool TryGetPlayersFoundMe(this MobController mob, out List<NetPlayer> players)
		{
			Vector3 mobPosition = mob.viewPoint.position;
			float bodyRadius = mob.data.bodySize * 0.5f;
			players = new List<NetPlayer>();
			foreach (NetPlayer player in NetPlayer.spawnedPlayers.Values)
			{
				if (player.isDie)
				{
					continue;
				}
				Vector3 headPosition = player.head.position;
				Vector3 headDirection = player.head.forward;
				Vector3 headToMob = mobPosition - headPosition;
				if (headToMob.sqrMagnitude >= 400f)
				{
					continue;
				}
				float distance = headToMob.magnitude;
				Vector3 direction = headToMob.normalized;
				float dot = Vector3.Dot(headDirection, direction);
				if (dot < 0f)
				{
					continue;
				}
				float minDot = Mathf.Cos((Mathf.Atan(bodyRadius / distance) * Mathf.Rad2Deg + 55f) * Mathf.Deg2Rad);
				if (dot > minDot && !Physics.Raycast(headPosition, direction, out RaycastHit hit, distance, LayerManager.environmentLayer))
				{
					players.Add(player);
				}
			}
			return players.Count > 0;
		}

		public static void GetContactPoints(ref List<RaycastHit> contactPoints, SphereCollider sphereCollider, Vector3 centerPosition, Quaternion centerRotation, float radiusInner, LayerMask layerMask)
		{
			contactPoints.Clear();
			int count = Mathf.Min(Physics.OverlapSphereNonAlloc(centerPosition, sphereCollider.radius, _cachedColliders, layerMask), _cachedColliders.Length);
			for (int i = 0; i < count; i++)
			{
				if (GetContactPoint(sphereCollider, _cachedColliders[i], centerPosition, centerRotation, radiusInner, sphereCollider.radius, layerMask, out RaycastHit hit))
				{
					contactPoints.Add(hit);
				}
			}
		}

		public static bool GetContactPoint(Collider colliderA, Collider other, Vector3 centerPosition, Quaternion centerRotation, float radiusInner, float radiusOuter, LayerMask layerMask, out RaycastHit hit)
		{
			if (Physics.ComputePenetration(colliderA, centerPosition, centerRotation, other, other.transform.position, other.transform.rotation, out Vector3 direction, out float distance))
			{
				if (Physics.Raycast(centerPosition, -direction, out hit, radiusOuter, layerMask) || Physics.SphereCast(centerPosition, radiusInner, -direction, out hit, radiusOuter, layerMask))
				{
					return true;
				}
			}
			hit = default;
			return false;
		}
	}
}
