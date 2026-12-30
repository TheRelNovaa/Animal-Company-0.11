using System.Linq;
using Debug = UnityEngine.Debug;
using AnimalCompany.API;
using UnityEngine.Rendering;
using SpatialSys.ObservableState;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace AnimalCompany.AvatarSystem
{
	public class AvatarView : MonoBehaviour
	{
		private class BodyPartInstance
		{
			public AvatarRawBodyPartType type;

			public GameObject obj;

			public MeshRenderer meshRenderer;

			public SkinnedMeshRenderer skinnedMeshRenderer;

			public Material[] materials;

			public AvatarBodyPartData data;

			public List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();
		}

		private class AccessoryInstance
		{
			public AccessorySlotType slotType;

			public GameObject obj;

			public AvatarAccessoryData data;

			public Material material;

			public MeshFilter meshFilter;

			public MeshRenderer meshRenderer;

			public SkinnedMeshRenderer skinnedMeshRenderer;

			public List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();
		}

		private static readonly Dictionary<AvatarRawBodyPartType, Bounds> AVATAR_BODY_PART_BOUNDS = new Dictionary<AvatarRawBodyPartType, Bounds>
		{
			{ AvatarRawBodyPartType.None, new Bounds(Vector3.zero, Vector3.one) },
			{ AvatarRawBodyPartType.Head, new Bounds(new Vector3(0.04f, 0.13f, 0f), new Vector3(0.78f, 0.57f, 0.45f)) },
			{ AvatarRawBodyPartType.Eye_L, new Bounds(new Vector3(-0.04f, 0f, 0.03f), new Vector3(0.03f, 0.03f, 0.03f)) },
			{ AvatarRawBodyPartType.Eye_R, new Bounds(new Vector3(0.04f, 0f, 0.03f), new Vector3(0.03f, 0.03f, 0.03f)) },
			{ AvatarRawBodyPartType.Torso, new Bounds(new Vector3(0.08f, 0.35f, 0f), new Vector3(0.69f, 0.72f, 0.63f)) },
			{ AvatarRawBodyPartType.Arm_L, new Bounds(new Vector3(0.28f, 0.36f, -0.15f), new Vector3(1.075f, 0.925f, 1.025f)) },
			{ AvatarRawBodyPartType.Arm_R, new Bounds(new Vector3(0.28f, 0.36f, 0.15f), new Vector3(1.075f, 0.925f, 1.025f)) },
			{ AvatarRawBodyPartType.Butt, new Bounds(new Vector3(0.12f, 0.53f, 0f), new Vector3(0.255f, 0.306f, 0.374f)) },
			{ AvatarRawBodyPartType.Tail, new Bounds(new Vector3(-0.18f, 0.83f, 0f), new Vector3(0.435f, 0.57f, 0.09f)) }
		};

		[SerializeField]
		private AvatarSystemCatalog _catalog;

		[SerializeField]
		private AvatarArmature _armature;

		[SerializeField]
		private bool _enableCageDebug;

		private Color _primaryColor;

		private bool _isLocalAvatar;

		private bool _isInitialized;

		private Mesh _debugCageMesh;

		private AvatarBodyBoneData[] _baseArmatureBoneData;

		private Vector3[] _bodyCageVertices;

		private Transform[] _attachmentPoints;

		private BodyPartInstance[] _bodyPartInstances;

		private AccessoryInstance[] _accessoryInstances;

		private Transform _tailRootBone;

		public Action<AvatarRawBodyPartType> onCageMeshUpdated;

		public IEnumerable<Material> materials => EnumerateRenderedMaterials();

		public IEnumerable<Renderer> bodyRenderers => EnumerateBodyRenderers();

		public IEnumerable<Renderer> renderersToHideLocal => EnumerateRenderersToHideLocal();

		public SkinnedMeshRenderer headRenderer => _bodyPartInstances[0].skinnedMeshRenderer;

		public Transform eyeLeft => _bodyPartInstances[1].obj != null ? _bodyPartInstances[1].obj.transform : null;

		public Transform eyeRight => _bodyPartInstances[2].obj != null ? _bodyPartInstances[2].obj.transform : null;

		public Material eyeLeftMaterial => _bodyPartInstances[1].materials?.Length > 0 ? _bodyPartInstances[1].materials[0] : null;

		public Material eyeRightMaterial => _bodyPartInstances[2].materials?.Length > 0 ? _bodyPartInstances[2].materials[0] : null;

		public AvatarArmature armature => _armature;

		public void SetIsLocalAvatar(bool isLocalAvatar)
		{
			_isLocalAvatar = isLocalAvatar;
			foreach (Renderer renderer in EnumerateRenderersToHideLocal())
			{
				renderer.enabled = !_isLocalAvatar;
			}
		}

		public void SetColor(Color color)
		{
			_primaryColor = new Color(Mathf.Max(color.r, 0.13f), Mathf.Max(color.g, 0.13f), Mathf.Max(color.b, 0.13f), 1f);
			if (!_isInitialized)
			{
				return;
			}
			foreach (BodyPartInstance part in _bodyPartInstances)
			{
				if (part.type == AvatarRawBodyPartType.Eye_L || part.type == AvatarRawBodyPartType.Eye_R || part.materials == null)
				{
					continue;
				}
				foreach (Material material in part.materials)
				{
					if (material.name.Contains("_Body_"))
					{
						material.SetColor("_BaseColor", _primaryColor);
					}
				}
			}
		}

		public void UpdateAvatar(UserAvatarState avatarState)
		{
			if (!_isInitialized)
			{
				InitInternal();
			}
			if (avatarState == null)
			{
				return;
			}
			bool cageChanged = false;
			UpdateBodyPart(AvatarRawBodyPartType.Torso, avatarState.torso, ref cageChanged);
			UpdateBodyPart(AvatarRawBodyPartType.Eye_L, avatarState.eyeLeft, ref cageChanged);
			UpdateBodyPart(AvatarRawBodyPartType.Eye_R, avatarState.eyeRight, ref cageChanged);
			UpdateBodyPart(AvatarRawBodyPartType.Head, avatarState.head, ref cageChanged);
			UpdateBodyPart(AvatarRawBodyPartType.Arm_L, avatarState.armLeft, ref cageChanged);
			UpdateBodyPart(AvatarRawBodyPartType.Arm_R, avatarState.armRight, ref cageChanged);
			UpdateBodyPart(AvatarRawBodyPartType.Butt, avatarState.butt, ref cageChanged);
			UpdateBodyPart(AvatarRawBodyPartType.Tail, avatarState.tail, ref cageChanged);
			if (cageChanged && _enableCageDebug)
			{
				_debugCageMesh.vertices = _bodyCageVertices;
				_debugCageMesh.UploadMeshData(false);
			}
			Dictionary<AccessorySlotType, AvatarAccessoryData> accessories = avatarState.accessories
				.Where(id => !string.IsNullOrEmpty(id) && _catalog.accessoriesLookup.ContainsKey(id))
				.Select(id => _catalog.accessoriesLookup[id])
				.Where(data => data.itemType == ApiAvatarItemType.Clothing_Top || data.itemType == ApiAvatarItemType.Accessory_Head || data.itemType == ApiAvatarItemType.Accessory_Face)
				.GroupBy(data => data.slotType)
				.ToDictionary(group => group.Key, group => group.Last());
			foreach (AccessoryInstance instance in _accessoryInstances)
			{
				accessories.TryGetValue(instance.slotType, out AvatarAccessoryData data);
				UpdateAccessory(instance, data, cageChanged);
			}
			SetIsLocalAvatar(_isLocalAvatar);
		}

		public bool TryGetCageVertexAtIndex(int index, out Vector3 cageVertex)
		{
			if (_bodyCageVertices == null || index >= _bodyCageVertices.Length)
			{
				cageVertex = Vector3.zero;
				return false;
			}
			cageVertex = _bodyCageVertices[index];
			return true;
		}

		private void InitInternal()
		{
			_baseArmatureBoneData = new AvatarBodyBoneData[_armature.bones.Length];
			for (int i = 0; i < _armature.bones.Length; i++)
			{
				_baseArmatureBoneData[i] = new AvatarBodyBoneData
				{
					bone = (AvatarBodyBones)(i + 1),
					position = _armature.bones[i].position,
					rotation = _armature.bones[i].rotation
				};
			}
			_bodyCageVertices = new Vector3[_catalog.baseCageMeshVertices.Length];
			Array.Copy(_catalog.baseCageMeshVertices, _bodyCageVertices, _bodyCageVertices.Length);
			if (_enableCageDebug)
			{
				_debugCageMesh = new Mesh();
				_debugCageMesh.name = "CageMesh";
				_debugCageMesh.vertices = _bodyCageVertices;
				_debugCageMesh.indexFormat = IndexFormat.UInt16;
				_debugCageMesh.SetIndices(_catalog.baseCageMeshTriangles, MeshTopology.Triangles, 0);
				_debugCageMesh.RecalculateBounds();
				_debugCageMesh.UploadMeshData(false);
				GameObject cage = new GameObject("Cage");
				cage.transform.SetParent(transform, false);
				cage.transform.localEulerAngles = new Vector3(-89.98f, 0f, 0f);
				cage.AddComponent<MeshFilter>().sharedMesh = _debugCageMesh;
				cage.AddComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"))
				{
					color = Color.yellow
				};
			}
			_attachmentPoints = new Transform[_catalog.baseCageAttachmentPoints.Length];
			for (int i = 0; i < _attachmentPoints.Length; i++)
			{
				AttachmentPointData point = _catalog.baseCageAttachmentPoints[i];
				Transform attachment = new GameObject("Att_" + point.name).transform;
				attachment.SetParent(transform, false);
				attachment.localPosition = point.position;
				attachment.localRotation = point.rotation;
				_attachmentPoints[i] = attachment;
			}
			_bodyPartInstances = new BodyPartInstance[AvatarSystemSettings.NUM_AVATAR_BODY_PARTS];
			for (int i = 0; i < _bodyPartInstances.Length; i++)
			{
				_bodyPartInstances[i] = new BodyPartInstance { type = (AvatarRawBodyPartType)(i + 1) };
			}
			_accessoryInstances = new AccessoryInstance[Enum.GetValues(typeof(AccessorySlotType)).Length - 1];
			for (int i = 0; i < _accessoryInstances.Length; i++)
			{
				_accessoryInstances[i] = new AccessoryInstance { slotType = (AccessorySlotType)(i + 1) };
			}
			_isInitialized = true;
		}

		private void UpdateBodyPart(AvatarRawBodyPartType partType, string itemID, ref bool cageChanged)
		{
			BodyPartInstance instance = _bodyPartInstances[(int)partType - 1];
			AvatarBodyPartData data = null;
			if (!string.IsNullOrEmpty(itemID))
			{
				_catalog.bodyPartsLookup.TryGetValue(itemID, out data);
			}
			if (data == null)
			{
				itemID = AvatarSystemSettings.FALLBACK_BODY_PART_ITEM_IDS[partType];
				if (!string.IsNullOrEmpty(itemID))
				{
					_catalog.bodyPartsLookup.TryGetValue(itemID, out data);
				}
			}
			// there is only one eye asset, the left one is mirrored
			if (data != null && (partType == AvatarRawBodyPartType.Eye_L ? data.partType != AvatarRawBodyPartType.Eye_R : data.partType != partType))
			{
				Log.Error(LogChannel.AvatarSystem, "AvatarView: Part type mismatch; an item was assigned to a slot that doesn't match its type", new Dictionary<string, object>
				{
					{ "partType", partType },
					{ "partData.partType", data.partType },
					{ "itemID", itemID }
				});
				return;
			}
			if (data == null)
			{
				if (instance.obj != null)
				{
					Destroy(instance.obj);
					instance.obj = null;
					instance.meshRenderer = null;
					instance.skinnedMeshRenderer = null;
				}
				instance.materials = null;
				instance.data = null;
				Clear();
				if (AvatarSystemSettings.CAGE_INDICES_BY_BODY_PART.ContainsKey(partType))
				{
					cageChanged = true;
					UpdateCageMeshForBodyPart(_catalog.baseCageMeshVertices, partType, null);
				}
				return;
			}
			if (instance.data == data)
			{
				return;
			}
			Clear();
			instance.data = data;
			bool isEye = partType == AvatarRawBodyPartType.Eye_L || partType == AvatarRawBodyPartType.Eye_R;
			if (instance.obj == null)
			{
				instance.obj = new GameObject(partType.ToString());
				instance.obj.transform.SetParent(transform, false);
				instance.obj.layer = _isLocalAvatar ? LayerManager.LAYER_LOCALPLAYER : LayerManager.LAYER_PLAYER;
				if (isEye)
				{
					instance.obj.AddComponent<MeshFilter>();
					instance.obj.AddComponent<MeshRenderer>();
				}
				else
				{
					instance.obj.AddComponent<SkinnedMeshRenderer>();
				}
			}
			instance.obj.name = $"Body_{partType} ({itemID})";
			foreach (AttachmentPointData point in data.attachmentPoints)
			{
				Transform attachment = _attachmentPoints[(int)point.type - 1];
				attachment.localPosition = point.position;
				attachment.localRotation = point.rotation;
			}
			if (!AVATAR_BODY_PART_BOUNDS.TryGetValue(partType, out Bounds bounds))
			{
				Debug.LogWarning($"No bounds set for part type {partType}");
			}
			Transform partTransform = instance.obj.transform;
			if (isEye)
			{
				partTransform.localRotation = data.rotation;
				if (partType == AvatarRawBodyPartType.Eye_L)
				{
					partTransform.localScale = new Vector3(-1f, 1f, 1f);
					Vector3 up = partTransform.localRotation * Vector3.up;
					Vector3 forward = partTransform.localRotation * Vector3.forward;
					partTransform.localRotation = Quaternion.LookRotation(forward, new Vector3(-up.x, up.y, up.z));
				}
				instance.obj.GetComponent<MeshFilter>().sharedMesh = data.mesh;
				instance.meshRenderer = instance.obj.GetComponent<MeshRenderer>();
				instance.materials = data.materials;
				instance.meshRenderer.sharedMaterials = data.materials;
				instance.meshRenderer.localBounds = bounds;
			}
			else
			{
				partTransform.localPosition = data.position;
				partTransform.localRotation = data.rotation;
				SkinnedMeshRenderer skinnedMeshRenderer = instance.obj.GetComponent<SkinnedMeshRenderer>();
				skinnedMeshRenderer.sharedMesh = data.mesh;
				instance.skinnedMeshRenderer = skinnedMeshRenderer;
				Material[] materials = new Material[data.materials.Length];
				for (int i = 0; i < materials.Length; i++)
				{
					Material material = data.materials[i];
					if (material.name.Contains("_Body_"))
					{
						material = Instantiate(material);
						material.SetColor("_BaseColor", _primaryColor);
						instance.createdAssets.Add(material);
					}
					materials[i] = material;
				}
				instance.materials = materials;
				skinnedMeshRenderer.sharedMaterials = materials;
				if (partType == AvatarRawBodyPartType.Tail)
				{
					Transform[] tail = new Transform[data.tailBones.Length];
					for (int i = 0; i < tail.Length; i++)
					{
						tail[i] = new GameObject($"Tail_{i + 1}").transform;
						tail[i].SetParent(i == 0 ? _armature.GetBone(AvatarBodyBones.Spine) : tail[i - 1], false);
						tail[i].position = data.tailBones[i].position;
						tail[i].rotation = data.tailBones[i].rotation;
					}
					Transform[] bones = new Transform[data.tailBones.Length];
					for (int i = 0; i < bones.Length; i++)
					{
						bones[i] = tail[data.tailBones[i].rendererIndex];
					}
					skinnedMeshRenderer.bones = bones;
					skinnedMeshRenderer.rootBone = tail[0];
					_tailRootBone = tail[0];
					DynamicBone dynamicBone = _tailRootBone.gameObject.AddComponent<DynamicBone>();
					dynamicBone.m_Root = _tailRootBone;
					dynamicBone.m_ElasticityDistrib = new AnimationCurve(new Keyframe(0f, 1f, 0f, 0f), new Keyframe(1f, 0.5f, 1f, 0f));
				}
				else
				{
					Transform[] bones = new Transform[data.bones.Length];
					for (int i = 0; i < bones.Length; i++)
					{
						AvatarBodyBoneData boneData = data.bones[i];
						bones[i] = _armature.GetBone(boneData.bone);
						bones[i].localPosition = boneData.position;
						bones[i].localRotation = boneData.rotation;
					}
					skinnedMeshRenderer.bones = bones;
					skinnedMeshRenderer.rootBone = _armature.GetBone(AvatarBodyBones.Head);
				}
				skinnedMeshRenderer.localBounds = bounds;
				UpdateCageMeshForBodyPart(_catalog.baseCageMeshVertices, partType, data);
				cageChanged = true;
			}
			if (partType == AvatarRawBodyPartType.Torso)
			{
				if (_tailRootBone != null)
				{
					_tailRootBone.position = _attachmentPoints[(int)AvatarAttachmentPointType.Tail - 1].position;
				}
			}
			else if (partType == AvatarRawBodyPartType.Head)
			{
				_bodyPartInstances[2].obj.transform.localPosition = data.eyePositionRight;
				_bodyPartInstances[1].obj.transform.localPosition = data.eyePositionLeft;
			}

			void Clear()
			{
				foreach (UnityEngine.Object asset in instance.createdAssets)
				{
					Destroy(asset);
				}
				instance.createdAssets.Clear();
				if (partType == AvatarRawBodyPartType.Tail && _tailRootBone != null)
				{
					Destroy(_tailRootBone.gameObject);
					_tailRootBone = null;
				}
			}
		}

		private void UpdateAccessory(AccessoryInstance accessoryInstance, AvatarAccessoryData accessoryData, bool cageChanged)
		{
			bool changed = accessoryData != accessoryInstance.data;
			if (accessoryData == null)
			{
				if (accessoryInstance.obj != null)
				{
					Destroy(accessoryInstance.obj);
					accessoryInstance.obj = null;
				}
				accessoryInstance.data = null;
				ClearCreatedAssets();
				return;
			}
			if (changed && accessoryInstance.obj != null)
			{
				Destroy(accessoryInstance.obj);
				accessoryInstance.obj = null;
				accessoryInstance.meshRenderer = null;
				accessoryInstance.skinnedMeshRenderer = null;
				accessoryInstance.meshFilter = null;
			}
			accessoryInstance.data = accessoryData;
			if (accessoryInstance.obj == null)
			{
				accessoryInstance.obj = new GameObject($"{accessoryInstance.slotType}");
				accessoryInstance.obj.transform.SetParent(transform, false);
				accessoryInstance.obj.layer = _isLocalAvatar ? LayerManager.LAYER_LOCALPLAYER : LayerManager.LAYER_PLAYER;
			}
			if (changed)
			{
				ClearCreatedAssets();
			}
			Transform accessoryTransform = accessoryInstance.obj.transform;
			accessoryInstance.obj.name = $"Accessory {accessoryInstance.slotType} ({accessoryData.name})";
			accessoryTransform.localPosition = accessoryData.position;
			accessoryTransform.localRotation = accessoryData.rotation;
			if (changed)
			{
				accessoryInstance.material = Instantiate(accessoryData.material);
				accessoryInstance.createdAssets.Add(accessoryInstance.material);
			}
			if (!accessoryData.isFittedAccessory)
			{
				if (accessoryInstance.skinnedMeshRenderer != null)
				{
					Destroy(accessoryInstance.skinnedMeshRenderer);
					accessoryInstance.skinnedMeshRenderer = null;
				}
				if (accessoryInstance.meshRenderer == null)
				{
					accessoryInstance.meshFilter = accessoryInstance.obj.AddComponent<MeshFilter>();
					accessoryInstance.meshRenderer = accessoryInstance.obj.AddComponent<MeshRenderer>();
				}
				accessoryInstance.meshRenderer.sharedMaterial = accessoryInstance.material;
				accessoryInstance.meshFilter.sharedMesh = accessoryData.mesh;
				AttachmentPointData attachment = accessoryData.attachment;
				Transform point = _attachmentPoints[(int)attachment.type - 1];
				accessoryTransform.localPosition += point.localPosition - attachment.position;
				accessoryTransform.rotation = accessoryTransform.rotation * (Quaternion.Inverse(transform.rotation * attachment.rotation) * point.rotation);
				return;
			}
			if (changed)
			{
				if (accessoryInstance.meshRenderer != null)
				{
					Destroy(accessoryInstance.meshRenderer);
					Destroy(accessoryInstance.meshFilter);
					accessoryInstance.meshRenderer = null;
					accessoryInstance.meshFilter = null;
				}
				if (accessoryInstance.skinnedMeshRenderer == null)
				{
					accessoryInstance.skinnedMeshRenderer = accessoryInstance.obj.AddComponent<SkinnedMeshRenderer>();
					accessoryInstance.skinnedMeshRenderer.bones = accessoryData.bones.Select(bone => _armature.GetBone(bone)).ToArray();
					accessoryInstance.skinnedMeshRenderer.rootBone = _armature.GetBone(AvatarBodyBones.Head);
				}
				accessoryInstance.skinnedMeshRenderer.sharedMaterial = accessoryInstance.material;
				accessoryInstance.skinnedMeshRenderer.sharedMesh = Instantiate(accessoryData.mesh);
				accessoryInstance.createdAssets.Add(accessoryInstance.skinnedMeshRenderer.sharedMesh);
			}
			if (!changed && !cageChanged)
			{
				return;
			}
			Mesh mesh = accessoryInstance.skinnedMeshRenderer.sharedMesh;
			mesh.vertices = accessoryData.mesh.vertices;
			GarmentRefit.Refit(accessoryData.refitData, accessoryData.cageData.vertices, _bodyCageVertices, _catalog.baseCageMeshTriangles, mesh);

			void ClearCreatedAssets()
			{
				foreach (UnityEngine.Object asset in accessoryInstance.createdAssets)
				{
					Destroy(asset);
				}
				accessoryInstance.createdAssets.Clear();
			}
		}

		private void UpdateCageMeshForBodyPart(Vector3[] baseCageMeshVertices, AvatarRawBodyPartType partType, AvatarBodyPartData data)
		{
			if (!AvatarSystemSettings.CAGE_INDICES_BY_BODY_PART.TryGetValue(partType, out int[] indices))
			{
				return;
			}
			for (int i = 0; i < indices.Length; i++)
			{
				_bodyCageVertices[indices[i]] = data == null ? baseCageMeshVertices[indices[i]] : data.cage[i];
			}
			onCageMeshUpdated?.Invoke(partType);
		}

		private IEnumerable<Material> EnumerateRenderedMaterials()
		{
			foreach (BodyPartInstance part in _bodyPartInstances)
			{
				if (part.type == AvatarRawBodyPartType.Eye_L || part.type == AvatarRawBodyPartType.Eye_R || part.materials == null)
				{
					continue;
				}
				foreach (Material material in part.materials)
				{
					if (material.name.Contains("_Body_"))
					{
						yield return material;
					}
				}
			}
			foreach (AccessoryInstance accessory in _accessoryInstances)
			{
				if (accessory.material != null)
				{
					yield return accessory.material;
				}
			}
		}

		private IEnumerable<Renderer> EnumerateBodyRenderers()
		{
			foreach (BodyPartInstance part in _bodyPartInstances)
			{
				if (part.skinnedMeshRenderer != null)
				{
					yield return part.skinnedMeshRenderer;
				}
				if (part.meshRenderer != null)
				{
					yield return part.meshRenderer;
				}
			}
		}

		private IEnumerable<Renderer> EnumerateRenderersToHideLocal()
		{
			if (_bodyPartInstances != null)
			{
				foreach (BodyPartInstance part in _bodyPartInstances)
				{
					if (part.type == AvatarRawBodyPartType.Arm_L || part.type == AvatarRawBodyPartType.Arm_R)
					{
						continue;
					}
					if (part.skinnedMeshRenderer != null)
					{
						yield return part.skinnedMeshRenderer;
					}
					if (part.meshRenderer != null)
					{
						yield return part.meshRenderer;
					}
				}
			}
			if (_accessoryInstances != null)
			{
				foreach (AccessoryInstance accessory in _accessoryInstances)
				{
					if (accessory.slotType == AccessorySlotType.ClothingTop)
					{
						continue;
					}
					if (accessory.skinnedMeshRenderer != null)
					{
						yield return accessory.skinnedMeshRenderer;
					}
					if (accessory.meshRenderer != null)
					{
						yield return accessory.meshRenderer;
					}
				}
			}
		}
	}
}
