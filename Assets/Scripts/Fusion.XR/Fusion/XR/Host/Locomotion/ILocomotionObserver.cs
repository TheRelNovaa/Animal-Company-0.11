namespace Fusion.XR.Host.Locomotion
{
	public interface ILocomotionObserver
	{
		void OnDidMove();

		void OnDidMoveFadeFinished();
	}
}
