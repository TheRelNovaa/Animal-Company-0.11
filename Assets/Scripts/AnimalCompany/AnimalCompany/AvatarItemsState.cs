using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public sealed class AvatarItemsState : StateObject
	{
		public StateDictionary<string, AvatarItemState> all { get; private set; }
	}
}
