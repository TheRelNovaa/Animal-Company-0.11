using System.Linq;
using System;
using UnityEngine;

public class DynamicBoneControl : MonoBehaviour
{
	public class Node
	{
		public Transform parent;

		public Vector3 pos;

		public Vector3 initialLocalPosition;

		public Quaternion initialLocalRotation;

		public Vector3 vel = Vector3.zero;

		public float lengthToParent = 1f;

		public Node(Transform parent, Vector3 pos, Vector3 initialLocalPosition, Quaternion initialLocalRotation)
		{
			this.parent = parent;
			this.pos = pos;
			this.initialLocalPosition = initialLocalPosition;
			this.initialLocalRotation = initialLocalRotation;
			vel = Vector3.zero;
			lengthToParent = parent != null ? Vector3.Distance(parent.position, pos) : 0f;
		}

		public void Update(Vector3 targetPos, float deltaTime, float damping, float drag, float stiffness)
		{
			vel += (targetPos - pos) * damping * deltaTime;
			vel = vel.normalized * Mathf.Min(vel.magnitude, 7f);
			pos += vel * deltaTime;
			pos = Vector3.Lerp(pos, targetPos, stiffness);
			vel = Vector3.Lerp(vel, Vector3.zero, drag);
		}
	}

	[Serializable]
	public class BoneGroup
	{
		public string name;

		public Transform[] bones;

		public Node[] nodes;

		public Vector3 rotationAxis = -Vector3.up;

		public Vector3 rotationOffset = new Vector3(90f, 0f, 0f);

		[Header("Settings")]
		public float damping = 300f;

		[Range(0f, 1f)]
		public float drag = 0.05f;

		[Range(0f, 1f)]
		public float stiffness = 0.5f;
	}

	public bool isUpdate;

	[SerializeField]
	private Transform root;

	[SerializeField]
	private BoneGroup[] boneGroups;

	private void OnEnable()
	{
		foreach (BoneGroup boneGroup in boneGroups)
		{
			boneGroup.nodes = new Node[boneGroup.bones.Length];
			for (int i = 0; i < boneGroup.bones.Length; i++)
			{
				boneGroup.nodes[i] = new Node(boneGroup.bones[i].parent, boneGroup.bones[i].position, boneGroup.bones[i].localPosition, boneGroup.bones[i].localRotation);
			}
		}
	}

	private void LateUpdate()
	{
		if (!isUpdate)
		{
			return;
		}
		foreach (BoneGroup boneGroup in boneGroups)
		{
			for (int i = 0; i < boneGroup.bones.Length; i++)
			{
				boneGroup.bones[i].localRotation = boneGroup.nodes[i].initialLocalRotation;
			}
			for (int i = 0; i < boneGroup.bones.Length; i++)
			{
				Transform parent = boneGroup.bones[i].parent;
				Vector3 targetPos = boneGroup.nodes[i].initialLocalPosition;
				if (parent != null)
				{
					targetPos = parent.TransformPoint(targetPos);
				}
				boneGroup.nodes[i].Update(targetPos, Time.deltaTime, boneGroup.damping, boneGroup.drag, boneGroup.stiffness);
				boneGroup.bones[i].position = boneGroup.nodes[i].pos;
			}
			for (int i = 0; i < boneGroup.bones.Length; i++)
			{
				if (i < boneGroup.bones.Length - 1)
				{
					Vector3 position = boneGroup.bones[i].position;
					Vector3 nextPosition = boneGroup.bones[i + 1].position;
					boneGroup.bones[i].rotation = Quaternion.LookRotation(nextPosition - position, boneGroup.rotationAxis) * Quaternion.Euler(boneGroup.rotationOffset);
					boneGroup.bones[i + 1].position = nextPosition;
				}
				else
				{
					boneGroup.bones[i].position = boneGroup.nodes[i].pos;
				}
			}
		}
	}
}
