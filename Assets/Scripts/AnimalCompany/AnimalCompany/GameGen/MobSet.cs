using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	[CreateAssetMenu(fileName = "MobSet", menuName = "GameGen/Mob Set", order = 0)]
	public class MobSet : ScriptableObject
	{
		public List<GameObject> mobs = new List<GameObject>();

		public GameObject GetRandomMob()
		{
			return mobs[UnityEngine.Random.Range(0, mobs.Count)];
		}
	}
}
