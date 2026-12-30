using System;

namespace AnimalCompany
{
	[Flags]
	public enum LogChannel
	{
		None = 0,
		Default = 1,
		UncaughtExceptions = 2,
		WebRequests = 4,
		Fusion = 8,
		Analytics = 0x10,
		LevelGenerator = 0x20,
		Player = LevelGenerator,
		API = 0x40,
		AppStateObservationContext = 0x80,
		AppActionScheduler = 0x100,
		AppCommandScheduler = 0x200,
		CommandLib = 0x400,
		Auth = 0x800,
		Network = 0x1000,
		AvatarSystem = 0x2000,
		IAP = 0x4000
	}
}
