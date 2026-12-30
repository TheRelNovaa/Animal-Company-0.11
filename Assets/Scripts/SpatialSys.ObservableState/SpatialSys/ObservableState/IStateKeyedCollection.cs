namespace SpatialSys.ObservableState
{
	public interface IStateKeyedCollection<TKey>
	{
		bool TryFindChild(TKey key, out IStateObject child);
	}
}
