using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using SpatialSys.CommandLib;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;

namespace AnimalCompany
{
	public class TermsAgreements : MonoBehaviour
	{
		[SerializeField]
		private List<TermsGroup> _currentTerms = new List<TermsGroup>();

		[SerializeField]
		private Canvas _canvas;

		[SerializeField]
		private ScrollRect _scrollRect;

		[SerializeField]
		private TextMeshProUGUI _title;

		[SerializeField]
		private Image _buttonProgress;

		[SerializeField]
		private InputAction _scrollAxis;

		[SerializeField]
		private InputAction _acceptButton;

		private UnityEngine.XR.InputDevice _leftController;

		private UnityEngine.XR.InputDevice _rightContoller;

		private readonly InputHelpers.Button[] acceptedButtons = new InputHelpers.Button[] { InputHelpers.Button.PrimaryButton, InputHelpers.Button.SecondaryButton, InputHelpers.Button.MenuButton };

		private void Awake()
		{
			foreach (TermsGroup termsGroup in _currentTerms)
			{
				termsGroup.termsContent.gameObject.SetActive(false);
			}
			_canvas.gameObject.SetActive(false);
		}

		private void Update()
		{
			Vector3 forward = Camera.main.transform.forward.Flatten().normalized;
			Vector3 toCanvas = transform.position - Camera.main.transform.position;
			if (Vector3.Dot(forward, toCanvas.normalized) < 0.2f || toCanvas.magnitude > 2f)
			{
				transform.position = Camera.main.transform.position + forward;
				transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
			}
		}

		public Command AgreeToAllTerms(string[] termsAcceptanceNeeded)
		{
			return Commands.Coroutine(() => AgreeToAllTermsNeeded(termsAcceptanceNeeded));
		}

		private IEnumerator<Command> AgreeToAllTermsNeeded(string[] termsAcceptanceNeeded)
		{
			_canvas.gameObject.SetActive(true);
			for (int i = 0; i < termsAcceptanceNeeded.Length; i++)
			{
				string key = termsAcceptanceNeeded[i];
				TermsGroup termsGroup = null;
				// The original checks i (not j) against the list size here.
				for (int j = 0; i < _currentTerms.Count; j++)
				{
					if (_currentTerms[j].key == key)
					{
						termsGroup = _currentTerms[j];
						break;
					}
				}
				if (termsGroup != null)
				{
					yield return Commands.Coroutine(() => AgreeToTerms(termsGroup));
				}
			}
			_canvas.gameObject.SetActive(false);
		}

		private IEnumerator<Command> AgreeToTerms(TermsGroup termsGroup)
		{
			float agreeProgress = 0f;
			try
			{
				termsGroup.termsContent.gameObject.SetActive(true);
				_title.text = termsGroup.title;
				_buttonProgress.fillAmount = agreeProgress;
				_scrollRect.content = termsGroup.termsContent;
				_scrollRect.verticalNormalizedPosition = 1f;
			}
			catch (Exception ex)
			{
				Log.Error("Error agreeing to terms", ex);
				yield break;
			}
			while (agreeProgress < 1f)
			{
				try
				{
					_leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
					_rightContoller = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
					bool isAccepting = false;
					foreach (InputHelpers.Button button in acceptedButtons)
					{
						if (_leftController.IsPressed(button, out bool leftPressed))
						{
							isAccepting |= leftPressed;
						}
						if (_rightContoller.IsPressed(button, out bool rightPressed))
						{
							isAccepting |= rightPressed;
						}
					}
					isAccepting |= _acceptButton.ReadValue<float>() > 0.5f;
					agreeProgress = Mathf.Max(0f, agreeProgress + (isAccepting ? Time.deltaTime * 0.4f : -(Time.deltaTime * 0.4f)));
					float scroll = 0f;
					if (_leftController.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 leftAxis))
					{
						scroll += leftAxis.y;
					}
					if (_rightContoller.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 rightAxis))
					{
						scroll += rightAxis.y;
					}
					scroll += _scrollAxis.ReadValue<float>();
					_scrollRect.verticalNormalizedPosition += scroll * 0.1f * Time.deltaTime;
					_buttonProgress.fillAmount = Mathf.Clamp01(agreeProgress);
				}
				catch (Exception ex)
				{
					Log.Error("Error agreeing to terms", ex);
					yield break;
				}
				yield return null;
			}
			termsGroup.termsContent.gameObject.SetActive(false);
			yield return null;
		}
	}
}
