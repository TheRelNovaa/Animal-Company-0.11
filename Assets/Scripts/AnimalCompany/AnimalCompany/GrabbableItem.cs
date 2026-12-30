using System.Linq;
using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Addons.Physics;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	[RequireComponent(typeof(Rigidbody))]
	public class GrabbableItem : NetworkBehaviour, IStateAuthorityChanged, IInterestEnter, IInterestExit
	{
		public enum TimeoutAction
		{
			None = 0,
			Respawn = 1,
			Destroy = 2
		}

		public struct ItemContactPoint
		{
			public Vector3 localPosition;

			public Vector3 prevWorldPosition;
		}

		[SerializeField]
		private ItemData _itemData;

		[SerializeField]
		private bool _detectCollisionWhileGrabbed = true;

		[SerializeField]
		private bool _affectMovementWhileGrabbed;

		[SerializeField]
		private bool _useGravity = true;

		[SerializeField]
		private bool _allowGrabAnywhere = true;

		[SerializeField]
		private bool _allowAttachToBack;

		[SerializeField]
		private bool _allowAddToBag = true;

		[SerializeField]
		private bool _allowAttachToItem = true;

		[SerializeField]
		private Transform _bottomAttachTransform;

		[SerializeField]
		private Transform _grabTransformLeft;

		[SerializeField]
		private Transform _grabTransformRight;

		[SerializeField]
		private Transform _stickTransform;

		[SerializeField]
		private float _collisionDamageMultiplier = 1f;

		[SerializeField]
		private FingerUsage _lockedFingerUsage = FingerUsage.Thumb | FingerUsage.Index | FingerUsage.Middle;

		[SerializeField]
		private bool _allowGrabWhenStuck = true;

		[Header("References")]
		[SerializeField]
		private Transform _viewRoot;

		[SerializeField]
		private Transform _rootOffset;

		[Header("SFX")]
		[SerializeField]
		private RandomSFX _SFXgrab;

		[SerializeField]
		private RandomSFX _SFXrelease;

		[SerializeField]
		private RandomSFX _SFXequip;

		private AttachedItemAnchor _cachedAnchor;

		private HandInteractor _cachedInteractor;

		private InventoryBag _cachedBackpack;

		private Rigidbody _rigidbody;

		private NetworkTransform _netRigidbody;

		private LayerMask _envLayerMask;

		private Transform _followTransform;

		private bool _isCollidingEnv;

		private float _lastCollisionEnterTime;

		private Vector3 _desiredPosition;

		private AttachedItemAnchor _localNonAuthedInteractor;

		private Vector3 _externalForce;

		private Transform _stuckAnchorTransform;

		private StickyAnchor _stuckAnchor;

		private int _itemLayer;

		private int _itemHeldLayer;

		private bool _updateVisibilityNextUpdate;

		private bool _updatePlayersAlwaysInterestedNextUpdate;

		private bool _updateStateAuthorityCheckNextUpdate;

		public Action onGrabbedChanged;

		public Action onUse;

		public Action onTriggerUse;

		public Action onRespawned;

		public Action onInBackpackChanged;

		public Action<NetworkRunner> onDespawned;

		public Action onDroppedFromDeath;

		public Action onUpdatedView;

		public Action onUpdatedVisibility;

		public Action<Transform> onStuckAnchorChanged;

		public Action<Vector3> onReleased;

		private const float RESPAWN_TIME = 300f;

		private const float AUTO_DESTROY_TIME = 300f;

		private const float MAX_MOVE_SPEED = 5f;

		private const float MAX_MOVE_SPEED_SQR = 25f;

		private ItemContactPoint[] _contactPoints = new ItemContactPoint[10];

		private int _numContactPoints;

		private Vector3 _avgContactPoint;

		private Vector3 _avgContactPointLocal;

		private static HashSet<GrabbableItem> _lootItems = new HashSet<GrabbableItem>();

		private readonly Vector3 GRAB_POS_OFFSET_RIGHT = new Vector3(-0.052f, 0.007f, 0.03f);

		private readonly Vector3 GRAB_POS_OFFSET_LEFT = new Vector3(0.052f, 0.007f, 0.03f);

		private float _lastCollisionDmgTime;

		public ItemData itemData => _itemData;

		private TimeoutAction _timeoutAction => GetTimeoutAction(_itemData.type);

		private TimeoutAction _salesAction => GetSalesAction(_itemData.type);

		[OnChangedRender("HandleGrabbedChanged")]
		[Networked]
		public NetworkBehaviourId attachedAnchorId { get; set; }

		[OnChangedRender("HandleBackpackIdChanged")]
		[Networked]
		public NetworkBehaviourId backpackId { get; set; }

		[OnChangedRender("HandleGrabbedInfoChanged")]
		[Networked]
		public GrabbedInfo grabbedInfo { get; set; }

		[OnChangedRender("HandleIsHiddenChanged")]
		[Networked]
		public bool isHidden { get; set; }

		[OnChangedRender("HandleStuckAnchorIdChanged")]
		[Networked]
		public NetworkId stuckAnchorId { get; set; }

		[Networked]
		public SpawnInfo spawnInfo { get; set; }

		[Networked]
		public TickTimer respawnTimer { get; set; }

		public AttachedItemAnchor itemAnchor => _cachedAnchor;

		public Rigidbody itemRigidbody => _rigidbody;

		public Transform followTransform => _followTransform;

		public Transform stuckAnchorTransform => _stuckAnchorTransform;

		public Transform stickTransform => _stickTransform;

		public bool allowAttachToBack => _allowAttachToBack;

		public bool allowAddToBag => _allowAddToBag && !isStuck && isVisible;

		public bool allowAttachToItem => _allowAttachToItem && !isStuck && isVisible;

		public bool canGrab => !isAttached && (!isStuck || _allowGrabWhenStuck) && isVisible;

		public bool isInterested => true;

		public bool isVisible => !isHidden && !backpackId.IsValid;

		public bool isAttached => attachedAnchorId != NetworkBehaviourId.None && attachedAnchorId.IsValid;

		public bool isStuck => stuckAnchorId.IsValid;

		public bool netObjectExists => Runner != null && Runner.Exists(Object);

		public FingerUsage lockedFingerUsage => _lockedFingerUsage;

		public bool isCollidingEnvironment => _isCollidingEnv;

		public static IEnumerable<GrabbableItem> allLootItems => _lootItems;

		private bool IsContainsType(ItemData.Type type, ItemData.Type containedType)
		{
			return (containedType & ~type) == 0;
		}

		private TimeoutAction GetTimeoutAction(ItemData.Type type)
		{
			return (type & ItemData.Type.Purchasable) != 0 ? TimeoutAction.Destroy : TimeoutAction.Respawn;
		}

		private TimeoutAction GetSalesAction(ItemData.Type type)
		{
			return (type & (ItemData.Type.Loot | ItemData.Type.Purchasable | ItemData.Type.Unique)) != 0 ? TimeoutAction.Destroy : TimeoutAction.None;
		}

		public bool TryGetHandSide(out HandSide handSide)
		{
			if (_cachedAnchor != null)
			{
				handSide = _cachedAnchor.location == AttachedLocation.LeftHand ? HandSide.Left : HandSide.Right;
				return true;
			}
			handSide = HandSide.Right;
			return false;
		}

		private void Awake()
		{
			_rigidbody = GetComponent<Rigidbody>();
			_netRigidbody = GetComponent<NetworkTransform>();
			_itemLayer = LayerManager.LAYER_ITEM;
			_itemHeldLayer = LayerManager.LAYER_ITEMHELD;
			_envLayerMask = LayerManager.environmentInteractive | LayerManager.environmentLayer;
			NetworkManager.onPlayerLeft += HandlePlayerLeft;
			NetworkManager.onMasterClientSwitched += HandleMasterClientSwitched;
			AttachedItemAnchor.onDespawned += HandleAttachedAnchorDespawned;
		}

		private void OnDestroy()
		{
			NetworkManager.onPlayerLeft -= HandlePlayerLeft;
			NetworkManager.onMasterClientSwitched -= HandleMasterClientSwitched;
			AttachedItemAnchor.onDespawned -= HandleAttachedAnchorDespawned;
			if (_itemData.type == ItemData.Type.Loot)
			{
				_lootItems.Remove(this);
			}
		}

		public void AddExternalForce(Vector3 force)
		{
			if (_cachedAnchor != null && _cachedAnchor.HasInputAuthority)
			{
				PlayerController.instance.AddExternalForce(force);
			}
		}

		public void SnapToFollow()
		{
			_rigidbody.Sleep();
			_rigidbody.position = _followTransform.position;
			_rigidbody.rotation = _followTransform.rotation;
			transform.position = _rigidbody.position;
			transform.rotation = _rigidbody.rotation;
			_desiredPosition = transform.position;
			_isCollidingEnv = false;
		}

		public void Grab(AttachedItemAnchor interactor, bool playSFX = true)
		{
			_localNonAuthedInteractor = interactor;
			if (Runner.GameMode == GameMode.Shared)
			{
				if (HasStateAuthority)
				{
					GrabInternal(interactor.Id, playSFX);
				}
				else
				{
					Object.RequestStateAuthority();
				}
			}
			else
			{
				RPC_TryGrab(interactor.Id, playSFX);
			}
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_TryGrab(NetworkBehaviourId interactorId, bool playSFX = true, RpcInfo info = default(RpcInfo))
		{
			Object.AssignInputAuthority(info.Source);
			GrabInternal(interactorId, playSFX);
		}

		private void GrabInternal(NetworkBehaviourId interactorId, bool playSFX = true)
		{
			respawnTimer = TickTimer.None;
			attachedAnchorId = interactorId;
			if (playSFX && _SFXgrab != null)
			{
				SFXManager.PlaySFXAsRPC(_SFXgrab, transform.position, 1f);
			}
		}

		public void Release(AttachedItemAnchor interactor, Vector3 position, Quaternion rotation, Vector3 velocity, Vector3 angularVelocity, bool playSFX = true, bool fromDeath = false)
		{
			_localNonAuthedInteractor = null;
			RPC_Release(interactor.Runner ? interactor.Id : default, position, rotation, velocity, angularVelocity, playSFX, fromDeath);
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_Release(NetworkBehaviourId interactorId, Vector3 position, Quaternion rotation, Vector3 velocity, Vector3 angularVelocity, bool playSFX = true, bool fromDeath = false)
		{
			ReleaseInternal(interactorId, position, rotation, velocity, angularVelocity, playSFX, fromDeath);
		}

		private void ReleaseInternal(NetworkBehaviourId interactorId, Vector3 position, Quaternion rotation, Vector3 velocity, Vector3 angularVelocity, bool playSFX = true, bool fromDeath = false)
		{
			if (attachedAnchorId == NetworkBehaviourId.None)
			{
				return;
			}
			StartTimeoutTimer();
			attachedAnchorId = NetworkBehaviourId.None;
			if (playSFX && _SFXrelease != null)
			{
				SFXManager.PlaySFXAsRPC(_SFXrelease, transform.position, 1f);
			}
			HandleGrabbedChanged();
			_rigidbody.position = position;
			_rigidbody.rotation = rotation;
			_rigidbody.velocity = velocity;
			_rigidbody.angularVelocity = angularVelocity;
			_netRigidbody.CopyBackingFieldsToState(false);
			if (fromDeath)
			{
				onDroppedFromDeath?.Invoke();
			}
			onReleased?.Invoke(velocity);
		}

		public void StartTimeoutTimer()
		{
			respawnTimer = TickTimer.CreateFromSeconds(Runner, RESPAWN_TIME);
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_SetGrabbedOffsets(GrabbedInfo gInfo)
		{
			grabbedInfo = gInfo;
		}

		public void HandleBackpackIdChanged()
		{
			onInBackpackChanged?.Invoke();
			UpdateIsVisible();
			if (!backpackId.IsValid)
			{
				_cachedBackpack = null;
			}
			else
			{
				// the original drops the result as well
				Runner.TryFindBehaviour(backpackId, out InventoryBag _);
			}
		}

		public void HandleGrabbedInfoChanged()
		{
			if (_cachedAnchor != null && _cachedAnchor.HasInputAuthority)
			{
				return;
			}
			_rootOffset.localPosition = grabbedInfo.rootTranslation;
			_rootOffset.localRotation = grabbedInfo.rootRotation;
			_viewRoot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
		}

		public void HandleIsHiddenChanged()
		{
			UpdateIsVisible();
		}

		public void SetIsHidden(bool hide)
		{
			isHidden = hide;
		}

		public void UpdateIsVisible(bool applyOnNextUpdate = true)
		{
			if (applyOnNextUpdate)
			{
				_updateVisibilityNextUpdate = true;
			}
			_viewRoot.gameObject.SetActive(isVisible);
			UpdateUseGravity();
			UpdateDetectCollisions();
			onUpdatedVisibility?.Invoke();
		}

		private void UpdateUseGravity()
		{
			_rigidbody.useGravity = isVisible && !isAttached && _useGravity;
		}

		private void UpdateIsFrozen()
		{
			_rigidbody.constraints = stuckAnchorId.IsValid ? RigidbodyConstraints.FreezeAll : RigidbodyConstraints.None;
		}

		public void AddToBag(NetworkBehaviourId bagId)
		{
			RPC_AddToBag(bagId);
		}

		public void RemoveFromBag(Vector3 position)
		{
			RPC_RemoveFromBag(position);
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_AddToBag(NetworkBehaviourId backpackId)
		{
			this.backpackId = backpackId;
			_rigidbody.velocity = Vector3.zero;
			_rigidbody.angularVelocity = Vector3.zero;
			UpdateIsVisible();
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_RemoveFromBag(Vector3 position)
		{
			backpackId = NetworkBehaviourId.None;
			transform.position = position;
			UpdateIsVisible();
			_rigidbody.position = position;
			_rigidbody.velocity = Vector3.zero;
			_rigidbody.angularVelocity = Vector3.zero;
			StartTimeoutTimer();
		}

		private void UpdateDetectCollisions()
		{
			_rigidbody.detectCollisions = isVisible && (!isAttached || _detectCollisionWhileGrabbed);
		}

		private void UpdateLayer()
		{
			UpdateLayerRecursively(gameObject, isAttached ? _itemHeldLayer : _itemLayer);
		}

		private void UpdateLayerRecursively(GameObject go, int layer)
		{
			if (go.layer != 26)
			{
				go.layer = layer;
			}
			foreach (Transform child in go.transform)
			{
				UpdateLayerRecursively(child.gameObject, layer);
			}
		}

		private void UpdateFollowTransform()
		{
			if (_cachedAnchor == null)
			{
				_followTransform = null;
				return;
			}
			if (_cachedAnchor.HasInputAuthority)
			{
				switch (_cachedAnchor.location)
				{
					case AttachedLocation.Back:
						_followTransform = PlayerController.instance.backAttachAnchor;
						break;
					case AttachedLocation.RightHand:
						_followTransform = PlayerController.instance.controllerRight;
						break;
					case AttachedLocation.LeftHand:
						_followTransform = PlayerController.instance.controllerLeft;
						break;
					default:
						_followTransform = null;
						break;
				}
			}
			if (_followTransform == null)
			{
				_followTransform = _cachedAnchor.transform;
			}
		}

		public void ResetStuckAnchor()
		{
			if (isStuck && Runner.TryFindObject(stuckAnchorId, out NetworkObject anchorObject))
			{
				Runner.Despawn(anchorObject);
			}
			stuckAnchorId = default;
			HandleStuckAnchorIdChanged();
		}

		public void SetStuckAnchorId(NetworkId networkId, bool release = false)
		{
			stuckAnchorId = networkId;
			HandleStuckAnchorIdChanged();
			if (release && isAttached)
			{
				ReleaseInternal(attachedAnchorId, transform.position, transform.rotation, Vector3.zero, Vector3.zero, false);
			}
		}

		private void UpdateTransformFromStuckAnchor()
		{
			if (_stuckAnchorTransform == null || _stickTransform == null)
			{
				return;
			}
			Matrix4x4 stickToItem = transform.worldToLocalMatrix * _stickTransform.localToWorldMatrix;
			Quaternion rotation = _stuckAnchorTransform.rotation * Quaternion.Inverse(stickToItem.rotation);
			Vector3 position = _stuckAnchorTransform.position + rotation * -stickToItem.GetPosition();
			_rigidbody.position = position;
			_rigidbody.rotation = rotation;
			transform.position = position;
			transform.rotation = rotation;
		}

		private void HandleStuckAnchorIdChanged()
		{
			bool wasStuck = _stuckAnchorTransform != null;
			if (Runner.Exists(stuckAnchorId) && Runner.TryFindObject(stuckAnchorId, out NetworkObject anchorObject))
			{
				_stuckAnchorTransform = anchorObject.transform;
				if (_stuckAnchorTransform.TryGetComponent(out StickyAnchor stickyAnchor) && stickyAnchor != _stuckAnchor)
				{
					if (_stuckAnchor != null)
					{
						_stuckAnchor.onDespawned -= OnStuckAnchorDespawned;
					}
					_stuckAnchor = stickyAnchor;
					_stuckAnchor.onDespawned += OnStuckAnchorDespawned;
				}
			}
			else
			{
				_stuckAnchorTransform = null;
				if (_stuckAnchor != null)
				{
					_stuckAnchor.onDespawned -= OnStuckAnchorDespawned;
				}
				_stuckAnchor = null;
			}
			if (HasStateAuthority)
			{
				UpdateTransformFromStuckAnchor();
				_rigidbody.velocity = Vector3.zero;
				_rigidbody.angularVelocity = Vector3.zero;
				if (_stuckAnchorTransform == null && wasStuck && _followTransform != null)
				{
					SnapToFollow();
				}
			}
			onStuckAnchorChanged?.Invoke(_stuckAnchorTransform);
			UpdateUseGravity();
			UpdateIsFrozen();
			_rigidbody.velocity = Vector3.zero;
			_rigidbody.angularVelocity = Vector3.zero;
		}

		private void OnStuckAnchorDespawned(StickyAnchor stickyAnchor)
		{
			if (HasStateAuthority && stickyAnchor.Object.Id == stuckAnchorId)
			{
				ResetStuckAnchor();
			}
		}

		public void HandleGrabbedChanged()
		{
			UpdateIsVisible();
			bool attached = isAttached;
			_followTransform = null;
			_cachedAnchor = null;
			_cachedInteractor = null;
			if (!attached)
			{
				if (_viewRoot != null)
				{
					_viewRoot.parent = _rootOffset;
					_viewRoot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
				}
				if (_netRigidbody != null)
				{
					_netRigidbody.enabled = true;
				}
			}
			else if (Runner.TryFindBehaviour(attachedAnchorId, out _cachedAnchor))
			{
				_cachedInteractor = _cachedAnchor.GetComponent<HandInteractor>();
				UpdateFollowTransform();
				if (_cachedAnchor.HasStateAuthority)
				{
					bool isHand = _cachedAnchor.location == AttachedLocation.LeftHand || _cachedAnchor.location == AttachedLocation.RightHand;
					if (_allowGrabAnywhere && isHand)
					{
						// grab it at the point closest to the hand
						Vector3 grabPoint = transform.position;
						float closestSqrDistance = float.MaxValue;
						foreach (Collider itemCollider in transform.GetComponentsInChildren<Collider>())
						{
							if (itemCollider.isTrigger)
							{
								continue;
							}
							Vector3 point = itemCollider.ClosestPoint(_followTransform.position);
							float sqrDistance = (_followTransform.position - point).sqrMagnitude;
							if (sqrDistance < closestSqrDistance)
							{
								closestSqrDistance = sqrDistance;
								grabPoint = point;
							}
						}
						_rootOffset.localPosition = Quaternion.Inverse(_followTransform.rotation) * (_rootOffset.position - grabPoint);
						_rootOffset.localRotation = Quaternion.Inverse(_followTransform.rotation) * transform.rotation * _rootOffset.localRotation;
						if (_stuckAnchorTransform == null)
						{
							transform.position = grabPoint;
							transform.rotation = _followTransform.rotation;
						}
						else
						{
							Matrix4x4 stickToItem = transform.worldToLocalMatrix * _stickTransform.localToWorldMatrix;
							Quaternion rotation = _stuckAnchorTransform.rotation * Quaternion.Inverse(stickToItem.rotation);
							transform.position = _stuckAnchorTransform.position + rotation * -stickToItem.GetPosition();
							transform.rotation = rotation;
						}
					}
					else if (_stuckAnchorTransform == null)
					{
						Vector3 rootPosition = Vector3.zero;
						Quaternion rootRotation = Quaternion.identity;
						if (_cachedAnchor.location == AttachedLocation.Item)
						{
							if (_bottomAttachTransform != null)
							{
								rootRotation = Quaternion.Inverse(_bottomAttachTransform.localRotation);
								rootPosition = rootRotation * -_bottomAttachTransform.localPosition;
							}
						}
						else if (isHand)
						{
							bool isRight = _cachedAnchor.location == AttachedLocation.RightHand;
							Transform grabTransform = isRight ? _grabTransformRight : _grabTransformLeft;
							rootPosition = isRight ? GRAB_POS_OFFSET_RIGHT : GRAB_POS_OFFSET_LEFT;
							if (grabTransform != null)
							{
								Matrix4x4 grabToItem = transform.worldToLocalMatrix * grabTransform.localToWorldMatrix;
								rootRotation = Quaternion.Inverse(grabToItem.rotation);
								rootPosition = rootRotation * -grabToItem.GetPosition() + rootPosition;
							}
						}
						_rootOffset.localPosition = rootPosition;
						_rootOffset.localRotation = rootRotation;
					}
					_rigidbody.position = transform.position;
					_rigidbody.rotation = transform.rotation;
					_desiredPosition = transform.position;
					RPC_SetGrabbedOffsets(new GrabbedInfo { rootTranslation = _rootOffset.localPosition, rootRotation = _rootOffset.localRotation });
					SnapToFollow();
					if (!HasStateAuthority)
					{
						if (Runner.GameMode == GameMode.Shared)
						{
							Object.RequestStateAuthority();
						}
						else if (_netRigidbody != null)
						{
							_netRigidbody.enabled = false;
						}
					}
				}
				else
				{
					_followTransform = _cachedAnchor.transform;
				}
			}
			HandleGrabbedInfoChanged();
			UpdateLayer();
			onGrabbedChanged?.Invoke();
			XRInputManager.onRightSecondaryButtonPressed -= HandleUse;
			XRInputManager.onLeftSecondaryButtonPressed -= HandleUse;
			XRInputManager.onRightTriggerButtonPressed -= HandleTriggerUse;
			XRInputManager.onLeftTriggerButtonPressed -= HandleTriggerUse;
			if (_cachedAnchor != null && _cachedAnchor.HasInputAuthority)
			{
				switch (_cachedAnchor.location)
				{
					case AttachedLocation.Back:
						_SFXequip?.Play(transform.position, 1f, SFXPlayMode.LocalAndRemote);
						break;
					case AttachedLocation.RightHand:
						XRInputManager.onRightSecondaryButtonPressed += HandleUse;
						XRInputManager.onRightTriggerButtonPressed += HandleTriggerUse;
						break;
					case AttachedLocation.LeftHand:
						XRInputManager.onLeftSecondaryButtonPressed += HandleUse;
						XRInputManager.onLeftTriggerButtonPressed += HandleTriggerUse;
						break;
				}
			}
		}

		private void InitSpawn()
		{
			_rigidbody.velocity = Vector3.zero;
			_rigidbody.angularVelocity = Vector3.zero;
			_rootOffset.localPosition = Vector3.zero;
			_rootOffset.localRotation = Quaternion.identity;
			grabbedInfo = new GrabbedInfo { rootTranslation = Vector3.zero, rootRotation = Quaternion.identity };
			respawnTimer = TickTimer.None;
			attachedAnchorId = NetworkBehaviourId.None;
			backpackId = NetworkBehaviourId.None;
			HandleGrabbedChanged();
			ResetStuckAnchor();
		}

		public void Respawn()
		{
			RPC_Respawn();
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_Respawn()
		{
			RespawnInternally();
		}

		private void RespawnInternally()
		{
			if (spawnInfo.isSetup)
			{
				transform.position = spawnInfo.position;
				transform.rotation = spawnInfo.rotation;
				_rigidbody.position = transform.position;
				_rigidbody.rotation = transform.rotation;
			}
			InitSpawn();
			_netRigidbody.CopyBackingFieldsToState(false);
			onRespawned?.Invoke();
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_HandleItemSold()
		{
			if (attachedAnchorId != NetworkBehaviourId.None)
			{
				ReleaseInternal(attachedAnchorId, transform.position, transform.rotation, Vector3.zero, Vector3.zero);
			}
			if (_salesAction == TimeoutAction.Destroy)
			{
				Runner.Despawn(Object);
			}
		}

		private void UpdatePlayersAlwaysInterested()
		{
		}

		public void StateAuthorityChanged()
		{
			if (Runner.GameMode != GameMode.Shared)
			{
				return;
			}
			if (HasStateAuthority)
			{
				if (_localNonAuthedInteractor != null)
				{
					GrabInternal(_localNonAuthedInteractor.Id);
				}
				else if (attachedAnchorId != NetworkBehaviourId.None)
				{
					ReleaseInternal(attachedAnchorId, transform.position, transform.rotation, Vector3.zero, Vector3.zero);
				}
				HandleGrabbedChanged();
				if (_rootOffset != null)
				{
					grabbedInfo = new GrabbedInfo { rootTranslation = _rootOffset.localPosition, rootRotation = _rootOffset.localRotation };
				}
				_updatePlayersAlwaysInterestedNextUpdate = true;
			}
			else if (!Runner.ActivePlayers.Contains(Object.StateAuthority) && Runner.IsSharedModeMasterClient)
			{
				Object.RequestStateAuthority();
			}
		}

		private void CheckToAssumeStateAuthority(bool requireMasterClient = true)
		{
			if (!netObjectExists || !Object.IsValid)
			{
				return;
			}
			if (requireMasterClient && !Runner.IsSharedModeMasterClient)
			{
				return;
			}
			if (!Runner.ActivePlayers.Contains(Object.StateAuthority))
			{
				Object.RequestStateAuthority();
			}
		}

		public void HandlePlayerLeft(PlayerRef player)
		{
			_updateStateAuthorityCheckNextUpdate = true;
		}

		private void HandleMasterClientSwitched(PlayerRef player)
		{
			_updateStateAuthorityCheckNextUpdate = true;
		}

		public void HandleAttachedAnchorDespawned(NetworkBehaviourId anchorId)
		{
			if (netObjectExists && anchorId == attachedAnchorId && HasStateAuthority)
			{
				ReleaseInternal(anchorId, transform.position, transform.rotation, Vector3.zero, Vector3.zero);
			}
		}

		public override void Spawned()
		{
			base.Spawned();
			if (!spawnInfo.isSetup && HasStateAuthority)
			{
				spawnInfo = new SpawnInfo { position = transform.position, rotation = transform.rotation, isSetup = true };
			}
			if (HasStateAuthority)
			{
				InitSpawn();
				if ((_itemData.type & ItemData.Type.Purchasable) != 0)
				{
					respawnTimer = TickTimer.CreateFromSeconds(Runner, AUTO_DESTROY_TIME);
				}
			}
			HandleGrabbedChanged();
			HandleBackpackIdChanged();
			HandleStuckAnchorIdChanged();
			if (_itemData.type == ItemData.Type.Loot)
			{
				_lootItems.Add(this);
			}
			_updateVisibilityNextUpdate = true;
			_updatePlayersAlwaysInterestedNextUpdate = true;
			_updateStateAuthorityCheckNextUpdate = true;
		}

		public override void Despawned(NetworkRunner runner, bool hasState)
		{
			base.Despawned(runner, hasState);
			onDespawned?.Invoke(runner);
			if (_itemData.type == ItemData.Type.Loot)
			{
				_lootItems.Remove(this);
			}
		}

		private void HandleUse()
		{
			onUse?.Invoke();
		}

		private void HandleTriggerUse()
		{
			onTriggerUse?.Invoke();
		}

		[ContextMenu("Test Throw")]
		private void TestThrow()
		{
			// passes no interactor, so this throws in the original too
			Release(null, _rigidbody.position, _rigidbody.rotation, _rigidbody.velocity + Vector3.up * 5f, _rigidbody.angularVelocity);
		}

		[ContextMenu("Test Use")]
		private void TestUse()
		{
			onUse?.Invoke();
		}

		[ContextMenu("Test Trigger Use")]
		private void TestTriggerUse()
		{
			onTriggerUse?.Invoke();
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (!isAttached)
			{
				if (_cachedAnchor != null)
				{
					HandleGrabbedChanged();
				}
				if (!backpackId.IsValid && respawnTimer.Expired(Runner))
				{
					RespawnOrDespawn();
				}
			}
			else if (!IsHeldByAnchor())
			{
				Log.Warning("Releasing item because the anchor point does not have it set", new Dictionary<string, object> { { "itemName", _itemData.name } });
				ReleaseInternal(attachedAnchorId, _rigidbody.position, _rigidbody.rotation, Vector3.zero, Vector3.zero, false);
			}
			if (_updatePlayersAlwaysInterestedNextUpdate)
			{
				UpdatePlayersAlwaysInterested();
				_updatePlayersAlwaysInterestedNextUpdate = false;
			}

			bool IsHeldByAnchor()
			{
				if (_cachedAnchor == null)
				{
					HandleGrabbedChanged();
					return _cachedAnchor != null;
				}
				if (!_cachedAnchor.HasStateAuthority)
				{
					_rigidbody.position = _cachedAnchor.transform.position;
					_rigidbody.rotation = _cachedAnchor.transform.rotation;
					_rigidbody.velocity = Vector3.zero;
					_rigidbody.angularVelocity = Vector3.zero;
				}
				if (_cachedAnchor.Object == null || !_cachedAnchor.Object.IsValid)
				{
					return false;
				}
				return _cachedAnchor.Id != attachedAnchorId || _cachedAnchor.grabbedItem == Id;
			}
		}

		public override void Render()
		{
			base.Render();
			if (_updateVisibilityNextUpdate)
			{
				UpdateIsVisible(false);
				_updateVisibilityNextUpdate = false;
			}
			if (_updateStateAuthorityCheckNextUpdate)
			{
				CheckToAssumeStateAuthority();
				_updateStateAuthorityCheckNextUpdate = false;
			}
		}

		public void RespawnOrDespawn()
		{
			if (Object == null || !Object.IsValid)
			{
				return;
			}
			attachedAnchorId = NetworkBehaviourId.None;
			backpackId = NetworkBehaviourId.None;
			if (_timeoutAction == TimeoutAction.Respawn)
			{
				RPC_Respawn();
			}
			else
			{
				Runner.Despawn(Object);
			}
		}

		public void Despawn()
		{
			Runner.Despawn(Object);
		}

		private void ApplyGrabMovement(Vector3 position, Quaternion rotation)
		{
			if (_stickTransform == null)
			{
				_rigidbody.position = position;
				_rigidbody.rotation = rotation;
				transform.position = _rigidbody.position;
				transform.rotation = _rigidbody.rotation;
			}
			else
			{
				Matrix4x4 stickToItem = transform.worldToLocalMatrix * _stickTransform.localToWorldMatrix;
				Quaternion itemRotation = rotation * Quaternion.Inverse(stickToItem.rotation);
				Vector3 itemPosition = position + itemRotation * -stickToItem.GetPosition();
				_rigidbody.position = itemPosition;
				_rigidbody.rotation = itemRotation;
				transform.position = itemPosition;
				transform.rotation = itemRotation;
			}
			Vector3 offset = transform.position - _followTransform.position;
			Vector3 velocity = offset / Time.deltaTime;
			if (velocity.sqrMagnitude > MAX_MOVE_SPEED_SQR)
			{
				offset = velocity.normalized * MAX_MOVE_SPEED * Time.deltaTime;
			}
			PlayerController.instance.AddGrabOffset(offset);
		}

		private void Update()
		{
			if (_cachedAnchor == null || !_cachedAnchor.HasStateAuthority || _followTransform == null)
			{
				return;
			}
			if (_stuckAnchorTransform == null && (transform.position - _followTransform.position).sqrMagnitude > 1f)
			{
				SnapToFollow();
			}
			if (!_affectMovementWhileGrabbed || !_cachedAnchor.affectMovementWhileAttached)
			{
				return;
			}
			if (_stuckAnchorTransform != null)
			{
				ApplyGrabMovement(_stuckAnchorTransform.position, _stuckAnchorTransform.rotation);
				return;
			}
			if (!_isCollidingEnv)
			{
				return;
			}
			for (int i = 0; i < _numContactPoints; i++)
			{
				Vector3 position = transform.position + transform.rotation * _contactPoints[i].localPosition + (_followTransform.position - transform.position);
				Vector3 prevPosition = _contactPoints[i].prevWorldPosition;
				Vector3 velocity = (position - prevPosition) / Time.deltaTime;
				if (velocity.sqrMagnitude > MAX_MOVE_SPEED_SQR)
				{
					position = prevPosition + velocity.normalized * MAX_MOVE_SPEED * Time.deltaTime;
				}
				PlayerController.instance.AddItemContactPoint(position, prevPosition);
			}
		}

		private void LateUpdate()
		{
			if (_cachedAnchor == null)
			{
				return;
			}
			UpdateViewTransform();
			if (_cachedAnchor.HasStateAuthority)
			{
				UpdateVelocities(Time.deltaTime);
			}
		}

		public void UpdateViewTransform()
		{
			if (_followTransform == null)
			{
				return;
			}
			bool affectsMovement = _cachedAnchor != null && _cachedAnchor.HasStateAuthority && _isCollidingEnv && _affectMovementWhileGrabbed && _cachedAnchor.affectMovementWhileAttached;
			if (_stuckAnchorTransform != null || affectsMovement)
			{
				_viewRoot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
			}
			else
			{
				_viewRoot.SetPositionAndRotation(
					_followTransform.position + _followTransform.rotation * _rootOffset.localPosition,
					_followTransform.rotation * _rootOffset.localRotation);
			}
			onUpdatedView?.Invoke();
		}

		private void OnTriggerEnter(Collider other)
		{
			if (netObjectExists && HasStateAuthority)
			{
				ApplyCollisionDamage(other.gameObject, _rigidbody.velocity);
			}
		}

		private void ApplyCollisionDamage(GameObject target, Vector3 velocity)
		{
			if (target == null || !netObjectExists || !HasStateAuthority)
			{
				return;
			}
			IDamageable damageable = target.GetComponentInParent<IDamageable>();
			if (damageable == null || (damageable is NetPlayer player && player.IsMine) || Time.fixedTime - _lastCollisionDmgTime < 0.2f)
			{
				return;
			}
			int damage = (int)((velocity.magnitude - 20f) * _rigidbody.mass * 0.125f);
			if (damage <= 0)
			{
				return;
			}
			damage = Mathf.Min(damage, 15);
			damageable.Hit((int)(_collisionDamageMultiplier * damage), transform.position, _SFXrelease, null, velocity.normalized * damage, "ItemCollision", Id);
			_lastCollisionDmgTime = Time.fixedTime;
		}

		private void OnCollisionEnter(Collision collisionInfo)
		{
			ApplyCollisionDamage(collisionInfo.gameObject, collisionInfo.relativeVelocity);
			if (_cachedAnchor == null || !_cachedAnchor.HasStateAuthority)
			{
				return;
			}
			if (_affectMovementWhileGrabbed && _cachedAnchor.affectMovementWhileAttached && Time.fixedTime - _lastCollisionEnterTime > 0.25f)
			{
				_cachedAnchor.onItemCollision?.Invoke(_cachedAnchor.location, collisionInfo, collisionInfo.relativeVelocity);
			}
			if ((_envLayerMask & (1 << collisionInfo.gameObject.layer)) != 0)
			{
				_isCollidingEnv = true;
				UpdateContactPoints(collisionInfo);
			}
			_lastCollisionEnterTime = Time.fixedTime;
		}

		private void OnCollisionStay(Collision collisionInfo)
		{
			if (_cachedAnchor == null || !_cachedAnchor.HasStateAuthority)
			{
				return;
			}
			if ((_envLayerMask & (1 << collisionInfo.gameObject.layer)) != 0)
			{
				_isCollidingEnv = true;
				UpdateContactPoints(collisionInfo);
			}
		}

		private void UpdateContactPoints(Collision collisionInfo)
		{
			_numContactPoints = collisionInfo.contactCount;
			if (_contactPoints.Length < _numContactPoints)
			{
				_contactPoints = new ItemContactPoint[_numContactPoints];
			}
			Matrix4x4 worldToItem = Matrix4x4.TRS(_rigidbody.position, _rigidbody.rotation, Vector3.one).inverse;
			ContactPoint[] contacts = collisionInfo.contacts;
			_avgContactPoint = Vector3.zero;
			for (int i = 0; i < _numContactPoints; i++)
			{
				Vector3 point = contacts[i].point + contacts[i].normal * 0.01f;
				_contactPoints[i].localPosition = worldToItem.MultiplyPoint(point);
				_contactPoints[i].prevWorldPosition = point;
				_avgContactPoint += point;
			}
			_avgContactPoint /= _numContactPoints;
			_avgContactPointLocal = worldToItem.MultiplyPoint(_avgContactPoint);
		}

		private void UpdateVelocities(float dt)
		{
			if (_cachedAnchor == null || !_cachedAnchor.HasStateAuthority)
			{
				return;
			}
			if (_stuckAnchorTransform != null)
			{
				UpdateTransformFromStuckAnchor();
				_rigidbody.velocity = Vector3.zero;
				_rigidbody.angularVelocity = Vector3.zero;
			}
			else if (_followTransform != null)
			{
				Vector3 targetPosition = _followTransform.position;
				Quaternion targetRotation = _followTransform.rotation;
				Vector3 move = targetPosition - _rigidbody.position;
				(targetRotation * Quaternion.Inverse(_rigidbody.rotation)).ToAngleAxis(out float angle, out Vector3 axis);
				Vector3 turn = angle * axis * Mathf.Deg2Rad;
				if (_isCollidingEnv)
				{
					// let the environment push back at the average contact point
					Vector3 contactTarget = targetPosition + targetRotation * _avgContactPointLocal;
					Vector3 from = _avgContactPoint - _rigidbody.position;
					Vector3 to = contactTarget - _rigidbody.position;
					move -= (contactTarget - _avgContactPoint) * 0.5f;
					turn -= Vector3.Cross(from.normalized, to.normalized) * Vector3.Angle(from, to) * Mathf.Deg2Rad * 0.5f;
				}
				_rigidbody.velocity = move / dt * 0.5f;
				_rigidbody.angularVelocity = turn / dt * 0.5f;
			}
			_isCollidingEnv = false;
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_Teleport(Vector3 position)
		{
			transform.position = position;
		}

		public void InterestEnter(PlayerRef player)
		{
			if (player == Runner.LocalPlayer)
			{
				_updateVisibilityNextUpdate = true;
				_updateStateAuthorityCheckNextUpdate = true;
			}
		}

		public void InterestExit(PlayerRef player)
		{
			if (player == Runner.LocalPlayer)
			{
				_updateVisibilityNextUpdate = true;
			}
		}

	}
}
