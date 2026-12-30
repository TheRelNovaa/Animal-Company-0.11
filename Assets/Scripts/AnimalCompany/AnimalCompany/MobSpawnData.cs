using System.Linq;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany
{
	[CreateAssetMenu(fileName = "MobSpawnData", menuName = "AnimalCompany/MobSpawnData", order = 1)]
	public class MobSpawnData : ScriptableObject
	{
		[Serializable]
		public class MobData
		{
			public GameObject prefab;

			public int weight;
		}

		public int mobSpawnCount = 10;

		public int landMineSpawnCount = 16;

		public MobData[] mobDatas;

		public GameObject landMinePrefab;

		public List<GameObject> GetMobsToSpawn()
		{
			return GetMobsToSpawn(mobSpawnCount);
		}

		public List<GameObject> GetMobsToSpawn(int count)
		{
			List<GameObject> mobs = new List<GameObject>();
			int totalWeight = mobDatas.Sum(mobData => mobData.weight);
			for (int i = 0; i < count; i++)
			{
				int random = UnityEngine.Random.Range(0, totalWeight + 1);
				int weight = 0;
				for (int j = 0; j < mobDatas.Length; j++)
				{
					weight += mobDatas[j].weight;
					if (random <= weight)
					{
						mobs.Add(mobDatas[j].prefab);
						break;
					}
				}
			}
			return mobs;
		}

		public List<GameObject> GetMobsToSpawnGuaranteeEveryMonster(int count)
		{
			List<GameObject> mobs = new List<GameObject>();
			bool[] used = new bool[mobDatas.Length];
			int totalWeight = mobDatas.Sum(mobData => mobData.weight);
			int usedCount = 0;
			for (int i = 0; i < count; i++)
			{
				if (usedCount == mobDatas.Length)
				{
					for (int j = 0; j < used.Length; j++)
					{
						used[j] = false;
					}
					totalWeight = mobDatas.Sum(mob => mob.weight);
					usedCount = 0;
				}
				int random = UnityEngine.Random.Range(0, totalWeight + 1);
				int weight = 0;
				for (int j = 0; j < mobDatas.Length; j++)
				{
					if (used[j])
					{
						continue;
					}
					weight += mobDatas[j].weight;
					if (random <= weight)
					{
						mobs.Add(mobDatas[j].prefab);
						used[j] = true;
						usedCount++;
						totalWeight -= mobDatas[j].weight;
						break;
					}
				}
			}
			return mobs;
		}
	}
}
