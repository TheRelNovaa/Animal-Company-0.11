using UnityEngine;

namespace AnimalCompany.GameGen
{
	public static class ItemPointSizeUtil
	{
		public static Vector3 GetSize(this ItemPointSize size)
		{
			switch (size)
			{
				case ItemPointSize.Small:
					return Vector3.one * 0.25f;
				case ItemPointSize.Medium:
					return Vector3.one * 0.5f;
				default:
					return Vector3.one;
			}
		}
	}
}
