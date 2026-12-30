using System.Linq;
using System;
using System.Collections.Generic;
using AnimalCompany.GameGen;
using UnityEngine;

namespace AnimalCompany
{
	public class LootSpawnGroup : MonoBehaviour
	{
		public float valueToSpawn;

		public List<WeightedConnectionItemPoints> pointsWeightedByConnection;

		public int totalConnectionWeight;

		public List<WeightedItem> weightedItems;

		public float totalItemWeight;

		[SerializeField]
		private short _id;

		private static Dictionary<short, LootSpawnGroup> _spawnGroupLookup = new Dictionary<short, LootSpawnGroup>();

		public short id => _id;

		private void Awake()
		{
			if (_spawnGroupLookup.TryGetValue(_id, out LootSpawnGroup spawnGroup) && spawnGroup != null)
			{
				Log.Error(string.Format("{0} look up already has key: {1} ", "LootSpawnGroup", _id));
			}
			_spawnGroupLookup[_id] = this;
		}

		protected void OnValidate()
		{
			if (Application.isPlaying)
			{
				return;
			}
			HashSet<short> usedIDs = new HashSet<short>();
			foreach (LootSpawnGroup spawnGroup in FindObjectsOfType<LootSpawnGroup>(true))
			{
				if (spawnGroup != this)
				{
					usedIDs.Add(spawnGroup._id);
				}
			}
			short newID = _id;
			while (newID == 0 || usedIDs.Contains(newID))
			{
				newID = (short)Guid.NewGuid().GetHashCode();
			}
			_id = newID;
		}

		public static bool TryGetSpawnGroup(short id, out LootSpawnGroup spawnGroup)
		{
			return _spawnGroupLookup.TryGetValue(id, out spawnGroup);
		}

		public Item PickRandomItem()
		{
			return LootUtil.PickRandomItem(weightedItems, totalItemWeight);
		}
	}
}
