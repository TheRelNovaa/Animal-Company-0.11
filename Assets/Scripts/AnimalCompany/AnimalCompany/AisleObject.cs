using UnityEngine;

namespace AnimalCompany
{
	public class AisleObject : MonoBehaviour
	{
		public enum Direction
		{
			forward = 0,
			right = 1,
			up = 2
		}

		[SerializeField]
		private Direction _direction;

		[SerializeField]
		private Vector3 _centerOffset = Vector3.zero;

		[SerializeField]
		private float _length = 10f;

		public Vector3 center => transform.position + transform.rotation * _centerOffset;

		public Vector3 direction
		{
			get
			{
				switch (_direction)
				{
					case Direction.forward:
						return transform.rotation * Vector3.forward;
					case Direction.right:
						return transform.rotation * Vector3.right;
					case Direction.up:
						return transform.rotation * Vector3.up;
					default:
						return Vector3.forward;
				}
			}
		}

		public Vector3[] endPoints => new Vector3[2] { center + direction * (_length * 0.5f), center - direction * (_length * 0.5f) };

		public AisleData GetAisleData(float stayOffset)
		{
			return new AisleData(center, direction, endPoints, stayOffset);
		}

		private void OnDrawGizmosSelected()
		{
			Matrix4x4 matrix = Gizmos.matrix;
			Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
			Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
			switch (_direction)
			{
				case Direction.forward:
					Gizmos.DrawCube(_centerOffset, new Vector3(1f, 1f, _length));
					break;
				case Direction.right:
					Gizmos.DrawCube(_centerOffset, new Vector3(_length, 1f, 1f));
					break;
				case Direction.up:
					Gizmos.DrawCube(_centerOffset, new Vector3(1f, _length, 1f));
					break;
			}
			Gizmos.color = new Color(1f, 0f, 0f, 0.7f);
			Gizmos.DrawSphere(Vector3.zero, 0.2f);
			Gizmos.matrix = matrix;
			foreach (Vector3 endPoint in endPoints)
			{
				Gizmos.DrawSphere(endPoint, 0.2f);
			}
		}
	}
}
