namespace SpatialSys.ObservableState
{
	public class StateRoot : StateObject, IStateRoot, IStateObject
	{
		private IStateSerialization _serialization;

		public IStateObservationContext context { get; }

		public IStateTypeIDManifest typeIDManifest { get; }

		public override IStateSerialization serialization => _serialization;

		public StateRoot()
		{
		}

		public StateRoot(IStateObservationContext context, IStateTypeIDManifest typeIDManifest, IStateSerialization serializationOverride = null)
		{
			this.context = context;
			this.typeIDManifest = typeIDManifest;
			_serialization = serializationOverride ?? new StateSerialization();
			InternalInitialize(null, "root", true);
			root = this;
			InternalPostInitialize();
		}
	}
}
