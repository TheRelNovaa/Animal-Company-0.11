using System.Linq;
using UnityEngine;
using System.Globalization;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using SimpleJSON;
using UnityEngine.Networking;

namespace AnimalCompany.Logging
{
	public static class Loggly
	{
		private const int MAX_EVENT_LENGTH_BYTES = 1048576;

		private const int MAX_BULK_LOG_LENGTH_BYTES = 5242880;

		private const float MIN_TIME_BETWEEN_LOGS_SEC = 30f;

		private static readonly Encoding LOG_ENCODING = Encoding.UTF8;

		private static readonly byte[] NEW_LINE = LOG_ENCODING.GetBytes("\n");

		private static ConcurrentQueue<byte[]> _queue = new ConcurrentQueue<byte[]>();

		private static MemoryStream _logglyBulkLog = new MemoryStream();

		private static UnityWebRequest _currentRequest;

		private static string _envTag = "development";

		private static string _url;

		private static float _lastLogTime;

		public static string envTag
		{
			get
			{
				return _envTag;
			}
			set
			{
				_envTag = value;
				RefreshLogglyURL();
			}
		}

		static Loggly()
		{
			RefreshLogglyURL();
		}

		private static void RefreshLogglyURL()
		{
			_url = "https://logs-01.loggly.com/bulk/" + CUSTOMER_TOKEN + "/tag/animalcompany,bulk";
			if (!string.IsNullOrEmpty(_envTag))
			{
				_url = _url + "," + _envTag;
			}
			_url += ",store";
			_url += "/";
		}

		public static void QueueLog(JSONObject logJSON)
		{
			if (string.IsNullOrEmpty(CUSTOMER_TOKEN))
			{
				return;
			}
			logJSON.Add("Timestamp", DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.ffffffK", CultureInfo.InvariantCulture));
			byte[] bytes = LOG_ENCODING.GetBytes(logJSON.ToString());
			if (bytes.Length > MAX_EVENT_LENGTH_BYTES)
			{
				Log.Error("Log exceeds maximum length; stripping data fields and truncating message: " + logJSON["LogMessage"].ToString().Substring(0, 1024));
				return;
			}
			_queue.Enqueue(bytes);
		}

		public static void Update()
		{
			if (_currentRequest != null && _currentRequest.isDone)
			{
				if (_currentRequest.result == UnityWebRequest.Result.Success)
				{
					_logglyBulkLog.SetLength(0L);
				}
				_currentRequest.Dispose();
				_currentRequest = null;
			}
			if (_currentRequest != null || _lastLogTime + MIN_TIME_BETWEEN_LOGS_SEC >= Time.realtimeSinceStartup)
			{
				return;
			}
			while (_queue.TryPeek(out byte[] log) && _logglyBulkLog.Length + log.Length <= MAX_BULK_LOG_LENGTH_BYTES)
			{
				_queue.TryDequeue(out _);
				if (_logglyBulkLog.Length != 0L)
				{
					_logglyBulkLog.Write(NEW_LINE, 0, NEW_LINE.Length);
				}
				_logglyBulkLog.Write(log, 0, log.Length);
			}
			if (_logglyBulkLog.Length == 0L)
			{
				return;
			}
			_currentRequest = new UnityWebRequest(_url, "POST");
			_currentRequest.uploadHandler = new UploadHandlerRaw(_logglyBulkLog.ToArray());
			_currentRequest.uploadHandler.contentType = "application/x-www-form-urlencoded";
			_currentRequest.SendWebRequest();
			_lastLogTime = Time.realtimeSinceStartup;
		}

		// The original developer's Loggly customer token was removed; set your own to send logs.
		private const string CUSTOMER_TOKEN = "";
	}
}
