using System;
using System.Collections.Generic;
using UnityEngine;

namespace Less3.ForceGraph
{
	public abstract class ForceGraph : ScriptableObject
	{
		public List<ForceNode> nodes = new List<ForceNode>();

		public List<ForceConnection> connections = new List<ForceConnection>();

		public virtual bool ValidateConnectionRequest(ForceNode from, ForceNode to, Type connectionType)
		{
			foreach (ForceConnection connection in connections)
			{
				if ((connection.from == from && connection.to == to) || (connection.from == to && connection.to == from))
				{
					return false;
				}
			}
			return true;
		}

		public abstract List<(string, Type)> GraphNodeTypes();

		public abstract Dictionary<Type, List<(string, Type)>> GraphConnectionTypes();
	}
}
