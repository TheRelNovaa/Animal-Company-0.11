using System;
using UnityEngine;

namespace AnimalCompany
{
	public class TerminalKeyInputListener : MonoBehaviour
	{
		public Action<KeyCode, TerminalKeyType> onKeyInput;

		public void AddKeyInput(KeyCode keyCode, TerminalKeyType keyType)
		{
			onKeyInput?.Invoke(keyCode, keyType);
		}
	}
}
