using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;

namespace AnimalCompany
{
	public class XRInputManager : MonoBehaviour
	{
		private static XRInputManager _instance;

		public static Action<float> onLeftTriggerValueChanged;

		public static Action<float> onRightTriggerValueChanged;

		public static Action<float> onLeftGripValueChanged;

		public static Action<float> onRightGripValueChanged;

		public static Action onLeftTriggerTouched;

		public static Action onLeftTriggerUntouched;

		public static Action onRightTriggerTouched;

		public static Action onRightTriggerUntouched;

		public static Action onLeftTriggerButtonPressed;

		public static Action onLeftTriggerButtonReleased;

		public static Action onRightTriggerButtonPressed;

		public static Action onRightTriggerButtonReleased;

		public static Action onLeftGripButtonPressed;

		public static Action onLeftGripButtonReleased;

		public static Action onRightGripButtonPressed;

		public static Action onRightGripButtonReleased;

		public static Action onLeftPrimaryButtonPressed;

		public static Action onLeftPrimaryButtonReleased;

		public static Action onRightPrimaryButtonPressed;

		public static Action onRightPrimaryButtonReleased;

		public static Action onLeftPrimaryButtonTouched;

		public static Action onLeftPrimaryButtonUntouched;

		public static Action onRightPrimaryButtonTouched;

		public static Action onRightPrimaryButtonUntouched;

		public static Action onLeftSecondaryButtonPressed;

		public static Action onLeftSecondaryButtonReleased;

		public static Action onRightSecondaryButtonPressed;

		public static Action onRightSecondaryButtonReleased;

		public static Action onLeftSecondaryButtonTouched;

		public static Action onLeftSecondaryButtonUntouched;

		public static Action onRightSecondaryButtonTouched;

		public static Action onRightSecondaryButtonUntouched;

		public static Action onLeftJoystickClickPressed;

		public static Action onLeftJoystickClickReleased;

		public static Action onRightJoystickClickPressed;

		public static Action onRightJoystickClickReleased;

		public static Action onLeftJoystickTouched;

		public static Action onLeftJoystickUntouched;

		public static Action onRightJoystickTouched;

		public static Action onRightJoystickUntouched;

		public static Action onMenuButtonPressed;

		public static Action onMenuButtonReleased;

		[SerializeField]
		[Header("XR Controller")]
		private XRController _xrControllerLeft;

		[SerializeField]
		private XRController _xrControllerRight;

		private Dictionary<InputFeatureUsage<bool>, bool> _buttonValuesLeft = new Dictionary<InputFeatureUsage<bool>, bool>();

		private Dictionary<InputFeatureUsage<bool>, bool> _buttonValuesRight = new Dictionary<InputFeatureUsage<bool>, bool>();

		private Dictionary<InputFeatureUsage<float>, float> _buttonFloatValuesLeft = new Dictionary<InputFeatureUsage<float>, float>();

		private Dictionary<InputFeatureUsage<float>, float> _buttonFloatValuesRight = new Dictionary<InputFeatureUsage<float>, float>();

		private static XRController GetXRController(HandSide side)
		{
			return side == HandSide.Left ? _instance._xrControllerLeft : _instance._xrControllerRight;
		}

		private void Awake()
		{
			if (_instance == null)
			{
				_instance = this;
			}
			else
			{
				Destroy(this);
			}
		}

		private void OnDestroy()
		{
			_instance = null;
		}

		public static void SendHapticImpulse(HandSide side, float amplitude, float duration)
		{
			GetXRController(side).SendHapticImpulse(amplitude, duration);
		}

		public static void SendHapticImpulse(AttachedLocation location, float amplitude, float duration)
		{
			SendHapticImpulse(location == AttachedLocation.LeftHand ? HandSide.Left : HandSide.Right, amplitude, duration);
		}

		private void Update()
		{
			GetButtonValue(HandSide.Left, CommonUsages.trigger, onLeftTriggerValueChanged);
			GetButtonValue(HandSide.Right, CommonUsages.trigger, onRightTriggerValueChanged);
			GetButtonValue(HandSide.Left, CommonUsages.grip, onLeftGripValueChanged);
			GetButtonValue(HandSide.Right, CommonUsages.grip, onRightGripValueChanged);
			GetButtonEvent(HandSide.Left, Unity.XR.Oculus.OculusUsages.indexTouch, onLeftTriggerTouched, onLeftTriggerUntouched);
			GetButtonEvent(HandSide.Right, Unity.XR.Oculus.OculusUsages.indexTouch, onRightTriggerTouched, onRightTriggerUntouched);
			GetButtonEvent(HandSide.Left, CommonUsages.primaryButton, onLeftPrimaryButtonPressed, onLeftPrimaryButtonReleased);
			GetButtonEvent(HandSide.Right, CommonUsages.primaryButton, onRightPrimaryButtonPressed, onRightPrimaryButtonReleased);
			GetButtonEvent(HandSide.Left, CommonUsages.primaryTouch, onLeftPrimaryButtonTouched, onLeftPrimaryButtonUntouched);
			GetButtonEvent(HandSide.Right, CommonUsages.primaryTouch, onRightPrimaryButtonTouched, onRightPrimaryButtonUntouched);
			GetButtonEvent(HandSide.Left, CommonUsages.gripButton, onLeftGripButtonPressed, onLeftGripButtonReleased);
			GetButtonEvent(HandSide.Right, CommonUsages.gripButton, onRightGripButtonPressed, onRightGripButtonReleased);
			GetButtonEvent(HandSide.Left, CommonUsages.triggerButton, onLeftTriggerButtonPressed, onLeftTriggerButtonReleased);
			GetButtonEvent(HandSide.Right, CommonUsages.triggerButton, onRightTriggerButtonPressed, onRightTriggerButtonReleased);
			GetButtonEvent(HandSide.Left, CommonUsages.secondaryButton, onLeftSecondaryButtonPressed, onLeftSecondaryButtonReleased);
			GetButtonEvent(HandSide.Right, CommonUsages.secondaryButton, onRightSecondaryButtonPressed, onRightSecondaryButtonReleased);
			GetButtonEvent(HandSide.Left, CommonUsages.secondaryTouch, onLeftSecondaryButtonTouched, onLeftSecondaryButtonUntouched);
			GetButtonEvent(HandSide.Right, CommonUsages.secondaryTouch, onRightSecondaryButtonTouched, onRightSecondaryButtonUntouched);
			GetButtonEvent(HandSide.Left, CommonUsages.primary2DAxisClick, onLeftJoystickClickPressed, onLeftJoystickClickReleased);
			GetButtonEvent(HandSide.Right, CommonUsages.primary2DAxisClick, onRightJoystickClickPressed, onRightJoystickClickReleased);
			GetButtonEvent(HandSide.Left, CommonUsages.primary2DAxisTouch, onLeftJoystickTouched, onLeftJoystickUntouched);
			GetButtonEvent(HandSide.Right, CommonUsages.primary2DAxisTouch, onRightJoystickTouched, onRightJoystickUntouched);
			GetButtonEvent(HandSide.Left, CommonUsages.menuButton, onMenuButtonPressed, onMenuButtonReleased);
		}

		private void GetButtonEvent(HandSide side, InputFeatureUsage<bool> inputFeatureUsage, Action onPressed, Action onReleased)
		{
			Dictionary<InputFeatureUsage<bool>, bool> buttonValues = side == HandSide.Left ? _buttonValuesLeft : _buttonValuesRight;
			XRController controller = side == HandSide.Left ? _xrControllerLeft : _xrControllerRight;
			if (!buttonValues.ContainsKey(inputFeatureUsage))
			{
				buttonValues.Add(inputFeatureUsage, false);
			}
			controller.inputDevice.TryGetFeatureValue(inputFeatureUsage, out bool value);
			if (buttonValues[inputFeatureUsage] != value)
			{
				buttonValues[inputFeatureUsage] = value;
				if (buttonValues[inputFeatureUsage])
				{
					onPressed?.Invoke();
				}
				else
				{
					onReleased?.Invoke();
				}
			}
		}

		private void GetButtonValue(HandSide side, InputFeatureUsage<float> inputFeatureUsage, Action<float> onValueChanged)
		{
			Dictionary<InputFeatureUsage<float>, float> buttonValues = side == HandSide.Left ? _buttonFloatValuesLeft : _buttonFloatValuesRight;
			XRController controller = side == HandSide.Left ? _xrControllerLeft : _xrControllerRight;
			if (!buttonValues.ContainsKey(inputFeatureUsage))
			{
				buttonValues.Add(inputFeatureUsage, 0f);
			}
			controller.inputDevice.TryGetFeatureValue(inputFeatureUsage, out float value);
			if (buttonValues[inputFeatureUsage] != value)
			{
				buttonValues[inputFeatureUsage] = value;
				onValueChanged?.Invoke(value);
			}
		}

		public static bool GetJoystickValue(HandSide side, out Vector2 value)
		{
			return TryGetFeatureValue(side, CommonUsages.primary2DAxis, out value);
		}

		private static bool TryGetFeatureValue(HandSide side, InputFeatureUsage<Vector2> inputFeatureUsage, out Vector2 value)
		{
			return GetXRController(side).inputDevice.TryGetFeatureValue(inputFeatureUsage, out value);
		}
	}
}
