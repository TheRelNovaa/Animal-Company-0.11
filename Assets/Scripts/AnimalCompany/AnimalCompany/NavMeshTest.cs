using UnityEngine;
using UnityEngine.AI;

namespace AnimalCompany
{
	public class NavMeshTest : MonoBehaviour
	{
		public Transform target1;

		public Transform target2;

		public NavMeshAgent agent;

		private void Start()
		{
			agent = GetComponent<NavMeshAgent>();
			agent.updatePosition = true;
			agent.updateRotation = true;
			agent.SetDestination(target1.position);
		}

		private void Update()
		{
			float speed = (Input.GetKey(KeyCode.LeftShift) ? 2f : 1f) * Time.deltaTime;
			if (Input.GetKey(KeyCode.W))
			{
				agent.Move(Vector3.forward * speed);
			}
			if (Input.GetKey(KeyCode.S))
			{
				agent.Move(Vector3.back * speed);
			}
			if (Input.GetKey(KeyCode.A))
			{
				agent.Move(Vector3.left * speed);
			}
			if (Input.GetKey(KeyCode.D))
			{
				agent.Move(Vector3.right * speed);
			}
			if (Input.GetKeyDown(KeyCode.Space))
			{
				agent.isStopped = !agent.isStopped;
			}
			if (Vector3.Distance(transform.position, target1.position) < 0.1f)
			{
				agent.SetDestination(target2.position);
			}
			if (Vector3.Distance(transform.position, target2.position) < 0.1f)
			{
				agent.SetDestination(target1.position);
			}
		}
	}
}
