namespace SpatialSys.ObservableState
{
	public interface IDerivableState
	{
		bool isDerivedState { get; }

		void RegisterDerivedState(ObserverDelegate observer, params IStateObject[] state);

		void RegisterDerivedStateSelf(ObserverDelegate observer, params IStateObject[] state);

		void RegisterDerivedStateChildren(ObserverDelegate observer, params IStateObject[] state);
	}
}
