using AnimalCompany.Logging;
using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public class AppStateObservationContext : StateObservationContext
	{
		public AppStateObservationContext()
			: base(new AutoRegisteredTypeIDManifest(typeof(AppState)), new ChannelLogger(LogChannel.AppStateObservationContext))
		{
		}

		public AppStateObservationContext(IStateTypeIDManifest typeIDManifest)
			: base(typeIDManifest, new ChannelLogger(LogChannel.AppStateObservationContext))
		{
		}

		public AppStateObservationContext(ILogger logger)
			: base(new AutoRegisteredTypeIDManifest(typeof(AppState)), logger)
		{
		}

		public AppStateObservationContext(IStateTypeIDManifest typeIDManifest, ILogger logger)
			: base(typeIDManifest, logger)
		{
		}
	}
}
