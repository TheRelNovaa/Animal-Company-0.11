using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public class NetSessionPropertiesState : StateObject
	{
		public StatePrimitive<bool> pvpEnabled { get; private set; }

		public void Set(SessionProperties properties)
		{
			pvpEnabled.value = properties.pvpEnabled;
		}
	}
}
