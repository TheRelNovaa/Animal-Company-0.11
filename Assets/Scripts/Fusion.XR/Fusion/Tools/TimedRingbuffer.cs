using UnityEngine;
namespace Fusion.Tools
{
	public struct TimedRingbuffer<T> where T : ICopiable<T>
	{
		private TimedRingBufferEntry<T>[] entries;

		private int[] indexes;

		private int nextIndex;

		private int firstIndex;

		private int bufferSize;

		public TimedRingbuffer(int size = 10)
		{
			entries = new TimedRingBufferEntry<T>[size];
			nextIndex = 0;
			firstIndex = -1;
			bufferSize = size;
			indexes = new int[0];
		}

		public InterpolationInfo<T> InterpolateInfo(float atTime)
		{
			TimedRingBufferEntry<T>? from = null;
			TimedRingBufferEntry<T>? to = null;
			for (int i = 0; i < indexes.Length; i++)
			{
				if (entries[i].time < atTime && (!from.HasValue || from.Value.time < entries[i].time))
				{
					from = entries[i];
				}
				if (entries[i].time > atTime && (!to.HasValue || entries[i].time < to.Value.time))
				{
					to = entries[i];
				}
			}
			float alpha = 0f;
			InterpolationStatus status;
			if (from.HasValue && to.HasValue)
			{
				status = InterpolationStatus.ValidFromTo;
				if (from.Value.time == to.Value.time)
				{
					Debug.LogError("Two entries at same time");
				}
				else
				{
					alpha = (atTime - from.Value.time) / (to.Value.time - from.Value.time);
					if (alpha < 0f || alpha > 1f)
					{
						Debug.LogError("Problem in stored times");
					}
				}
			}
			else if (from.HasValue)
			{
				status = InterpolationStatus.ValidFrom;
			}
			else if (to.HasValue)
			{
				status = InterpolationStatus.ValidTo;
				alpha = 1f;
			}
			else
			{
				status = InterpolationStatus.InvalidBoundaries;
			}
			return new InterpolationInfo<T> { fromEntry = from, toEntry = to, alpha = alpha, status = status };
		}

		public void Add(T data, float time)
		{
			entries[nextIndex].data.CopyValuesFrom(data);
			entries[nextIndex].time = time;
			UpdateIndexes();
		}

		private void UpdateIndexes()
		{
			bool overwritesFirst = firstIndex == nextIndex || nextIndex + 1 >= bufferSize;
			if (firstIndex == -1)
			{
				firstIndex = 0;
			}
			nextIndex = (nextIndex + 1) % bufferSize;
			if (overwritesFirst)
			{
				firstIndex = nextIndex;
			}
			int count = nextIndex - firstIndex;
			if (count <= 0)
			{
				count += bufferSize;
			}
			if (indexes.Length != count)
			{
				indexes = new int[count];
			}
			for (int i = 0; i < count; i++)
			{
				indexes[i] = (firstIndex + i) % bufferSize;
			}
		}
	}
}
