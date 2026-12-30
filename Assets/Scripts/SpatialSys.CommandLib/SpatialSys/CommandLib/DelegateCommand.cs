using System;

namespace SpatialSys.CommandLib
{
	public class DelegateCommand : Command
	{
		private Action _commandDelegate;

		public DelegateCommand(Action commandDelegate)
			: base(commandDelegate.Method.Name)
		{
			_commandDelegate = commandDelegate;
		}

		public DelegateCommand(string identifier, Action commandDelegate)
			: base(identifier)
		{
			_commandDelegate = commandDelegate;
		}

		protected override bool UpdateInternal(float deltaTime)
		{
			_commandDelegate();
			return true;
		}

		public override string ToString()
		{
			return "DelegateCommand[identifier=" + identifier + ", delegate=" + _commandDelegate.Method.Name + "]";
		}
	}
}
