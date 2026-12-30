using System.Collections.Generic;
using Fusion.XR.Host.Rig;
using UnityEngine.InputSystem;

namespace Fusion.XR.Host
{
	public static class InputSystemExtensions
	{
		public static void EnableWithDefaultXRBindings(this InputActionProperty property, List<string> bindings = null, List<string> leftBindings = null, List<string> rightBindings = null)
		{
			if (property.reference == null && property.action.bindings.Count == 0)
			{
				if (bindings == null)
				{
					bindings = new List<string>();
				}
				if (leftBindings != null)
				{
					foreach (string binding in leftBindings)
					{
						bindings.Add("<XRController>{LeftHand}/" + binding.TrimStart('/'));
					}
				}
				if (rightBindings != null)
				{
					foreach (string binding in rightBindings)
					{
						bindings.Add("<XRController>{RightHand}/" + binding.TrimStart('/'));
					}
				}
				foreach (string binding in bindings)
				{
					property.action.AddBinding(binding);
				}
			}
			if (property.action != null)
			{
				property.action.Enable();
			}
		}

		public static void EnableWithDefaultXRBindings(this InputActionProperty property, RigPart side, List<string> bindings)
		{
			if (side == RigPart.LeftController)
			{
				property.EnableWithDefaultXRBindings(leftBindings: bindings);
			}
			else if (side == RigPart.RightController)
			{
				property.EnableWithDefaultXRBindings(rightBindings: bindings);
			}
		}
	}
}
