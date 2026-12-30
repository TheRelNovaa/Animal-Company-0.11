using AnimalCompany.GameGen;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class NetworkedLootSpawnGroup : NetworkBehaviour
	{
		private HashSet<(byte, byte)> _usedItemPoints = new HashSet<(byte, byte)>();

		private List<List<byte>> _availableItemPoints = new List<List<byte>>();

		[SerializeField]
		private LootSpawnGroup _lootSpawnGroup;

		private const int CAPACITY = 64;

		private const int RECHECK_SPAWN_TIME = 180;

		[Networked]
		private short _groupID { get; set; }

		[Networked]
		[Capacity(64)]
		private NetworkArray<SpawnedLoot> _spawnedLoot => default;

		[Networked]
		private TickTimer _respawnTimer { get; set; }

		public override void Spawned()
		{
			base.Spawned();
			if (HasStateAuthority)
			{
				if (LootSpawnGroup.TryGetSpawnGroup(_groupID, out _lootSpawnGroup))
				{
					CheckAndSpawnLoot();
				}
				else
				{
					Log.Error("Failed to get loot spawn group from groupID", new Dictionary<string, object> { { "groupID", _groupID } });
				}
			}
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (HasStateAuthority && _respawnTimer.ExpiredOrNotRunning(Runner))
			{
				CheckAndSpawnLoot();
			}
		}

		public void SetGroupID(short id)
		{
			_groupID = id;
		}

		private void ResetAvailableItemPoints()
		{
			_availableItemPoints.Clear();
			for (byte i = 0; i < _lootSpawnGroup.pointsWeightedByConnection.Count; i++)
			{
				if (i < _availableItemPoints.Count)
				{
					_availableItemPoints[i].Clear();
				}
				else
				{
					_availableItemPoints.Add(new List<byte>());
				}
				for (byte j = 0; j < _lootSpawnGroup.pointsWeightedByConnection[i].itemPoints.Count; j++)
				{
					_availableItemPoints[i].Add(j);
				}
			}
		}

		private void CheckAndSpawnLoot()
		{
			if (_lootSpawnGroup == null && !LootSpawnGroup.TryGetSpawnGroup(_groupID, out _lootSpawnGroup))
			{
				return;
			}
			ResetAvailableItemPoints();
			float remainingValue = _lootSpawnGroup.valueToSpawn;
			Queue<int> freeSlots = new Queue<int>();
			int totalSpawned = 0;
			for (int i = 0; i < CAPACITY; i++)
			{
				SpawnedLoot loot = _spawnedLoot[i];
				if (loot.netId.IsValid && Runner.TryFindObject(loot.netId, out NetworkObject lootObject))
				{
					Item lootItem = lootObject.GetComponent<Item>();
					_availableItemPoints[loot.connectionId].Remove(loot.itemPointId);
					remainingValue -= lootItem.itemValue;
					totalSpawned++;
				}
				else
				{
					freeSlots.Enqueue(i);
				}
			}
			while (remainingValue > 0f)
			{
				bool hasAvailablePoints = false;
				foreach (List<byte> points in _availableItemPoints)
				{
					hasAvailablePoints |= points.Count != 0;
				}
				if (!hasAvailablePoints)
				{
					Log.Info(string.Format("Not enough item points to spawn all items. ${0} remaining", remainingValue));
					break;
				}
				int weight = UnityEngine.Random.Range(0, _lootSpawnGroup.totalConnectionWeight);
				Item item = null;
				ItemPoint itemPoint = null;
				byte itemPointId = 0;
				int connectionId = 0;
				for (; totalSpawned < CAPACITY && connectionId < _lootSpawnGroup.pointsWeightedByConnection.Count; connectionId++)
				{
					weight -= _lootSpawnGroup.pointsWeightedByConnection[connectionId].connectionWeight;
					if (weight <= 0 && _availableItemPoints[connectionId].Count != 0)
					{
						int index = UnityEngine.Random.Range(0, _availableItemPoints[connectionId].Count);
						itemPointId = _availableItemPoints[connectionId][index];
						itemPoint = _lootSpawnGroup.pointsWeightedByConnection[connectionId].itemPoints[itemPointId];
						_availableItemPoints[connectionId].RemoveAt(index);
						item = LootUtil.PickRandomItem(_lootSpawnGroup.weightedItems, _lootSpawnGroup.totalItemWeight);
						if (item != null)
						{
							break;
						}
					}
				}
				if (item == null)
				{
					Log.Warning("Failed to spawn item", new Dictionary<string, object> { { "TotalSpawned", totalSpawned } });
					break;
				}
				NetworkObject spawnedObject = Runner.Spawn(item.itemData.prefab, itemPoint.GetCenterPosition(), itemPoint.transform.rotation);
				_spawnedLoot.Set(freeSlots.Dequeue(), new SpawnedLoot
				{
					netId = spawnedObject.Id,
					itemPointId = itemPointId,
					connectionId = (byte)connectionId
				});
				totalSpawned++;
				remainingValue -= item.itemValue;
			}
			_respawnTimer = TickTimer.CreateFromSeconds(Runner, RECHECK_SPAWN_TIME);
		}

	}
}
