using UnityEngine;
using Fusion.XR.Host.Rig;

namespace Fusion.XR.Host.Utils
{
	public class HideForLocalUser : NetworkBehaviour
	{
		public string localUserLayer = "InvisibleForLocalPlayer";

		public string remoteUserLayer = "Default";

		public bool hideLocalAvatar = true;

		public bool applyLayerToChildren = true;

		private HardwareRig rig;

		private void Awake()
		{
			rig = FindObjectOfType<HardwareRig>();
		}

		private void ConfigureCamera()
		{
			int layer = LayerMask.NameToLayer(localUserLayer);
			if (layer != -1 && hideLocalAvatar)
			{
				rig.headset.GetComponentInChildren<Camera>().cullingMask &= ~(1 << layer);
			}
		}

		private void Start()
		{
			ConfigureCamera();
		}

		public override void Spawned()
		{
			base.Spawned();
			if (Object.HasInputAuthority)
			{
				ConfigureLocalRenderers();
			}
			else
			{
				ConfigureRemoteRenderers();
			}
		}

		public void ConfigureLocalRenderers()
		{
			if (localUserLayer == "")
			{
				return;
			}
			int layer = LayerMask.NameToLayer(localUserLayer);
			if (layer == -1)
			{
				Debug.LogError("Local will be visible and may obstruct you vision. Please add a " + localUserLayer + " layer (it will be automatically removed on the camera culling mask)");
				return;
			}
			if (applyLayerToChildren)
			{
				foreach (Renderer childRenderer in gameObject.GetComponentsInChildren<Renderer>())
				{
					childRenderer.gameObject.layer = layer;
				}
			}
			gameObject.layer = layer;
		}

		public void ConfigureRemoteRenderers()
		{
			int layer = LayerMask.NameToLayer(remoteUserLayer);
			if (applyLayerToChildren)
			{
				foreach (Renderer childRenderer in gameObject.GetComponentsInChildren<Renderer>())
				{
					childRenderer.gameObject.layer = layer;
				}
			}
			gameObject.layer = layer;
		}
	}
}
