using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public sealed class ProductsState : StateObject
	{
		public StateDictionary<string, ProductState> all { get; private set; }
	}
}
