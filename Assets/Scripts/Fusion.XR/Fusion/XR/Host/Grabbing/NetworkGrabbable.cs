using UnityEngine;
using UnityEngine.Events;

namespace Fusion.XR.Host.Grabbing
{
	[DefaultExecutionOrder(130)]
	public abstract class NetworkGrabbable : NetworkBehaviour
	{
		public const int EXECUTION_ORDER = 130;

		[Header("Events")]
		public UnityEvent onDidUngrab = new UnityEvent();

		public UnityEvent<NetworkGrabber> onDidGrab = new UnityEvent<NetworkGrabber>();

		public virtual NetworkGrabber CurrentGrabber { get; set; }

		public bool IsGrabbed => CurrentGrabber != null;

		public abstract void Grab(NetworkGrabber newGrabber, GrabInfo newGrabInfo);

		public abstract void Ungrab(NetworkGrabber grabber, GrabInfo newGrabInfo);

		public void DidGrab()
		{
			onDidGrab?.Invoke(CurrentGrabber);
		}

		public void DidUngrab(NetworkGrabber lastGrabber)
		{
			if (onDidGrab != null)
			{
				onDidUngrab.Invoke();
			}
		}
	}
}
