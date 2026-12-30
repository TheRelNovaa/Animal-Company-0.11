using System.Collections.Generic;
using System;

namespace AnimalCompany.GameGen
{
	[Serializable]
	public struct NavZone
	{
		public int zoneID;

		public NavPoint[] navPoints;

		public NavPoint[] spawnablePoints;

		public NavZone(NavPoint[] points, int ID)
		{
						zoneID = ID;
			navPoints = points;
			List<NavPoint> spawnable = new List<NavPoint>();
			foreach (NavPoint point in points)
			{
				if (point.respawnable)
				{
					spawnable.Add(point);
				}
			}
			spawnablePoints = spawnable.ToArray();
		}

		public NavPoint GetRandomPoint()
		{
			return navPoints.Length == 0 ? null : navPoints[UnityEngine.Random.Range(0, navPoints.Length)];
		}

		public NavPoint GetRandomSpawnablePoint()
		{
			return spawnablePoints.Length == 0 ? null : spawnablePoints[UnityEngine.Random.Range(0, spawnablePoints.Length)];
		}
	}
}
