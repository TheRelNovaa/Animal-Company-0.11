using System.Linq;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class Tile : MonoBehaviour
	{
		public Bounds bounds;

		[HideArrayElementLabel]
		[Space]
		public List<Socket> sockets = new List<Socket>();

		public virtual void RenderTile(Archetype archetype)
		{
			foreach (ITileRandomizer randomizer in GetComponentsInChildren<ITileRandomizer>(true))
			{
				randomizer.Render();
			}
			if (archetype.environmentProfile != null)
			{
				GameObject volume = new GameObject("EnvVolume " + archetype.environmentProfile.name);
				volume.transform.parent = transform;
				volume.transform.localPosition = Vector3.zero;
				volume.transform.localRotation = Quaternion.identity;
				volume.layer = 20;
				BoxCollider boxCollider = volume.AddComponent<BoxCollider>();
				boxCollider.center = bounds.center;
				boxCollider.size = bounds.size;
				boxCollider.isTrigger = true;
				volume.AddComponent<EnvironmentVolumeComponent>().profile = archetype.environmentProfile;
			}
		}

		public Bounds GetWorldBounds()
		{
			Vector3 center = transform.TransformPoint(bounds.center);
			Vector3 extents = bounds.extents;
			Vector3 axisX = transform.TransformVector(extents.x, 0f, 0f);
			Vector3 axisY = transform.TransformVector(0f, extents.y, 0f);
			Vector3 axisZ = transform.TransformVector(0f, 0f, extents.z);
			return new Bounds
			{
				center = center,
				extents = new Vector3(
					Mathf.Abs(axisX.x) + Mathf.Abs(axisY.x) + Mathf.Abs(axisZ.x),
					Mathf.Abs(axisX.y) + Mathf.Abs(axisY.y) + Mathf.Abs(axisZ.y),
					Mathf.Abs(axisX.z) + Mathf.Abs(axisY.z) + Mathf.Abs(axisZ.z))
			};
		}

		public Socket GetRandomSocket(bool biasForEntance = false)
		{
			if (biasForEntance)
			{
				List<Socket> entrances = sockets.Where(x => x.useAsEntrance).ToList();
				if (entrances.Count > 0)
				{
					return entrances[UnityEngine.Random.Range(0, entrances.Count)];
				}
			}
			return sockets[UnityEngine.Random.Range(0, sockets.Count)];
		}

		public void OnDrawGizmos()
		{
			Gizmos.color = new Color(1f, 1f, 1f, 0.3f);
			Gizmos.matrix = transform.localToWorldMatrix;
			Gizmos.DrawWireCube(bounds.center, bounds.size);
		}
	}
}
