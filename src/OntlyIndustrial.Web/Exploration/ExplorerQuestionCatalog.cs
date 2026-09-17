using PySharpLib;
using PySharpLib.Runtime;

namespace OntlyIndustrial.Web.Exploration;

public sealed class ExplorerQuestionCatalog
{
    public ExplorerQuestionCatalog(string configurationRoot)
    {
        var path = Path.Combine(configurationRoot, "Questions", "questions.py");
        if (!File.Exists(path))
            throw new FileNotFoundException("PySharp question catalog not found.", path);

        var module = new PyEngine().Run(File.ReadAllText(path), path);
        if (!module.Dict.TryGet("questions", out var value) ||
            ClrMarshal.ToPlainObject(value) is not List<object?> rows)
            throw new InvalidDataException($"'{path}' must assign a list to 'questions'.");

        Questions = rows.Select(Map).ToArray();
    }

    public IReadOnlyList<ExplorerQuestion> Questions { get; }

    private static ExplorerQuestion Map(object? row)
    {
        if (row is not Dictionary<string, object?> item)
            throw new InvalidDataException("Every question must be a Python dictionary.");

        string Required(string key) => Convert.ToString(item.GetValueOrDefault(key)) is { Length: > 0 } text
            ? text
            : throw new InvalidDataException($"Question property '{key}' is required.");

        return new(Required("id"), Required("number"), Required("prompt"), Required("subject"));
    }
}
