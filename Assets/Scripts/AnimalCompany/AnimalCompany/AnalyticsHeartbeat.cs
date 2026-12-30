using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace AnimalCompany
{
	public class AnalyticsHeartbeat : MonoBehaviour
	{
		private const float INTERVAL_SECONDS = 60f;

		private IEnumerator Start()
		{
			while (true)
			{
				Analytics.Track("Heartbeat");
				yield return new WaitForSeconds(INTERVAL_SECONDS);
			}
		}
	}
}
