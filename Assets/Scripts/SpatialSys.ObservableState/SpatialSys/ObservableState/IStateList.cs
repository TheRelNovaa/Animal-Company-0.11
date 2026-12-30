namespace SpatialSys.ObservableState
{
	public interface IStateList : IStateObject
	{
		IStateObject this[int index] { get; }

		IStateObject Add();

		void AddMany(int count);

		void Clear();

		bool Contains(object value);

		IStateObject Insert(int index);

		void InsertMany(int index, int count);

		void Remove(object value);

		void RemoveAt(int index);
	}
}
