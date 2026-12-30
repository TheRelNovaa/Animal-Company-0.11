namespace SpatialSys.ObservableState
{
	public interface IStateRoot : IStateObject
	{
		IStateObservationContext context { get; }

		IStateTypeIDManifest typeIDManifest { get; }
	}
}
