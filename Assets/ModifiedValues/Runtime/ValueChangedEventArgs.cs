using System;

namespace ModifiedValues
{
	/// <summary>
	/// Arguments of ModifiedValue&lt;T&gt;.ValueChanged.
	/// </summary>
	public class ValueChangedEventArgs<T> : EventArgs
	{
		/// <summary>
		/// The previously reported value.
		/// </summary>
		public T OldValue { get; }

		/// <summary>
		/// The new current value.
		/// </summary>
		public T NewValue { get; }

		public ValueChangedEventArgs(T oldValue, T newValue)
		{
			OldValue = oldValue;
			NewValue = newValue;
		}
	}
}
