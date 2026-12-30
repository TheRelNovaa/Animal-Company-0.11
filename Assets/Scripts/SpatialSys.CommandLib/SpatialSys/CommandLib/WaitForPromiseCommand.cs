using System;
using RSG;

namespace SpatialSys.CommandLib
{
	public class WaitForPromiseCommand : Command
	{
		private IPromise _promise;

		private bool _promiseCompleted;

		private Exception _exc;

		private bool _abortOnReject;

		public WaitForPromiseCommand(IPromise promise, bool abortOnReject = false)
			: this("WaitForPromiseCommand", promise, abortOnReject)
		{
		}

		public WaitForPromiseCommand(string identifier, IPromise promise, bool abortOnReject = false)
			: base(identifier)
		{
			_abortOnReject = abortOnReject;
			state = CommandState.Running;
			promise.Finally(() => _promiseCompleted = true);
			if (_abortOnReject)
			{
				promise.Catch(exc => Abort(exc));
			}
		}

		protected override bool UpdateInternal(float deltaTime)
		{
			if (_exc != null)
			{
				throw new Exception(string.Format("Promise handled by {0} completed with an error.", this), _exc);
			}
			return _promiseCompleted;
		}

		public override string ToString()
		{
			return "WaitForPromiseCommand[identifier=" + identifier + "]";
		}
	}
	public class WaitForPromiseCommand<T> : Command
	{
		private IPromise<T> _promise;

		private bool _promiseCompleted;

		private Exception _exc;

		private bool _abortOnReject;

		public WaitForPromiseCommand(IPromise<T> promise, bool abortOnReject = false)
			: this("WaitForPromiseCommand", promise, abortOnReject)
		{
		}

		public WaitForPromiseCommand(string identifier, IPromise<T> promise, bool abortOnReject = false)
			: base(identifier)
		{
			_abortOnReject = abortOnReject;
			state = CommandState.Running;
			promise.Finally(() => _promiseCompleted = true);
			if (_abortOnReject)
			{
				promise.Catch(exc => Abort(exc));
			}
		}

		protected override bool UpdateInternal(float deltaTime)
		{
			if (_exc != null)
			{
				throw new Exception(string.Format("Promise handled by {0} completed with an error.", this), _exc);
			}
			return _promiseCompleted;
		}

		public override string ToString()
		{
			return "WaitForPromiseCommand[identifier=" + identifier + "]";
		}
	}
}
