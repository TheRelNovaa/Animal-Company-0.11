using System.Collections.Generic;

namespace AnimalCompany
{
	public static class SurfaceEditorManager
	{
		private static List<SurfaceComponent> surfaceComponents = new List<SurfaceComponent>();

		private static readonly float UPDATE_INTERVAL = 5f;

		private static int lastFrame;

		private static double lastUpdateTime;

		public static void AddSurfaceComponent(SurfaceComponent surfaceComponent)
		{
			surfaceComponents.Add(surfaceComponent);
		}

		public static void RemoveSurfaceComponent(SurfaceComponent surfaceComponent)
		{
			surfaceComponents.Remove(surfaceComponent);
		}

		public static void UpdateSurfaceComponents()
		{
			foreach (SurfaceComponent surfaceComponent in surfaceComponents)
			{
				if (surfaceComponent != null)
				{
					surfaceComponent.ApplySurface();
				}
			}
		}
	}
}
