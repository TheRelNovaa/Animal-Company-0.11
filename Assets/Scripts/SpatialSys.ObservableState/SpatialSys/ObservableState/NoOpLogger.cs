using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace SpatialSys.ObservableState
{
	public class NoOpLogger : ILogger
	{
		public void Debug(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
		}

		public void Error(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
		}

		public void Error(string message, Exception exception, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
		}

		public void Error(Exception exception, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
		}

		public void Generic(LogLevel level, string message, Exception exception = null, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
		}

		public void Info(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
		}

		public bool IsEnabled(LogLevel level)
		{
			return false;
		}

		public void Trace(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
		}

		public void Warning(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1)
		{
		}
	}
}
