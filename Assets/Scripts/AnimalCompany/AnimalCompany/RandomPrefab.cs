using UnityEngine;

namespace AnimalCompany
{
	[CreateAssetMenu(fileName = "RandomPrefab", menuName = "RandomPrefab")]
	public class RandomPrefab : ScriptableObject
	{
		public GameObject[] prefabs;

		public GameObject prefab
		{
			get
			{
				if (prefabs.Length == 0)
				{
					return null;
				}
				if (prefabs.Length == 1)
				{
					return prefabs[0];
				}
				return prefabs[UnityEngine.Random.Range(0, prefabs.Length)];
			}
		}
	}
}
