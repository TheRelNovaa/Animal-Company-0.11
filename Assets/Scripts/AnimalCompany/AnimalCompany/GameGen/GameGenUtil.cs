using System.Linq;
using System.Collections.Generic;

namespace AnimalCompany.GameGen
{
	public static class GameGenUtil
	{
		public static List<Socket> GetOuterSockets(List<Socket> points)
		{
			List<Socket> outerSockets = new List<Socket>();
			Socket pointOnHull = lowestXCoord(points);
			Socket endpoint;
			do
			{
				outerSockets.Add(pointOnHull);
				endpoint = points[0];
				for (int i = 1; i < points.Count; i++)
				{
					if (endpoint == pointOnHull || ccw(pointOnHull, endpoint, points[i]) < 0f)
					{
						endpoint = points[i];
					}
				}
				pointOnHull = endpoint;
			}
			while (endpoint != outerSockets[0]);
			return outerSockets;
		}

		private static Socket lowestXCoord(List<Socket> array)
		{
			return array.Where(p => p.transform.position.x == array.Min(y => y.transform.position.x)).First();
		}

		public static float ccw(Socket p1, Socket p2, Socket p3)
		{
			float value = (p2.transform.position.x - p1.transform.position.x) * (p3.transform.position.z - p1.transform.position.z)
				- (p3.transform.position.x - p1.transform.position.x) * (p2.transform.position.z - p1.transform.position.z);
			return value < 0f ? -1f : 1f;
		}
	}
}
