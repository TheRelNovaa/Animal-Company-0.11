using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class NetworkedLootManager : NetworkBehaviour
	{
		[SerializeField]
		private NetworkedLootSpawnGroup _networkedLootSpawnPrefab;

		private LootSpawnGroup[] _lootSpawnGroups;

		private void Awake()
		{
			_lootSpawnGroups = FindObjectsOfType<LootSpawnGroup>();
		}

		public override void Spawned()
		{
			base.Spawned();
			if (!HasStateAuthority)
			{
				return;
			}
			foreach (LootSpawnGroup spawnGroup in _lootSpawnGroups)
			{
				Runner.Spawn(_networkedLootSpawnPrefab.gameObject, spawnGroup.transform.position, spawnGroup.transform.rotation, null,
					(runner, obj) => obj.GetBehaviour<NetworkedLootSpawnGroup>().SetGroupID(spawnGroup.id));
			}
		}

	}
}
