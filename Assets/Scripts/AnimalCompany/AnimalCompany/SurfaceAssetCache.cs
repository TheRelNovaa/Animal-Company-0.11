using UnityEngine;
using System.Collections.Generic;

namespace AnimalCompany
{
	public static class SurfaceAssetCache
	{
		private static Dictionary<string, SurfaceDefinition> surfaceLookupCache = new Dictionary<string, SurfaceDefinition>();

		public static void InvalidateCache()
		{
			surfaceLookupCache = new Dictionary<string, SurfaceDefinition>();
		}

		public static bool TryGetSurface(string name, out SurfaceDefinition surface)
		{
			if (!surfaceLookupCache.TryGetValue(name, out surface))
			{
				surface = surfaceLookupCache[name] = Resources.Load<SurfaceDefinition>(name);
			}
			return surface != null;
		}
	}
}
