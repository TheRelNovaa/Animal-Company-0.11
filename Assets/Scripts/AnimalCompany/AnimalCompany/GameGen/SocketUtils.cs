using UnityEngine;
using System.Linq;
namespace AnimalCompany.GameGen
{
	public static class SocketUtils
	{
		public static void DrawSocketGizmo(this Socket socket, float opacity = 1f, bool wire = true)
		{
			Vector2 size = SocketPresets.GetSocketSize(socket.socketType);
			float depth = Mathf.Min(size.x, size.y) * 0.25f;
			Gizmos.color = new Color(Gizmos.color.r, Gizmos.color.g, Gizmos.color.b, opacity);
			if (wire)
			{
				Gizmos.DrawWireCube(new Vector3(0f, size.y * 0.5f, 0f), new Vector3(size.x, size.y, 0f));
			}
			else
			{
				Gizmos.color = new Color(Gizmos.color.r, Gizmos.color.g, Gizmos.color.b, opacity * 0.35f);
				Gizmos.DrawCube(new Vector3(0f, size.y * 0.5f, 0f), new Vector3(size.x, size.y, 0f));
			}
			Gizmos.color = new Color(Gizmos.color.r, Gizmos.color.g, Gizmos.color.b, opacity);
			Gizmos.DrawLine(new Vector3(size.x * 0.5f, 0f, 0f), new Vector3(size.x * 0.5f, 0f, depth));
			Gizmos.DrawLine(new Vector3(size.x * -0.5f, 0f, 0f), new Vector3(size.x * -0.5f, 0f, depth));
			Gizmos.DrawLine(new Vector3(size.x * -0.5f, size.y, 0f), new Vector3(size.x * -0.5f, size.y, depth));
			Gizmos.DrawLine(new Vector3(size.x * 0.5f, size.y, 0f), new Vector3(size.x * 0.5f, size.y, depth));
		}
	}
}
