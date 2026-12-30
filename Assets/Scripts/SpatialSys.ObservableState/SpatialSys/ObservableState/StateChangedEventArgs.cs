using System.Collections.Generic;

namespace SpatialSys.ObservableState
{
	public struct StateChangedEventArgs
	{
		public bool initialize { get; }

		public IReadOnlyList<IStateOperation> operations { get; }

		public StateChangedEventArgs(bool initialize, IReadOnlyList<IStateOperation> operations)
		{
			this.initialize = initialize;
			this.operations = operations;
		}
	}
}
