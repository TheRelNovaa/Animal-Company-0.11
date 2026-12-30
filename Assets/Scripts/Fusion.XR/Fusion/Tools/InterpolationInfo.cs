namespace Fusion.Tools
{
	public struct InterpolationInfo<T>
	{
		public TimedRingBufferEntry<T>? fromEntry;

		public TimedRingBufferEntry<T>? toEntry;

		public float alpha;

		public InterpolationStatus status;

		public T from
		{
			get
			{
				if (!fromEntry.HasValue)
				{
					throw new System.Exception("'From' unavailable. Status: " + status);
				}
				return fromEntry.Value.data;
			}
		}

		public T to
		{
			get
			{
				if (!toEntry.HasValue)
				{
					throw new System.Exception("'To' unavailable. Status: " + status);
				}
				return toEntry.Value.data;
			}
		}
	}
}
