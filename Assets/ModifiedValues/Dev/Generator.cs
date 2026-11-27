using UnityEditor;
using UnityEngine;

namespace ModifiedValues.Dev
{
	public static class Generator
	{
		private const string PackageRoot = "Assets/ModifiedValues";

		/// <summary>
		/// Generates the typed ModifiedValue classes (except the hand-written ModifiedBool)
		/// and all property drawers from the templates in Dev/Templates.
		/// See TemplateRenderer for the placeholders. Without Unity, run
		/// `dotnet run -- --generate` in Tests/ to do the same.
		/// </summary>
		[MenuItem("Tools/ModifiedValues/Generate classes and drawers")]
		public static void Generate()
		{
			var written = TemplateRenderer.GenerateAll(PackageRoot);
			Debug.Log(written.Count == 0
				? "ModifiedValues classes and drawers are already up to date."
				: $"Generated {written.Count} ModifiedValues file(s):\n" + string.Join("\n", written));
			AssetDatabase.Refresh();
		}
	}
}
