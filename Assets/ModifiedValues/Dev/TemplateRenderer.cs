using System;
using System.Collections.Generic;
using System.IO;

namespace ModifiedValues.Dev
{
	/// <summary>
	/// Renders the typed classes and drawers from the templates in Dev/Templates.
	/// Kept free of Unity dependencies, so the standalone test suite (Tests/) can check that
	/// the generated files are up to date and can regenerate them without Unity.
	///
	/// Templates use explicit placeholders, so nothing else in a template is ever changed:
	///   {{TypeName}}  the type's name in identifiers, e.g. Float in ModifiedFloat
	///   {{type}}      the C# type keyword, e.g. float
	/// </summary>
	public static class TemplateRenderer
	{
		public const string TypeNamePlaceholder = "{{TypeName}}";
		public const string TypePlaceholder = "{{type}}";

		public sealed class Job
		{
			/// <summary>Template file name in Dev/Templates.</summary>
			public string Template;
			/// <summary>Output path relative to the package root, with {0} for the type name.</summary>
			public string OutputPathFormat;
			/// <summary>Line ending of the generated files.</summary>
			public string NewLine;
			/// <summary>(TypeName, type keyword) pairs.</summary>
			public (string TypeName, string Type)[] Types;
		}

		public static readonly Job[] Jobs =
		{
			new Job
			{
				Template = "ModifiedContinuous.template.txt",
				OutputPathFormat = "Runtime/Modified{0}.cs",
				NewLine = "\r\n",
				Types = new[] { ("Float", "float"), ("Double", "double"), ("Decimal", "decimal") },
			},
			new Job
			{
				Template = "ModifiedDiscrete.template.txt",
				OutputPathFormat = "Runtime/Modified{0}.cs",
				NewLine = "\r\n",
				Types = new[] { ("Int", "int"), ("Uint", "uint"), ("Long", "long"), ("Ulong", "ulong") },
			},
			new Job
			{
				//ModifiedBool.cs itself is hand-written, but its drawer is generated.
				Template = "ModifiedPropertyDrawer.template.txt",
				OutputPathFormat = "Editor/Modified{0}PropertyDrawer.cs",
				NewLine = "\n",
				Types = new[] { ("Float", "float"), ("Double", "double"), ("Decimal", "decimal"), ("Int", "int"), ("Uint", "uint"), ("Long", "long"), ("Ulong", "ulong"), ("Bool", "bool") },
			},
		};

		public static string Render(string template, string templateName, string typeName, string type, string newLine)
		{
			string header =
				"// Generated from Dev/Templates/" + templateName + " by Tools > ModifiedValues > Generate classes and drawers.\n" +
				"// Don't edit this file: edit the template and regenerate.\n";
			string text = header + template.Replace("\r\n", "\n")
				.Replace(TypeNamePlaceholder, typeName)
				.Replace(TypePlaceholder, type);
			int leftover = text.IndexOf("{{", StringComparison.Ordinal);
			if (leftover >= 0)
			{
				int lineEnd = text.IndexOf('\n', leftover);
				string line = text.Substring(leftover, (lineEnd < 0 ? text.Length : lineEnd) - leftover);
				throw new InvalidOperationException($"Unknown placeholder in {templateName}: {line}");
			}
			return newLine == "\n" ? text : text.Replace("\n", newLine);
		}

		/// <summary>
		/// Renders every generated file. Returns (output path, content) pairs; paths are
		/// <paramref name="packageRoot"/> combined with each job's output path.
		/// </summary>
		public static List<(string Path, string Content)> RenderAll(string packageRoot)
		{
			var results = new List<(string, string)>();
			foreach (Job job in Jobs)
			{
				string template = File.ReadAllText(Path.Combine(packageRoot, "Dev", "Templates", job.Template));
				foreach ((string typeName, string type) in job.Types)
				{
					string path = Path.Combine(packageRoot, string.Format(job.OutputPathFormat, typeName));
					results.Add((path, Render(template, job.Template, typeName, type, job.NewLine)));
				}
			}
			return results;
		}

		/// <summary>
		/// Writes every generated file whose content differs. Returns the paths written.
		/// </summary>
		public static List<string> GenerateAll(string packageRoot)
		{
			var written = new List<string>();
			foreach ((string path, string content) in RenderAll(packageRoot))
			{
				if (File.Exists(path) && File.ReadAllText(path) == content) continue;
				File.WriteAllText(path, content);
				written.Add(path);
			}
			return written;
		}
	}
}
