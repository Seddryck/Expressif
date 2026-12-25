using System.Data.Common;
using DubUrl.Provider.PostgreSql.Sql;
using DubUrl.Provider.SqlServer.Sql;
using DubUrl.QueryModel;
using DubUrl.Querying.Dialects;
using Expressif.Bindings;
using Expressif.Library.Composition;
using Expressif.Planning;
using Expressif.Syntax;
using Microsoft.Data.SqlClient;
using Npgsql;

namespace Expressif.QueryModel.Testing;

public class QueryTranslationTests
{
    private const string Source = ".amount | greater-than(100)";
    private static readonly int?[] Amounts = [99, 100, 101, null];
    private static readonly RecordLogicalSchema Declared = Schema("decimal");

    private static RecordLogicalSchema Schema(string type) => new(
        new Dictionary<string, LogicalSchemaField> { ["amount"] = new(new ScalarLogicalSchema(type, true)) }, false);

    private static PredicateTranslator.Translation Translate(string text, RecordLogicalSchema schema)
    {
        var plan = LogicalPlannerFactory.Create().Build(ExpressionParser.Parse(text));
        return PredicateTranslator.Translate(LogicalSchemaAnalyzer.AnalyzePlan(plan, schema), schema);
    }

    private static bool[] Evaluate(string text)
    {
        var expression = new ExpressionFactory(new ExpressionBinder()).Create(text);
        return Amounts.Select(amount => (bool)expression.Evaluate(new Dictionary<string, object?> { ["amount"] = amount })!).ToArray();
    }

    [TestCase(true, "(CASE WHEN ([amount] > @p1) THEN 1 ELSE 0 END = 1)")]
    [TestCase(false, "((\"amount\" > $1) IS TRUE)")]
    public void RendersAnalyzedPlan(bool sqlServer, string expected)
    {
        var translated = Translate(Source, Declared);
        var renderer = sqlServer ? TSqlDialect.CreateQueryRenderer() : PgsqlDialect.CreateQueryRenderer();
        var result = renderer.RenderPredicate(translated.Predicate, translated.Bindings.ToDictionary());
        Assert.That(result.Sql, Is.EqualTo(expected));
        Assert.That(result.Bindings, Is.EqualTo(new[] { new QueryBinding("threshold", 100m) }));
        Assert.That(Evaluate(Source), Is.EqualTo(new[] { false, false, true, false }));
        var negated = Translate(Source + " | is-false", Declared);
        Assert.That(negated.Predicate, Is.EqualTo(new Not(translated.Predicate)));
        Assert.That(Evaluate(Source + " | is-false"), Is.EqualTo(new[] { true, true, false, true }));
        Assert.That(renderer.RenderPredicate(negated.Predicate, negated.Bindings.ToDictionary()).Sql, Is.EqualTo($"(NOT {expected})"));
    }

    [TestCase(".unknown | greater-than(100)", "decimal", "Unknown field")]
    [TestCase(Source, "text", "coercion")]
    [TestCase(".amount | less-than(100)", "decimal", "operator")]
    [TestCase(".amount | length | greater-than(100)", "decimal", "operator")]
    public void RejectsUnsupportedPlans(string text, string type, string reason)
        => Assert.That(() => Translate(text, Schema(type)), Throws.TypeOf<NotSupportedException>().With.Message.Contains(reason));

    [TestCase(true, "QUERYMODEL_SQLSERVER")]
    [TestCase(false, "QUERYMODEL_POSTGRES")]
    public void ProjectionAndFilterAgreeWithEvaluation(bool sqlServer, string variable)
    {
        var connectionString = Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrEmpty(connectionString))
            Assert.Ignore($"Set {variable} for the live comparison.");
        using DbConnection connection = sqlServer ? new SqlConnection(connectionString) : new NpgsqlConnection(connectionString);
        connection.Open();
        var renderer = sqlServer ? TSqlDialect.CreateQueryRenderer() : PgsqlDialect.CreateQueryRenderer();
        var sales = new NamedSource(new ObjectName("sales"));
        var id = new Projection(new Column("id"));
        foreach (var text in new[] { Source, Source + " | is-false", Source + " | is-false | is-false" })
        {
            var translated = Translate(text, Declared);
            var expected = Evaluate(text);
            var bindings = translated.Bindings.ToDictionary();
            var select = new SelectQuery(sales, [new(translated.Predicate, "matches")]);
            var filter = new SelectQuery(sales, [id], translated.Predicate);
            Assert.That(Execute(connection, renderer.Render(select, bindings), sqlServer), Is.EqualTo(expected));
            Assert.That(Execute(connection, renderer.Render(filter, bindings), sqlServer),
                Is.EqualTo(Enumerable.Range(0, 4).Where(i => expected[i])));
        }

        var raw = ((IsTrue)Translate(Source, Declared).Predicate).Operand;
        var values = new Dictionary<string, object?> { ["threshold"] = 100m };
        var nullable = new SelectQuery(sales, [new(raw)]);
        Assert.That(Execute(connection, renderer.Render(nullable, values), sqlServer), Is.EqualTo(new object?[] { false, false, true, null }));
        var negation = new SelectQuery(sales, [id], new Not(raw));
        Assert.That(Execute(connection, renderer.Render(negation, values), sqlServer), Is.EqualTo(new[] { 0, 1 }));
    }

    private static IEnumerable<object?> Execute(DbConnection connection, RenderedQuery query, bool sqlServer)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "WITH sales(id, amount) AS (SELECT 0, 99 UNION ALL SELECT 1, 100 UNION ALL SELECT 2, 101 UNION ALL SELECT 3, NULL) "
            + query.Sql + " ORDER BY id";
        foreach (var binding in query.Bindings)
        {
            var parameter = command.CreateParameter();
            if (sqlServer)
                parameter.ParameterName = $"@p{command.Parameters.Count + 1}";
            parameter.Value = binding.Value!;
            command.Parameters.Add(parameter);
        }

        using var reader = command.ExecuteReader();
        while (reader.Read())
            yield return reader.IsDBNull(0) ? null : reader.GetValue(0);
    }
}
