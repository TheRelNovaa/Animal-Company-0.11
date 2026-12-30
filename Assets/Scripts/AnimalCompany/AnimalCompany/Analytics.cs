using UnityEngine;
using System.Collections.Generic;
using mixpanel;

namespace AnimalCompany
{
	public static class Analytics
	{
		private static bool ANALYTICS_ENABLED = true;

		static Analytics()
		{
			Mixpanel.Register("IsEditor", Application.isEditor);
		}

		public static void Register(string propertyName, object propertyValue)
		{
			Mixpanel.Register(propertyName, ObjectToValue(propertyValue));
		}

		public static void Track(string eventName)
		{
			if (ANALYTICS_ENABLED)
			{
				Mixpanel.Track(eventName);
			}
		}

		public static void Track(string eventName, Dictionary<string, object> properties)
		{
			if (ANALYTICS_ENABLED)
			{
				Mixpanel.Track(eventName, ObjectsToValue(properties));
			}
		}

		public static void Track(string eventName, params (string, object)[] properties)
		{
			if (!ANALYTICS_ENABLED)
			{
				return;
			}
			if (properties.Length == 0)
			{
				Mixpanel.Track(eventName);
			}
			else
			{
				Mixpanel.Track(eventName, ObjectsToValue(properties));
			}
		}

		public static void Track(string eventName, string propertyName, object propertyValue)
		{
			if (ANALYTICS_ENABLED)
			{
				Mixpanel.Track(eventName, propertyName, ObjectToValue(propertyValue));
			}
		}

		private static Value ObjectsToValue(Dictionary<string, object> dict)
		{
			Value value = new Value();
			foreach (KeyValuePair<string, object> pair in dict)
			{
				value[pair.Key] = ObjectToValue(pair.Value);
			}
			return value;
		}

		private static Value ObjectsToValue((string, object)[] objects)
		{
			Value value = new Value();
			foreach ((string key, object item) in objects)
			{
				value[key] = ObjectToValue(item);
			}
			return value;
		}

		private static Value ObjectToValue(object obj)
		{
			switch (obj)
			{
				case null:
					return new Value();
				case string stringValue:
					return new Value(stringValue);
				case bool boolValue:
					return new Value(boolValue);
				case float floatValue:
					return new Value(floatValue);
				case int intValue:
					return new Value(intValue);
				case Vector3 vectorValue:
					return new Value(vectorValue);
				case double doubleValue:
					return new Value(doubleValue);
				case long longValue:
					return new Value(longValue);
				case Dictionary<string, object> dict:
				{
					Value value = new Value();
					foreach (KeyValuePair<string, object> pair in dict)
					{
						value[pair.Key] = ObjectToValue(pair.Value);
					}
					return value;
				}
				case List<object> list:
				{
					Value value = new Value();
					for (int i = 0; i < list.Count; i++)
					{
						value[i] = ObjectToValue(list[i]);
					}
					return value;
				}
				default:
					return new Value(obj.ToString());
			}
		}
	}
}
