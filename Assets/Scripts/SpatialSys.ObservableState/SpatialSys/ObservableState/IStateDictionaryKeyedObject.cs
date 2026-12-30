namespace SpatialSys.ObservableState
{
	public interface IStateDictionaryKeyedObject<T>
	{
		void OnKeyAssigned(T key);
	}
}
