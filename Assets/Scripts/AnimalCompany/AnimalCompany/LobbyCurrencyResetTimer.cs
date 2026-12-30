using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using SpatialSys.CommandLib;
using SpatialSys.ObservableState;
using TMPro;
using UnityEngine;

namespace AnimalCompany
{
	public class LobbyCurrencyResetTimer : MonoBehaviour
	{
		[SerializeField]
		private TextMeshProUGUI _textTMPUGUI;

		[SerializeField]
		private TextMeshProUGUI _textTMPUGUIGuide;

		private CommandHandle _commandHandle = CommandHandle.Default;

		private void Awake()
		{
			App.RegisterObserver(HandleSoftCurrencyResetTimeChanged, App.state.softCurrencyResetTime);
		}

		private void OnDestroy()
		{
			App.DeregisterObserver(HandleSoftCurrencyResetTimeChanged);
			_commandHandle.Cancel();
		}

		private void HandleSoftCurrencyResetTimeChanged(StateChangedEventArgs args)
		{
			_commandHandle.Cancel();
			_commandHandle = App.ExecuteCommand(Commands.Coroutine(LobbyCurrencyResetTimerCmd));
		}

		private IEnumerator<Command> LobbyCurrencyResetTimerCmd()
		{
			DateTime localResetTime = App.state.softCurrencyResetTime.value.ToLocalTime();
			TimeSpan timeUntilReset = App.state.softCurrencyResetTime.value - DateTime.UtcNow;
			_textTMPUGUIGuide.text = "Next reset is " + (timeUntilReset.TotalDays < 1.0 ? "Today" : string.Format("on {0}", localResetTime.DayOfWeek));
			while (true)
			{
				TimeSpan timeLeft = App.state.softCurrencyResetTime.value - DateTime.UtcNow;
				if (timeLeft.TotalSeconds <= 0.0)
				{
					_textTMPUGUIGuide.text = "Resets after updating the app!";
					_textTMPUGUI.text = "";
					yield break;
				}
				string text;
				if (timeLeft.TotalDays > 1.0)
				{
					text = string.Format("{0}d {1:00}:{2:00}:{3:00}", (int)timeLeft.TotalDays, timeLeft.Hours, timeLeft.Minutes, timeLeft.Seconds);
				}
				else if (timeLeft.TotalHours > 1.0)
				{
					text = string.Format("{0:00}:{1:00}:{2:00}", timeLeft.Hours, timeLeft.Minutes, timeLeft.Seconds);
				}
				else
				{
					text = string.Format("{0:00}:{1:00}", timeLeft.Minutes, timeLeft.Seconds);
				}
				_textTMPUGUI.text = text;
				yield return Commands.WaitForSeconds(1f);
			}
		}
	}
}
