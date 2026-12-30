using UnityEngine;

namespace AnimalCompany
{
	public class DiscordTrigger : MonoBehaviour
	{
		private void OnTriggerEnter(Collider other)
		{
			if (other.CompareTag("Hands"))
			{
				Application.OpenURL("https://discord.gg/animalcompany");
			}
		}
	}
}
