using System.Collections.Generic;

namespace SpatialSys.ObservableState
{
	public static class ObservableStateExtensions
	{
		public static void AssignValues<T>(this StateList<StatePrimitive<T>> list, T[] values)
		{
			if (values == null || values.Length == 0)
			{
				list.Clear();
				return;
			}
			if (values.Length < list.Count)
			{
				list.RemoveRange(values.Length, list.Count - values.Length);
			}
			for (int i = 0; i < values.Length; i++)
			{
				StatePrimitive<T> item = i < list.Count ? list[i] : list.Add();
				item.value = values[i];
			}
		}

		public static void AddRange<T>(this StateList<StatePrimitive<T>> list, IEnumerable<T> collection)
		{
			foreach (T value in collection)
			{
				list.Add().value = value;
			}
		}
	}
}
