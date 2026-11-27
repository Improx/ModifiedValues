using System;

namespace ModifiedValues
{
	/// <summary>
	/// Thrown when a dependency (added with AddDependency, or declared by an attached
	/// Modifier such as a *Dynamic one) would make a ModifiedValue depend on itself,
	/// directly or through other ModifiedValues. Also thrown when calculating Value
	/// recurses into itself without end, e.g. a BaseValueGetter or Modifier operation
	/// that reads the very value it belongs to.
	/// </summary>
	public class CircularDependencyException : InvalidOperationException
	{
		public CircularDependencyException(string message) : base(message) { }
	}
}
