namespace SpatialSys.ObservableState
{
	public interface IStatePrimitiveArray : IStatePrimitive, IStateObject
	{
		object this[int index] { get; }

		int Length { get; }

		object GetValueAsArray();

		bool ValueEquals(IStatePrimitiveArray other);

		string ContentsToString();

		string ContentsToString(object value);
	}
}
