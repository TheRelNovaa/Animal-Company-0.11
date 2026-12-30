using System.Collections.Generic;
using UnityEngine;

namespace MTAssets.EasyMeshCombiner
{
	[AddComponentMenu(null)]
	public class MTAssetsMathematics : MonoBehaviour
	{
		public static List<T> RandomizeThisList<T>(List<T> list)
		{
			int count = list.Count;
			for (int i = 0; i < count - 1; i++)
			{
				int other = UnityEngine.Random.Range(i, count);
				T item = list[i];
				list[i] = list[other];
				list[other] = item;
			}
			return list;
		}

		public static Vector3 GetHalfPositionBetweenTwoPoints(Vector3 pointA, Vector3 pointB)
		{
			return pointA + (pointB - pointA) * 0.5f;
		}
	}
}
