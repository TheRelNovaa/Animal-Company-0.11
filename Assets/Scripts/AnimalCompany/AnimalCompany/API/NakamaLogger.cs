using Nakama;

namespace AnimalCompany.API
{
	public class NakamaLogger : ILogger
	{
		private LogChannel _channel;

		public NakamaLogger(LogChannel channel)
		{
			_channel = channel;
		}

		public void DebugFormat(string format, params object[] args)
		{
			Log.Debug(_channel, string.Format(format, args));
		}

		public void ErrorFormat(string format, params object[] args)
		{
			Log.Error(_channel, string.Format(format, args));
		}

		public void InfoFormat(string format, params object[] args)
		{
			Log.Info(_channel, string.Format(format, args));
		}

		public void WarnFormat(string format, params object[] args)
		{
			Log.Warning(_channel, string.Format(format, args));
		}
	}
}
