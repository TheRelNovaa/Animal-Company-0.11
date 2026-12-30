using UnityEngine;

namespace Fusion.XR.Host.Desktop
{
	public interface IMouseTeleportHover
	{
		void OnHoverHit(RaycastHit hit);

		void OnNoHover();
	}
}
