namespace AnimalCompany.API
{
	public static class ApiAvatarItemTypeUtil
	{
		public static string GetPrettyName(this ApiAvatarItemType type)
		{
			switch (type)
			{
				case ApiAvatarItemType.Animal:
					return "Animal";
				case ApiAvatarItemType.Character:
					return "Character";
				case ApiAvatarItemType.Outfit:
					return "Outfit";
				case ApiAvatarItemType.BodyPart_Head:
					return "Head";
				case ApiAvatarItemType.BodyPart_Eye:
					return "Eye";
				case ApiAvatarItemType.BodyPart_Torso:
					return "Torso";
				case ApiAvatarItemType.BodyPart_ArmLeft:
					return "Left Arm";
				case ApiAvatarItemType.BodyPart_ArmRight:
					return "Right Arm";
				case ApiAvatarItemType.BodyPart_Butt:
					return "Gyatt!";
				case ApiAvatarItemType.BodyPart_Tail:
					return "Tail";
				case ApiAvatarItemType.Clothing_Top:
					return "Clothing";
				case ApiAvatarItemType.Accessory_Head:
					return "Hat";
				case ApiAvatarItemType.Accessory_Face:
					return "Face Accessory";
				case ApiAvatarItemType.Accessory_Neck:
					return "Neck Accessory";
				case ApiAvatarItemType.Accessory_Shoulder:
					return "Shoulder Accessory";
				case ApiAvatarItemType.Accessory_Hand:
					return "Hand Accessory";
				default:
					return "Unknown";
			}
		}

		public static bool IsEquipable(this ApiAvatarItemType type)
		{
			return type >= ApiAvatarItemType.BodyPart_Head;
		}

		public static bool IsAccesory(this ApiAvatarItemType type)
		{
			return type >= ApiAvatarItemType.Clothing_Top && type <= ApiAvatarItemType.Accessory_Hand;
		}
	}
}
