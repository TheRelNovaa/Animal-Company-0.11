using UnityEngine;
using System.Collections.Generic;

namespace AnimalCompany.GameGen
{
	public static class GlobalNavZones
	{
		public static Dictionary<int, NavZone> zones = new Dictionary<int, NavZone>();

		public static void RegisterZones(List<NavZone> newZones)
		{
			foreach (NavZone zone in newZones)
			{
				if (!zones.ContainsKey(zone.zoneID))
				{
					zones.Add(zone.zoneID, zone);
				}
				else
				{
					Debug.LogWarning("Zone ID " + zone.zoneID.ToString() + " already exists in GlobalNavZones");
				}
			}
		}

		public static void DeregisterZones(List<NavZone> newZones)
		{
			foreach (NavZone zone in newZones)
			{
				if (zones.ContainsKey(zone.zoneID))
				{
					zones.Remove(zone.zoneID);
				}
				else
				{
					Debug.LogWarning("Zone ID " + zone.zoneID.ToString() + " does not exist in GlobalNavZones");
				}
			}
		}

		public static bool TryGetNavZone(int id, out NavZone zone)
		{
			if (!zones.ContainsKey(id))
			{
				zone = default;
				return false;
			}
			zone = zones[id];
			return true;
		}
	}
}
