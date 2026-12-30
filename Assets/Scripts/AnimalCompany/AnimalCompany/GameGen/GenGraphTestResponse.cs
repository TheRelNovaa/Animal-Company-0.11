using System;

namespace AnimalCompany.GameGen
{
	[Serializable]
	public struct GenGraphTestResponse
	{
		public bool isValidTest;

		public string testTimetStampString;

		public int iterations;

		public int successes;
	}
}
