using System;

namespace ModifiedValues
{
	/// <summary>
	/// How a fractional result is converted back to an integer, e.g. in ModifiedInt.MulFloat().
	/// </summary>
	public enum RoundingMode
	{
		/// <summary>Round to the nearest integer, midpoints away from zero (2.5 -> 3, -2.5 -> -3).</summary>
		Round,
		/// <summary>Round down. Beware float imprecision: 10 * 0.7f is 6.99999..., which floors to 6.</summary>
		Floor,
		/// <summary>Round up.</summary>
		Ceil,
		/// <summary>Round toward zero.</summary>
		Truncate
	}

	public static class RoundingModeExtensions
	{
		public static double Apply(this RoundingMode rounding, double value)
		{
			switch (rounding)
			{
				case RoundingMode.Floor: return Math.Floor(value);
				case RoundingMode.Ceil: return Math.Ceiling(value);
				case RoundingMode.Truncate: return Math.Truncate(value);
				default: return Math.Round(value, MidpointRounding.AwayFromZero);
			}
		}
	}
}
