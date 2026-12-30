using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany
{
	[RequireComponent(typeof(Collider))]
	public class AnalyticTrigger : MonoBehaviour
	{
		private static Dictionary<string, int> globalEventCount = new Dictionary<string, int>();

		private const string PREFIX = "Trigger: ";

		[Header("Events are prefixed with `Trigger: `")]
		public string eventName;

		[Tooltip("If true the event will be sent every time the trigger is entered, otherwise it will only be sent once per eventName.")]
		public bool repeatable;

		[Header("Debug")]
		[Space]
		public bool setObjectNameToEventName = true;

		private void Start()
		{
			if (string.IsNullOrEmpty(eventName))
			{
				Log.Warning(LogChannel.Analytics, "AnalyticTrigger requires an event name to function.");
				enabled = false;
				return;
			}
			gameObject.layer = LayerManager.LAYER_PLAYERONLYTRIGGER;
			if (!TryGetComponent(out Collider collider))
			{
				Log.Warning(LogChannel.Analytics, "AnalyticTrigger requires a collider to function.");
				enabled = false;
				return;
			}
			collider.isTrigger = true;
		}

		private void OnTriggerEnter(Collider other)
		{
			if (!other.CompareTag("MainCamera"))
			{
				return;
			}
			if (!repeatable && globalEventCount.ContainsKey(eventName))
			{
				return;
			}
			globalEventCount[eventName] = globalEventCount.ContainsKey(eventName) ? globalEventCount[eventName] + 1 : 1;
			Analytics.Track(PREFIX + eventName, ("Event is repeatable", repeatable), ("Event count", globalEventCount[eventName]));
		}
	}
}
