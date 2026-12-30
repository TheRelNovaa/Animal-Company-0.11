using System.Collections.Generic;
using System.Collections.ObjectModel;
using Fusion;

namespace AnimalCompany
{
	public class SessionProperties
	{
		public bool pvpEnabled = true;

		public const string PVP_KEY = "PVP";

		public SessionProperties()
		{
		}

		public SessionProperties(ReadOnlyDictionary<string, SessionProperty> photonProps)
		{
			foreach (KeyValuePair<string, SessionProperty> photonProp in photonProps)
			{
				if (photonProp.Key == PVP_KEY && photonProp.Value.Isbool)
				{
					pvpEnabled = photonProp.Value;
				}
			}
		}

		public SessionProperties(NetSessionPropertiesState propertiesState)
		{
			pvpEnabled = propertiesState.pvpEnabled;
		}

		public Dictionary<string, SessionProperty> CreatePhotonProperties()
		{
			return new Dictionary<string, SessionProperty>
			{
				{ PVP_KEY, pvpEnabled }
			};
		}
	}
}
