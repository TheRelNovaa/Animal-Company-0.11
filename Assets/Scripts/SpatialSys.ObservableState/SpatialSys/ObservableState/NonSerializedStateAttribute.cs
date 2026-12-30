using System;

namespace SpatialSys.ObservableState
{
	[AttributeUsage(AttributeTargets.Property)]
	public class NonSerializedStateAttribute : Attribute
	{
	}
}
