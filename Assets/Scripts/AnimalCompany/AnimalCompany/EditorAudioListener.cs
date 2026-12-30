using UnityEngine;

namespace AnimalCompany
{
	[ExecuteInEditMode]
	public class EditorAudioListener : MonoBehaviour
	{
		private void Update()
		{
			if (Camera.current)
			{
				transform.position = Camera.current.transform.position;
			}
		}
	}
}
