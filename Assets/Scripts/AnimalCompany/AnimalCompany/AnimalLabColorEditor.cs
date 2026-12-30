using System;
using SpatialSys.ObservableState;
using TMPro;
using UnityEngine;

namespace AnimalCompany
{
	public class AnimalLabColorEditor : MonoBehaviour
	{
		public float scrollSensitivity;

		[Space]
		public UIScrollWheel scrollRed;

		public UIScrollWheel scrollGreen;

		public UIScrollWheel scrollBlue;

		[Space]
		public TextMeshProUGUI redValueText;

		public TextMeshProUGUI greenValueText;

		public TextMeshProUGUI blueValueText;

		private void Awake()
		{
			scrollRed.onScroll = (Func<float, bool>)Delegate.Combine(scrollRed.onScroll, new Func<float, bool>(ScrollRed));
			scrollGreen.onScroll = (Func<float, bool>)Delegate.Combine(scrollGreen.onScroll, new Func<float, bool>(ScrollGreen));
			scrollBlue.onScroll = (Func<float, bool>)Delegate.Combine(scrollBlue.onScroll, new Func<float, bool>(ScrollBlue));
		}

		private void OnEnable()
		{
			App.RegisterObserver(OnDraftAvatarColorChanged, App.state.user.draftAvatar.primaryColor);
		}

		private void OnDisable()
		{
			App.DeregisterObserver(OnDraftAvatarColorChanged);
		}

		private void OnDraftAvatarColorChanged(StateChangedEventArgs args)
		{
			Color color = App.state.user.draftAvatar.primaryColor.value;
			redValueText.text = (color.r * 255f).ToString("0");
			greenValueText.text = (color.g * 255f).ToString("0");
			blueValueText.text = (color.b * 255f).ToString("0");
		}

		private bool ScrollRed(float value)
		{
			Color color = App.state.user.draftAvatar.primaryColor.value;
			color.r = Mathf.Clamp01(color.r + scrollSensitivity * value);
			App.ExecuteActionOrDelay(new SetDraftAvatarColorAction(color).SetSilent());
			return color.r != 0f && color.r != 1f;
		}

		private bool ScrollGreen(float value)
		{
			Color color = App.state.user.draftAvatar.primaryColor.value;
			color.g = Mathf.Clamp01(color.g + scrollSensitivity * value);
			App.ExecuteActionOrDelay(new SetDraftAvatarColorAction(color).SetSilent());
			return color.g != 0f && color.g != 1f;
		}

		private bool ScrollBlue(float value)
		{
			Color color = App.state.user.draftAvatar.primaryColor.value;
			color.b = Mathf.Clamp01(color.b + scrollSensitivity * value);
			App.ExecuteActionOrDelay(new SetDraftAvatarColorAction(color).SetSilent());
			return color.b != 0f && color.b != 1f;
		}
	}
}
