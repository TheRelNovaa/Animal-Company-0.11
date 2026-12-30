using UnityEngine.Scripting;

namespace SpatialSys.ObservableState
{
	[Preserve]
	public class TempStateRoot<T> : StateRoot where T : IStateObject
	{
		[Preserve]
		public T state { get; private set; }

		public TempStateRoot(IStateSerialization serializationOverride = null) : base(new NoOpObservationContext(), new NoOpTypeIDManifest(), serializationOverride)
		{
			context.allowChanges = true;
		}
	}
}
