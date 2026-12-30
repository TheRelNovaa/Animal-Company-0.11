using UnityEngine;
using ILogger = SpatialSys.ObservableState.ILogger;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using SpatialSys.ObservableState;

namespace AnimalCompany.Logging
{
	public class ChannelLogger : ILogger
	{
		public LogChannel logChannel { get; private set; }

		public ChannelLogger(LogChannel logChannel)
		{
			this.logChannel = logChannel;
		}

		private LogLevel ConvertLogLevel(SpatialSys.ObservableState.LogLevel level)
		{
			return (LogLevel)level;
		}

		public bool IsEnabled(SpatialSys.ObservableState.LogLevel level)
		{
			return Log.IsEnabled(ConvertLogLevel(level), logChannel);
		}

		public void Trace(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			Log.Trace(logChannel, message, data, filePath, memberName, lineNumber);
		}

		public void Debug(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			Log.Debug(logChannel, message, data, filePath, memberName, lineNumber);
		}

		public void Info(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			Log.Info(logChannel, message, data, filePath, memberName, lineNumber);
		}

		public void Warning(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			Log.Warning(logChannel, message, data, filePath, memberName, lineNumber);
		}

		public void Error(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			Log.Error(logChannel, message, data, filePath, memberName, lineNumber);
		}

		public void Error(string message, Exception exception, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			Log.Error(logChannel, message, exception, data, filePath, memberName, lineNumber);
		}

		public void Error(Exception exception, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			Log.Error(logChannel, exception, data, filePath, memberName, lineNumber);
		}

		public void Generic(SpatialSys.ObservableState.LogLevel level, string message, Exception exception = null, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
			Log.Generic(ConvertLogLevel(level), logChannel, message, exception, data, filePath, memberName, lineNumber);
		}
	}
}
