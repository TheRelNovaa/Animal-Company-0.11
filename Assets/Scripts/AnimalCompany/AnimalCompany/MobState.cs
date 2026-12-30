using Fusion;

namespace AnimalCompany
{
	public class MobState
	{
		[Networked]
		public bool isDie { get; set; }

		[Networked]
		public int health { get; set; }

		[Networked]
		public float angerMeter { get; set; }

		[Networked]
		public float searchPrecision { get; set; }

		[Networked]
		public float searchWidth { get; set; }
	}
}
