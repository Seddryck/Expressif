using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Expressif.Cli.Tests;

[NonParallelizable]
public class SqlTutorialTests
{
    private static readonly string Tutorial = Path.Combine(AppContext.BaseDirectory, "SqlTutorial");

    public static IEnumerable<TestCaseData> Exercises()
    {
        foreach (var lesson in new[] { "rows", "relationships", "demand" })
        {
            var markdown = File.ReadAllText(Path.Combine(Tutorial, lesson + ".md"));
            foreach (var section in markdown.ReplaceLineEndings("\n").Split("\n## ").Skip(1))
            {
                yield return new TestCaseData(section)
                    .SetName($"SQL tutorial - {section.Split('\n')[0]}");
            }
        }
    }

    [TestCaseSource(nameof(Exercises))]
    [Category("documentation")]
    public async Task Run_ClubExercise_ReturnsPublishedJson(string section)
    {
        var expression = ReadBlock(section, "expressif");
        var expected = JsonNode.Parse(ReadBlock(section, "json"));
        var original = Console.Out;
        using var output = new StringWriter();
        try
        {
            Console.SetOut(output);
            var exitCode = await CliInvoker.InvokeAsync(
                ["run", expression, "--source", Path.Combine(Tutorial, "club.json"), "--output", "json"]);
            Assert.That(exitCode, Is.Zero);
        }
        finally
        {
            Console.SetOut(original);
        }

        Assert.That(JsonNode.DeepEquals(expected, JsonNode.Parse(output.ToString())), Is.True,
            $"Expected {expected}, got {output}");
    }

    private static string ReadBlock(string section, string language)
    {
        var match = Regex.Match(section, $@"```{language}\n(.*?)\n```", RegexOptions.Singleline);
        Assert.That(match.Success, Is.True, $"Missing {language} block.");
        return match.Groups[1].Value;
    }
}
