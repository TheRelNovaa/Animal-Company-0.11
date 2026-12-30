using System;
namespace SpatialSys.CommandLib
{
	public class WaitForFramesCommand : Command
	{
		private int _frameCount;

		public WaitForFramesCommand(int frameCount)
			: this("WaitForFramesCommand", frameCount)
		{
		}

		public WaitForFramesCommand(string identifier, int frameCount)
			: base(identifier)
		{
			if (frameCount < 1)
			{
				throw new ArgumentOutOfRangeException("frameCount", frameCount, "frameCount must be > 0.");
			}
			_frameCount = frameCount;
		}

		protected override bool UpdateInternal(float deltaTime)
		{
			if (_frameCount > 0)
			{
				_frameCount--;
				return false;
			}
			return true;
		}

		public override string ToString()
		{
			return string.Format("{0}[identifier={1}, frameCount=[{2}]]", "WaitForFramesCommand", identifier, _frameCount);
		}
	}
}
