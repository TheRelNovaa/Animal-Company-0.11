namespace SpatialSys.CommandLib
{
	public class WaitForSecondsCommand : Command
	{
		private float _durationSec;

		private float _elapsedTime;

		public WaitForSecondsCommand(float durationSec)
			: this("WaitForSecondsCommand", durationSec)
		{
		}

		public WaitForSecondsCommand(string identifier, float durationSec)
			: base(identifier)
		{
			_durationSec = durationSec;
			_elapsedTime = 0f;
		}

		protected override bool UpdateInternal(float deltaTime)
		{
			_elapsedTime += deltaTime;
			return _elapsedTime >= _durationSec;
		}

		public override string ToString()
		{
			return string.Format("{0}[identifier={1}, _durationSec=[{2}], _elapsedTime=[{3}]]", "WaitForSecondsCommand", identifier, _durationSec, _elapsedTime);
		}
	}
}
