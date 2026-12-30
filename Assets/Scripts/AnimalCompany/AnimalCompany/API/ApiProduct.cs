namespace AnimalCompany.API
{
	public struct ApiProduct
	{
		public string id;

		public string name;

		public string description;

		public bool consumable;

		public bool enabled;

		public int rewardSoft;

		public int rewardHard;

		public string[] rewardAvatarItems;

		public string[] rewardAvatarItemsFlat;
	}
}
