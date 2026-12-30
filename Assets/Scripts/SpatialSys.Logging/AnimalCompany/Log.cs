using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using SimpleJSON;
using UnityEngine;

namespace AnimalCompany
{
	public class Log : MonoBehaviour
	{
		private const float UNCAUGHT_EXCEPTION_LOGGING_INTERVAL_SECONDS = 30f;

		public static Dictionary<string, object> defaultMetadataFields = new Dictionary<string, object>();

		private static int _frameNumber;

		private static Thread _mainThread;

		private static string _logFilePathPrefix;

		private static Dictionary<UncaughtException, UncaughtExceptionInfo> _uncaughtExceptions = new Dictionary<UncaughtException, UncaughtExceptionInfo>();

		public static LogLevel logLevel { get; set; } = LogLevel.Debug;

		public static LogChannel logChannelFlags { get; set; } = (LogChannel)(-1);

		public static LogLevel remoteLogLevel { get; set; }

		public static LogChannel remoteLogChannelFlags { get; set; }

		public static bool disableUncaughtExceptionLogging { get; set; }

		private void Awake()
		{
			_mainThread = Thread.CurrentThread;
			Application.logMessageReceived += (condition, stackTrace, type) =>
			{
				if (type == LogType.Exception)
				{
					ProcessUncaughtException(condition, stackTrace);
				}
			};
		}

		private static int Color32ToRGB24(Color32 c)
		{
			return (c.r << 16) | (c.g << 8) | c.b;
		}

		private static string Color32ToRGBString(Color32 c)
		{
			return string.Format("#{0:X6}", Color32ToRGB24(c));
		}

		private void Update()
		{
			_frameNumber = Time.frameCount;
			Logging.Loggly.Update();
		}

		static Log()
		{
			InitializeCodebaseFilePathPrefix();
		}

		private static void InitializeCodebaseFilePathPrefix([CallerFilePath] string filePath = "")
		{
			int index = filePath.IndexOf("monke-unity");
			_logFilePathPrefix = filePath.Substring(0, index + "monke-unity".Length);
		}

		public static bool IsEnabled(LogLevel level, LogChannel channel)
		{
			return LocalLogEnabled(level, channel) || RemoteLogEnabled(level, channel);
		}

		public static void Trace(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(LogLevel.Trace, LogChannel.Default, message, null, data, filePath, memberName, lineNumber);
		}

		public static void Trace(LogChannel channel, string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(LogLevel.Trace, channel, message, null, data, filePath, memberName, lineNumber);
		}

		public static void Debug(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(LogLevel.Debug, LogChannel.Default, message, null, data, filePath, memberName, lineNumber);
		}

		public static void Debug(LogChannel channel, string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(LogLevel.Debug, channel, message, null, data, filePath, memberName, lineNumber);
		}

		public static void Info(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(LogLevel.Info, LogChannel.Default, message, null, data, filePath, memberName, lineNumber);
		}

		public static void Info(LogChannel channel, string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(LogLevel.Info, channel, message, null, data, filePath, memberName, lineNumber);
		}

		public static void Warning(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(LogLevel.Warning, LogChannel.Default, message, null, data, filePath, memberName, lineNumber);
		}

		public static void Warning(LogChannel channel, string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(LogLevel.Warning, channel, message, null, data, filePath, memberName, lineNumber);
		}

		public static void Error(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(LogLevel.Error, LogChannel.Default, message, null, data, filePath, memberName, lineNumber);
		}

		public static void Error(string message, Exception exception, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(LogLevel.Error, LogChannel.Default, message, exception, data, filePath, memberName, lineNumber);
		}

		public static void Error(Exception exception, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(LogLevel.Error, LogChannel.Default, null, exception, data, filePath, memberName, lineNumber);
		}

		public static void Error(LogChannel channel, Exception exception, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(LogLevel.Error, channel, null, exception, data, filePath, memberName, lineNumber);
		}

		public static void Error(LogChannel channel, string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(LogLevel.Error, channel, message, null, data, filePath, memberName, lineNumber);
		}

		public static void Error(LogChannel channel, string message, Exception exception, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(LogLevel.Error, channel, message, exception, data, filePath, memberName, lineNumber);
		}

		public static void Generic(LogLevel level, string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(level, LogChannel.Default, message, null, data, filePath, memberName, lineNumber);
		}

		public static void Generic(LogLevel level, string message, Exception exception = null, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(level, LogChannel.Default, message, exception, data, filePath, memberName, lineNumber);
		}

		public static void Generic(LogLevel level, LogChannel channel, string message, Exception exception = null, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			DoLog(level, channel, message, exception, data, filePath, memberName, lineNumber);
		}

		public static void ProcessUncaughtException(string message, string stackTrace)
		{
			if (disableUncaughtExceptionLogging)
			{
				return;
			}
			lock (_uncaughtExceptions)
			{
				UncaughtException key = new UncaughtException
				{
					message = message,
					stackTrace = stackTrace
				};
				if (_uncaughtExceptions.TryGetValue(key, out UncaughtExceptionInfo info))
				{
					info.hitCount++;
					if (Time.time - info.lastTimeLogged < UNCAUGHT_EXCEPTION_LOGGING_INTERVAL_SECONDS)
					{
						return;
					}
					info.lastTimeLogged = Time.time;
				}
				else
				{
					info = new UncaughtExceptionInfo
					{
						hitCount = 1,
						lastTimeLogged = Time.time
					};
					_uncaughtExceptions.Add(key, info);
				}
				JSONObject json = new JSONObject();
				json.Add("LogLevel", LogLevel.Error.ToString());
				json.Add("LogChannel", LogChannel.UncaughtExceptions.ToString());
				json.Add("LogMessage", message ?? "");
				json.Add("FrameNumber", _frameNumber);
				json.Add("IsMainThread", Thread.CurrentThread == _mainThread);
				json.Add("HitCount", info.hitCount);
				string[] parts = message.Split(new char[] { ':' }, 2, StringSplitOptions.RemoveEmptyEntries);
				JSONObject exceptionJSON = new JSONObject();
				exceptionJSON.Add("Type", parts[0]);
				exceptionJSON.Add("Message", parts[1]);
				exceptionJSON.Add("StackTrace", stackTrace);
				json.Add("Exception", exceptionJSON);
				AddFields(json, defaultMetadataFields);
				Logging.Loggly.QueueLog(json);
			}
		}

		private static bool LocalLogEnabled(LogLevel level, LogChannel channel)
		{
			return level != LogLevel.None && (channel & ~logChannelFlags) == 0 && level <= logLevel;
		}

		private static bool RemoteLogEnabled(LogLevel level, LogChannel channel)
		{
			return level != LogLevel.None && (channel & ~remoteLogChannelFlags) == 0 && level <= remoteLogLevel;
		}

		private static void DoLog(LogLevel level, LogChannel channel, string message, Exception exception, Dictionary<string, object> data, string filePath, string memberName, int lineNumber)
		{
			if (LocalLogEnabled(level, channel))
			{
				LogLocal(level, channel, message, exception, data);
			}
			if (RemoteLogEnabled(level, channel))
			{
				LogRemote(level, channel, message, exception, data, filePath, memberName, lineNumber);
			}
		}

		private static void LogLocal(LogLevel level, LogChannel channel, string message, Exception exception, Dictionary<string, object> data)
		{
			StringBuilder builder = new StringBuilder();
			if (message != null)
			{
				builder.Append(message);
				if (exception != null)
				{
					builder.AppendLine();
					builder.AppendLine();
				}
			}
			if (exception != null)
			{
				builder.Append(FormatException(exception));
			}
			if (data != null)
			{
				builder.AppendLine();
				builder.AppendLine();
				builder.Append("Data:");
				builder.Append(FormatDictionary(data));
			}
			builder.AppendLine();
			string text = string.Format("[{0}] [{1}] {2}", _frameNumber, channel, builder.ToString());
			switch (level)
			{
				case LogLevel.Error:
					UnityEngine.Debug.LogError(text);
					break;
				case LogLevel.Warning:
					UnityEngine.Debug.LogWarning(text);
					break;
				case LogLevel.Info:
				case LogLevel.Debug:
				case LogLevel.Trace:
					UnityEngine.Debug.Log(text);
					break;
			}
		}

		private static void LogRemote(LogLevel level, LogChannel channel, string message, Exception exception, Dictionary<string, object> data, string filePath, string memberName, int lineNumber)
		{
			JSONObject json = new JSONObject();
			json.Add("LogLevel", level.ToString());
			json.Add("LogChannel", channel.ToString());
			json.Add("LogSource", string.Format("{0}:{1} ({2})", filePath.Substring(_logFilePathPrefix.Length), lineNumber, memberName));
			json.Add("FrameNumber", _frameNumber);
			json.Add("IsMainThread", Thread.CurrentThread == _mainThread);
			if (message != null)
			{
				json.Add("LogMessage", message);
			}
			else if (exception != null)
			{
				json.Add("LogMessage", string.Format("[Exception] {0}: {1}", exception.GetType(), exception.Message));
			}
			if (level == LogLevel.Error || level == LogLevel.Warning)
			{
				json.Add("StackTrace", StackTraceUtility.ExtractStackTrace());
			}
			if (exception != null)
			{
				json.Add("Exception", ExceptionToJSON(exception));
			}
			if (data != null)
			{
				JSONObject dataJSON = new JSONObject();
				AddFields(dataJSON, data);
				json.Add("LogData", dataJSON);
			}
			AddFields(json, defaultMetadataFields);
			Logging.Loggly.QueueLog(json);
		}

		private static StringBuilder FormatException(Exception exception)
		{
			StringBuilder builder = new StringBuilder();
			builder.Append(string.Format("{0}: {1}", exception.GetType(), exception.Message));
			if (exception.StackTrace != null)
			{
				builder.AppendLine();
				builder.Append(exception.StackTrace);
			}
			if (exception.Data != null && exception.Data.Count != 0)
			{
				builder.AppendLine();
				builder.AppendLine();
				builder.Append("Exception Data:");
				builder.Append(FormatDictionary(exception.Data));
			}
			if (exception.InnerException != null)
			{
				builder.AppendLine();
				builder.AppendLine();
				builder.Append("Inner Exception: ");
				builder.Append(FormatException(exception.InnerException));
			}
			return builder;
		}

		private static JSONObject ExceptionToJSON(Exception exception)
		{
			JSONObject json = new JSONObject();
			json.Add("Type", exception.GetType().ToString());
			json.Add("Message", exception.Message);
			json.Add("StackTrace", exception.StackTrace ?? "null");
			json.Add("Data", FormatDictionary(exception.Data).ToString());
			if (exception.InnerException != null)
			{
				json.Add("InnerException", ExceptionToJSON(exception.InnerException));
			}
			return json;
		}

		private static StringBuilder FormatDictionary(IDictionary dictionary)
		{
			StringBuilder builder = new StringBuilder();
			foreach (DictionaryEntry entry in dictionary)
			{
				builder.AppendLine();
				builder.Append(string.Format(" - {0}={1}", entry.Key, entry.Value));
			}
			return builder;
		}

		private static void AddFields(JSONObject json, IDictionary data)
		{
			if (data == null)
			{
				return;
			}
			foreach (DictionaryEntry entry in data)
			{
				switch (entry.Value)
				{
					case int intValue:
						json.Add(entry.Key.ToString(), intValue);
						break;
					case long longValue:
						json.Add(entry.Key.ToString(), Convert.ToInt32(longValue));
						break;
					case float floatValue:
						json.Add(entry.Key.ToString(), floatValue);
						break;
					case bool boolValue:
						json.Add(entry.Key.ToString(), boolValue);
						break;
					case Exception exception:
						json.Add(entry.Key.ToString(), FormatException(exception).ToString());
						break;
					default:
						json.Add(entry.Key.ToString(), entry.Value != null ? entry.Value.ToString() : "null");
						break;
				}
			}
		}
	}
}
