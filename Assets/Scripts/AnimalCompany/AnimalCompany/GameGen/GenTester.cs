using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class GenTester : MonoBehaviour
	{
		public GenGraph graph;

		public Socket socket;

		private Generator gen;

		public void GenerateOnSocket()
		{
			if (graph == null || socket == null)
			{
				Log.Error(LogChannel.LevelGenerator, "Graph or socket is null");
				return;
			}
			gen = new Generator(graph);
			for (int i = 0; i < 10; i++)
			{
				if (gen.Generate(socket, null, UnityEngine.Random.Range(0, 100000), 0, true))
				{
					Log.Debug(LogChannel.LevelGenerator, "Generated in " + i.ToString() + " iterations");
					return;
				}
			}
			Log.Error(LogChannel.LevelGenerator, "Failed to generate");
		}
	}
}
