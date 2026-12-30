using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany
{
	public class PlayerFingerValueReceiver : MonoBehaviour
	{
		public class FingerValues
		{
			public bool isThumbTouched;

			public bool isThumbPressed;

			public float triggerValue;

			public float gripValue;

			public float thumbValue => isThumbPressed ? 1f : isThumbTouched ? 0.1f : 0f;

			public float indexValue => triggerValue;

			public float middleValue => gripValue;
		}

		public Dictionary<HandSide, FingerValues> handValues = new Dictionary<HandSide, FingerValues>();

		public Action<float[]> onAnyFingerValuesChanged;

		private void Awake()
		{
			handValues.Add(HandSide.Left, new FingerValues());
			handValues.Add(HandSide.Right, new FingerValues());
			XRInputManager.onLeftTriggerValueChanged += HandleLeftTriggerValueChanged;
			XRInputManager.onLeftGripValueChanged += HandleLeftGripValueChanged;
			XRInputManager.onRightTriggerValueChanged += HandleRightTriggerValueChanged;
			XRInputManager.onRightGripValueChanged += HandleRightGripValueChanged;
			XRInputManager.onLeftPrimaryButtonTouched += HandleLeftThumbTouched;
			XRInputManager.onLeftSecondaryButtonTouched += HandleLeftThumbTouched;
			XRInputManager.onLeftJoystickTouched += HandleLeftThumbTouched;
			XRInputManager.onLeftPrimaryButtonUntouched += HandleLeftThumbUntouched;
			XRInputManager.onLeftSecondaryButtonUntouched += HandleLeftThumbUntouched;
			XRInputManager.onLeftJoystickUntouched += HandleLeftThumbUntouched;
			XRInputManager.onRightPrimaryButtonTouched += HandleRightThumbTouched;
			XRInputManager.onRightSecondaryButtonTouched += HandleRightThumbTouched;
			XRInputManager.onRightJoystickTouched += HandleRightThumbTouched;
			XRInputManager.onRightPrimaryButtonUntouched += HandleRightThumbUntouched;
			XRInputManager.onRightSecondaryButtonUntouched += HandleRightThumbUntouched;
			XRInputManager.onRightJoystickUntouched += HandleRightThumbUntouched;
			XRInputManager.onLeftPrimaryButtonPressed += HandleLeftThumbPressed;
			XRInputManager.onLeftSecondaryButtonPressed += HandleLeftThumbPressed;
			XRInputManager.onLeftPrimaryButtonReleased += HandleLeftThumbReleased;
			XRInputManager.onLeftSecondaryButtonReleased += HandleLeftThumbReleased;
			XRInputManager.onRightPrimaryButtonPressed += HandleRightThumbPressed;
			XRInputManager.onRightSecondaryButtonPressed += HandleRightThumbPressed;
			XRInputManager.onRightPrimaryButtonReleased += HandleRightThumbReleased;
			XRInputManager.onRightSecondaryButtonReleased += HandleRightThumbReleased;
		}

		private void OnDestroy()
		{
			XRInputManager.onLeftTriggerValueChanged -= HandleLeftTriggerValueChanged;
			XRInputManager.onLeftGripValueChanged -= HandleLeftGripValueChanged;
			XRInputManager.onRightTriggerValueChanged -= HandleRightTriggerValueChanged;
			XRInputManager.onRightGripValueChanged -= HandleRightGripValueChanged;
			XRInputManager.onLeftPrimaryButtonTouched -= HandleLeftThumbTouched;
			XRInputManager.onLeftSecondaryButtonTouched -= HandleLeftThumbTouched;
			XRInputManager.onLeftJoystickTouched -= HandleLeftThumbTouched;
			XRInputManager.onLeftPrimaryButtonUntouched -= HandleLeftThumbUntouched;
			XRInputManager.onLeftSecondaryButtonUntouched -= HandleLeftThumbUntouched;
			XRInputManager.onLeftJoystickUntouched -= HandleLeftThumbUntouched;
			XRInputManager.onRightPrimaryButtonTouched -= HandleRightThumbTouched;
			XRInputManager.onRightSecondaryButtonTouched -= HandleRightThumbTouched;
			XRInputManager.onRightJoystickTouched -= HandleRightThumbTouched;
			XRInputManager.onRightPrimaryButtonUntouched -= HandleRightThumbUntouched;
			XRInputManager.onRightSecondaryButtonUntouched -= HandleRightThumbUntouched;
			XRInputManager.onRightJoystickUntouched -= HandleRightThumbUntouched;
			XRInputManager.onLeftPrimaryButtonPressed -= HandleLeftThumbPressed;
			XRInputManager.onLeftSecondaryButtonPressed -= HandleLeftThumbPressed;
			XRInputManager.onLeftPrimaryButtonReleased -= HandleLeftThumbReleased;
			XRInputManager.onLeftSecondaryButtonReleased -= HandleLeftThumbReleased;
			XRInputManager.onRightPrimaryButtonPressed -= HandleRightThumbPressed;
			XRInputManager.onRightSecondaryButtonPressed -= HandleRightThumbPressed;
			XRInputManager.onRightPrimaryButtonReleased -= HandleRightThumbReleased;
			XRInputManager.onRightSecondaryButtonReleased -= HandleRightThumbReleased;
		}

		private float[] GetFingerValues()
		{
			return new float[]
			{
				handValues[HandSide.Left].thumbValue,
				handValues[HandSide.Left].indexValue,
				handValues[HandSide.Left].middleValue,
				handValues[HandSide.Right].thumbValue,
				handValues[HandSide.Right].indexValue,
				handValues[HandSide.Right].middleValue
			};
		}

		private void HandleLeftTriggerValueChanged(float value)
		{
			handValues[HandSide.Left].triggerValue = value;
			onAnyFingerValuesChanged?.Invoke(GetFingerValues());
		}

		private void HandleLeftGripValueChanged(float value)
		{
			handValues[HandSide.Left].gripValue = value;
			onAnyFingerValuesChanged?.Invoke(GetFingerValues());
		}

		private void HandleRightTriggerValueChanged(float value)
		{
			handValues[HandSide.Right].triggerValue = value;
			onAnyFingerValuesChanged?.Invoke(GetFingerValues());
		}

		private void HandleRightGripValueChanged(float value)
		{
			handValues[HandSide.Right].gripValue = value;
			onAnyFingerValuesChanged?.Invoke(GetFingerValues());
		}

		private void HandleLeftThumbTouched()
		{
			handValues[HandSide.Left].isThumbTouched = true;
			onAnyFingerValuesChanged?.Invoke(GetFingerValues());
		}

		private void HandleLeftThumbUntouched()
		{
			handValues[HandSide.Left].isThumbTouched = false;
			onAnyFingerValuesChanged?.Invoke(GetFingerValues());
		}

		private void HandleRightThumbTouched()
		{
			handValues[HandSide.Right].isThumbTouched = true;
			onAnyFingerValuesChanged?.Invoke(GetFingerValues());
		}

		private void HandleRightThumbUntouched()
		{
			handValues[HandSide.Right].isThumbTouched = false;
			onAnyFingerValuesChanged?.Invoke(GetFingerValues());
		}

		private void HandleLeftThumbPressed()
		{
			handValues[HandSide.Left].isThumbPressed = true;
			onAnyFingerValuesChanged?.Invoke(GetFingerValues());
		}

		private void HandleLeftThumbReleased()
		{
			handValues[HandSide.Left].isThumbPressed = false;
			onAnyFingerValuesChanged?.Invoke(GetFingerValues());
		}

		private void HandleRightThumbPressed()
		{
			handValues[HandSide.Right].isThumbPressed = true;
			onAnyFingerValuesChanged?.Invoke(GetFingerValues());
		}

		private void HandleRightThumbReleased()
		{
			handValues[HandSide.Right].isThumbPressed = false;
			onAnyFingerValuesChanged?.Invoke(GetFingerValues());
		}
	}
}
