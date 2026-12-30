using UnityEngine;

namespace AnimalCompany.GameGen
{
	public static class SocketPresets
	{
		public static Vector2 GetSocketSize(SocketType doorway)
		{
			switch (doorway)
			{
				case SocketType.Forest_LargeOpening:
					return new Vector2(16f, 16f);
				case SocketType.Cave_Main:
					return new Vector2(2f, 4f);
				case SocketType.Underbelly_BigPipe:
					return new Vector2(12f, 12f);
				case SocketType.Underbelly_SmallPipe:
					return new Vector2(4f, 4f);
				case SocketType.Underbelly_Foundation:
					return new Vector2(12f, 24f);
				case SocketType.Underbelly_Foundation_Twisted:
					return new Vector2(12f, 12f);
				default:
					return new Vector2(1f, 2f);
			}
		}
	}
}
