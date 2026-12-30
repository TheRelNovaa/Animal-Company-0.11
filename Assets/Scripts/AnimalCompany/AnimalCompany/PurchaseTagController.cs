using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace AnimalCompany
{
	public class PurchaseTagController : MonoBehaviour
	{
		public string inspectorItemID;

		public XRGrabInteractable grabInteractable;

		private string _currentItemID;

		private void Awake()
		{
			grabInteractable.selectExited.AddListener(Release);
		}

		private void OnEnable()
		{
			if (!string.IsNullOrEmpty(inspectorItemID))
			{
				SetupForID(inspectorItemID);
			}
		}

		private void SetupForID(string itemID)
		{
			// empty in the game too
		}

		private void Release(SelectExitEventArgs args)
		{
			grabInteractable.transform.localPosition = Vector3.zero;
			grabInteractable.transform.localRotation = Quaternion.identity;
		}
	}
}
