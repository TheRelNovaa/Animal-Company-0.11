using UnityEngine.InputSystem;
using UnityEngine;

namespace AnimalCompany
{
	public class ReverbTest : MonoBehaviour
	{
		public RandomSFX _sfx;

		private void Start()
		{
			InputAction inputAction = new InputAction(null, InputActionType.Value, "<Keyboard>/z");
			inputAction.performed += ctx => SFXManager.PlaySFX(_sfx, transform.position, 1f);
			inputAction.Enable();
		}
	}
}
