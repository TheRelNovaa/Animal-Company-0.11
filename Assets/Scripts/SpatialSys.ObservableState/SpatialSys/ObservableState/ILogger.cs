using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace SpatialSys.ObservableState
{
	public interface ILogger
	{
		bool IsEnabled(LogLevel level);

		void Trace(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1);

		void Debug(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1);

		void Info(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1);

		void Warning(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1);

		void Error(string message, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1);

		void Error(string message, Exception exception, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1);

		void Error(Exception exception, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1);

		void Generic(LogLevel level, string message, Exception exception = null, Dictionary<string, object> data = null, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = -1);
	}
}
