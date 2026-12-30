using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace SpatialSys.CommandLib
{
	public class CoroutineCommand : Command
	{
		protected CoroutineGenerator _coroutineGenerator;

		private IEnumerator<Command> _execCoroutine;

		private Command _currInnerCommand;

		private bool _startedThisFrame;

		internal override IEnumerable<Command> _childCommands
		{
			get
			{
				yield return _currInnerCommand;
			}
		}

		public CoroutineCommand(string identifier)
			: base(identifier)
		{
		}

		public CoroutineCommand(CoroutineGenerator coroutineGenerator)
			: base(coroutineGenerator.Method.Name)
		{
			_coroutineGenerator = coroutineGenerator;
		}

		public CoroutineCommand(string identifier, CoroutineGenerator coroutineGenerator)
			: base(identifier)
		{
			_coroutineGenerator = coroutineGenerator;
		}

		protected override void Start()
		{
			CheckShouldContinue();
			if (hasFinalized)
			{
				return;
			}
			_execCoroutine = _coroutineGenerator();
			_startedThisFrame = true;
		}

		protected virtual void CheckShouldContinue()
		{
		}

		protected override bool UpdateInternal(float deltaTime)
		{
			if (_startedThisFrame)
			{
				_startedThisFrame = false;
			}
			else
			{
				CheckShouldContinue();
				if (hasFinalized)
				{
					return true;
				}
			}
			if (_currInnerCommand != null && !_currInnerCommand.Update(deltaTime))
			{
				return false;
			}
			if (!_execCoroutine.MoveNext())
			{
				return true;
			}
			_currInnerCommand = _execCoroutine.Current;
			if (_currInnerCommand != null)
			{
				_currInnerCommand._parentCommand = this;
				if (_currInnerCommand.Update(deltaTime))
				{
					_currInnerCommand = null;
				}
			}
			return false;
		}

		public override void Cancel()
		{
			if (!hasFinalized && _execCoroutine != null)
			{
				_execCoroutine.Current?.Cancel();
				_execCoroutine?.Dispose();
			}
			base.Cancel();
		}

		public override string ToString()
		{
			return "CoroutineCommand[identifier=" + identifier + ", generator=" + _coroutineGenerator.Method.Name + "]";
		}
	}
}
