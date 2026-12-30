using System.Linq;
using System;
using System.Collections.Generic;

namespace AnimalCompany.API
{
	public static class APIHelper
	{
		private static Dictionary<string, AppPlatform> _apiToClientPlatformTypeLookup = new Dictionary<string, AppPlatform> { { "MetaQuest", AppPlatform.MetaQuest } };

		private static Dictionary<AppPlatform, string> _clientToAPIPlatformTypeLookup = _apiToClientPlatformTypeLookup.ToDictionary(kv => kv.Value, kv => kv.Key);

		static APIHelper()
		{
		}

		public static AppPlatform FromAPIClientPlatform(string apiClientPlatform)
		{
			if (string.IsNullOrEmpty(apiClientPlatform))
			{
				return AppPlatform.Unknown;
			}
			if (!_apiToClientPlatformTypeLookup.TryGetValue(apiClientPlatform, out AppPlatform platform))
			{
				Log.Error("Unhandled API ClientPlatformType: " + apiClientPlatform);
				return AppPlatform.Unknown;
			}
			return platform;
		}

		public static string ToAPIPlatform(AppPlatform platform)
		{
			if (!_clientToAPIPlatformTypeLookup.TryGetValue(platform, out string apiPlatform))
			{
				throw new KeyNotFoundException("Could not find api client platform type for " + Enum.GetName(typeof(AppPlatform), platform));
			}
			return apiPlatform;
		}
	}
}
