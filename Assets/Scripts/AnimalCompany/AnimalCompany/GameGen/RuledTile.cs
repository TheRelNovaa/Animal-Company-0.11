using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class RuledTile : MonoBehaviour
	{
		[Tooltip("Place the RuleTile prefab that this prefab is implementing here. This is used just to provide gizmos to help visualize the rules.")]
		public RuleTile ruleTilePrefab;

		public TileRuleType ruleType;

		public void RenderTile(Archetype archetype, RuleTile ruleTile)
		{
			foreach (ITileRandomizer randomizer in GetComponentsInChildren<ITileRandomizer>(true))
			{
				randomizer.Render();
			}
			if (archetype.environmentProfile != null)
			{
				GameObject volumeObject = new GameObject("EnvVolume " + archetype.environmentProfile.name);
				volumeObject.transform.parent = transform;
				volumeObject.transform.localPosition = Vector3.zero;
				volumeObject.transform.localRotation = Quaternion.identity;
				volumeObject.layer = 20;
				BoxCollider boxCollider = volumeObject.AddComponent<BoxCollider>();
				boxCollider.center = ruleTile.bounds.center;
				boxCollider.size = ruleTile.bounds.size;
				boxCollider.isTrigger = true;
				volumeObject.AddComponent<EnvironmentVolumeComponent>().profile = archetype.environmentProfile;
			}
		}

		public bool GetIsRuleOrientationOpen(RuleOrientation ruleOrientation)
		{
			switch (ruleType)
			{
				case TileRuleType.Rule_Open:
					return true;
				case TileRuleType.Rule_I:
					return ruleOrientation != RuleOrientation.NegX;
				case TileRuleType.Rule_L:
					return ruleOrientation != RuleOrientation.NegZ && ruleOrientation != RuleOrientation.NegX;
				case TileRuleType.Rule_II:
					return ruleOrientation != RuleOrientation.PosX && ruleOrientation != RuleOrientation.NegX;
				case TileRuleType.Rule_U:
					return ruleOrientation == RuleOrientation.PosZ;
				default:
					return false;
			}
		}

		private void OnDrawGizmos()
		{
			DrawWireframeGizmoInternal(1f);
		}

		private void DrawWireframeGizmoInternal(float opacity)
		{
			if (ruleTilePrefab == null)
			{
				return;
			}
			Gizmos.color = new Color(1f, 1f, 1f, opacity * 0.25f);
			Gizmos.matrix = transform.localToWorldMatrix;
			Gizmos.DrawWireCube(ruleTilePrefab.bounds.center, ruleTilePrefab.bounds.size);
			DrawSocketGizmo(ruleTilePrefab.posZSocket, RuleOrientation.PosZ, opacity);
			DrawSocketGizmo(ruleTilePrefab.negZSocket, RuleOrientation.NegZ, opacity);
			DrawSocketGizmo(ruleTilePrefab.posXSocket, RuleOrientation.PosX, opacity);
			DrawSocketGizmo(ruleTilePrefab.negXSocket, RuleOrientation.NegX, opacity);
		}

				// Written out four times in the original, once per side.
				private void DrawSocketGizmo(Socket socket, RuleOrientation orientation, float opacity)
				{
					if (socket == null)
					{
						return;
					}
					bool isOpen = GetIsRuleOrientationOpen(orientation);
					Gizmos.color = isOpen ? new Color(0f, 1f, 1f, opacity) : new Color(1f, 0f, 0f, opacity);
					Vector3 localPosition = ruleTilePrefab.transform.InverseTransformPoint(socket.transform.position);
					Quaternion localRotation = Quaternion.Inverse(ruleTilePrefab.transform.rotation) * socket.transform.rotation;
					Gizmos.matrix = Matrix4x4.TRS(localPosition + transform.position, localRotation, Vector3.one);
					socket.DrawSocketGizmo(opacity, isOpen);
				}
	}
}
