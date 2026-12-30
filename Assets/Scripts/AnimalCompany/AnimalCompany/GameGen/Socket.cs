using System.Linq;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class Socket : MonoBehaviour
	{
		public SocketType socketType;

		[Header("Generation Nudges")]
		[Tooltip("Sometimes during generation sockets are randomly chosen but biased towards entrances. Set this flag if you want players to enter from specific sockets. Remember that the generator is non-linear, so plays might not always enter from an entrance.")]
		public bool useAsEntrance;

		[Tooltip("The generator will try to match sockets with tags with gen-branches with the same tag")]
		public string socketTag = "";

		[Tooltip("A random open variant is used when the socket is connected to another tile. Aka an open doorway.")]
		[Space]
		public List<GameObject> openVariants = new List<GameObject>();

		[Tooltip("A random closed variant is used when the socket is not connected to another tile. Aka a closed doorway.")]
		public List<GameObject> closedVariants = new List<GameObject>();

		[NonSerialized]
		public Bounds lastEvaluatedBounds;

		public bool isOpen { get; private set; }

		public void SetOpen(bool open)
		{
			isOpen = open;
			foreach (GameObject variant in openVariants)
			{
				variant.SetActive(false);
			}
			foreach (GameObject variant in closedVariants)
			{
				variant.SetActive(false);
			}
			List<GameObject> variants = open ? openVariants : closedVariants;
			if (variants.Count > 0)
			{
				variants[UnityEngine.Random.Range(0, variants.Count)].SetActive(true);
			}
		}

		private void OnDrawGizmos()
		{
			DrawGizmoInternal(0.2f);
		}

		private void OnDrawGizmosSelected()
		{
			DrawGizmoInternal(1f);
		}

		private void DrawGizmoInternal(float opacity)
		{
			Gizmos.color = new Color(0.2f, 1f, 0.99f, opacity);
			Vector2 size = SocketPresets.GetSocketSize(socketType);
			Gizmos.matrix = transform.localToWorldMatrix;
			Gizmos.DrawWireCube(new Vector3(0f, size.y * 0.5f, 0f), new Vector3(size.x, size.y, 0f));
			float depth = Mathf.Min(size.x, size.y) * 0.25f;
			Gizmos.color = new Color(Gizmos.color.r, Gizmos.color.g, Gizmos.color.b, opacity * 0.5f);
			Gizmos.DrawLine(new Vector3(size.x * 0.5f, 0f, 0f), new Vector3(size.x * 0.5f, 0f, depth));
			Gizmos.DrawLine(new Vector3(size.x * -0.5f, 0f, 0f), new Vector3(size.x * -0.5f, 0f, depth));
			Gizmos.DrawLine(new Vector3(size.x * -0.5f, size.y, 0f), new Vector3(size.x * -0.5f, size.y, depth));
			Gizmos.DrawLine(new Vector3(size.x * 0.5f, size.y, 0f), new Vector3(size.x * 0.5f, size.y, depth));
		}
	}
}
