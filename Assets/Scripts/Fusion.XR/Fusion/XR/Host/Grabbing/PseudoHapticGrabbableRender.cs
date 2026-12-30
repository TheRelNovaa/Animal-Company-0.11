using UnityEngine;

namespace Fusion.XR.Host.Grabbing
{
	[DefaultExecutionOrder(140)]
	[RequireComponent(typeof(NetworkPhysicsGrabbable))]
	public class PseudoHapticGrabbableRender : MonoBehaviour
	{
		public const int EXECUTION_ORDER = 140;

		public Material ghostMetarial;

		public GameObject grabbableVisualPart;

		private NetworkPhysicsGrabbable networkGrabbable;

		private bool isPseudoHapticDisplayed;

		private GameObject ghostObject;

		private Renderer[] ghostRenderers;

		private void Awake()
		{
			networkGrabbable = GetComponent<NetworkPhysicsGrabbable>();
			if (grabbableVisualPart == null)
			{
				Debug.LogError("The visual part has to be specified to know what to copy as the ghost render part");
			}
		}

		private void CreateGhost()
		{
			ghostObject = Instantiate(grabbableVisualPart);
			ghostObject.transform.localScale = grabbableVisualPart.transform.lossyScale;
			ghostObject.transform.parent = grabbableVisualPart.transform;
			ghostRenderers = ghostObject.GetComponentsInChildren<Renderer>();
			if (ghostMetarial == null && networkGrabbable.CurrentGrabber && networkGrabbable.CurrentGrabber.hand.LocalHardwareHand
				&& networkGrabbable.CurrentGrabber.hand.LocalHardwareHand.localHandRepresentation != null)
			{
				ghostMetarial = networkGrabbable.CurrentGrabber.hand.LocalHardwareHand.localHandRepresentation.SharedHandMaterial;
			}
			if (!ghostMetarial)
			{
				return;
			}
			foreach (Renderer ghostRenderer in ghostRenderers)
			{
				ghostMetarial = networkGrabbable.CurrentGrabber.hand.LocalHardwareHand.localHandRepresentation.SharedHandMaterial;
				ghostRenderer.sharedMaterial = ghostMetarial;
			}
		}

		private void SetGhostVisibility(bool visible)
		{
			foreach (Renderer ghostRenderer in ghostRenderers)
			{
				ghostRenderer.enabled = visible;
			}
			ghostObject.SetActive(visible);
		}

		private void LateUpdate()
		{
			if (networkGrabbable.isPseudoHapticDisplayed && networkGrabbable.CurrentGrabber && networkGrabbable.CurrentGrabber.hand.LocalHardwareHand)
			{
				if (!isPseudoHapticDisplayed)
				{
					if (!ghostObject)
					{
						CreateGhost();
					}
					SetGhostVisibility(true);
					isPseudoHapticDisplayed = true;
				}
				Transform handTransform = networkGrabbable.CurrentGrabber.hand.LocalHardwareHand.transform;
				ghostObject.transform.position = handTransform.TransformPoint(networkGrabbable.grabbable.localPositionOffset);
				ghostObject.transform.rotation = handTransform.rotation * networkGrabbable.grabbable.localRotationOffset;
			}
			else if (isPseudoHapticDisplayed)
			{
				SetGhostVisibility(false);
				isPseudoHapticDisplayed = false;
			}
		}
	}
}
