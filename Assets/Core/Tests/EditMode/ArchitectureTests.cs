using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

/// <summary>Keeps every folder under Assets/Games self-contained.</summary>
public class ArchitectureTests
{
    private static string[] GameFolders => Directory.GetDirectories(Path.Combine(Application.dataPath, "Games"));

    [Test]
    public void EveryGameHasItsOwnRuntimeAssembly()
    {
        foreach (var folder in GameFolders)
        {
            var name = Path.GetFileName(folder);
            Assert.IsTrue(File.Exists(Path.Combine(folder, "Runtime", "Karcade." + name + ".asmdef")),
                name + " needs Runtime/Karcade." + name + ".asmdef");
            var loose = Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
                .Select(f => f.Substring(folder.Length + 1).Replace('\\', '/'))
                .Where(f => !f.StartsWith("Runtime/") && !f.StartsWith("Tests/"));
            CollectionAssert.IsEmpty(loose, name + " has code outside Runtime/ and Tests/");
        }
    }

    [Test]
    public void GamesAndCoreDoNotDependOnGames()
    {
        var runtimeFolders = GameFolders.Select(f => Path.Combine(f, "Runtime"))
            .Append(Path.Combine(Application.dataPath, "Core", "Runtime"));
        foreach (var folder in runtimeFolders)
            foreach (var asmdef in Directory.GetFiles(folder, "*.asmdef"))
            {
                var references = Regex.Match(File.ReadAllText(asmdef), "\"references\"\\s*:\\s*\\[([^\\]]*)\\]");
                var karcade = Regex.Matches(references.Groups[1].Value, "Karcade\\.[\\w.]+")
                    .Cast<Match>().Select(m => m.Value);
                CollectionAssert.IsSubsetOf(karcade, new[] { "Karcade.Core" }, Path.GetFileName(asmdef));
                // GUID references would slip past the name check above.
                StringAssert.DoesNotContain("GUID:", references.Value, Path.GetFileName(asmdef));
            }
    }
}
