using System.Data.Common;
using System.Data.Odbc;
using System.Globalization;
using DubUrl.Provider.DuckDb.Sql;
using DubUrl.Provider.MySql.Sql;
using DubUrl.Provider.Oracle.Sql;
using DubUrl.Provider.PostgreSql.Sql;
using DubUrl.Provider.Spark.Sql;
using DubUrl.Provider.Sqlite.Sql;
using DubUrl.Provider.SqlServer.Sql;
using DubUrl.QueryModel;
using DubUrl.Querying.Dialects;
using DuckDB.NET.Data;
using Expressif.Bindings;
using Expressif.Library.Composition;
using Expressif.Planning;
using Expressif.Syntax;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using Npgsql;
using Oracle.ManagedDataAccess.Client;

namespace Expressif.QueryModel.Testing;

public class QueryTranslationTests
{
    public enum Engine { SqlServer, PostgreSql, Sqlite, DuckDb, MySql, Databricks, Oracle }

    private static QueryRenderer CreateRenderer(Engine engine) => engine switch
    {
        Engine.SqlServer => TSqlDialect.CreateQueryRenderer(),
        Engine.PostgreSql => PgsqlDialect.CreateQueryRenderer(),
        Engine.Sqlite => SqliteDialect.CreateQueryRenderer(),
        Engine.DuckDb => DuckDbDialect.CreateQueryRenderer(),
        Engine.MySql => MySqlDialect.CreateQueryRenderer(),
        Engine.Databricks => DatabricksSqlDialect.CreateQueryRenderer(),
        Engine.Oracle => OracleDialect.CreateQueryRenderer(),
        _ => throw new ArgumentOutOfRangeException(nameof(engine))
    };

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

    [TestCase(Engine.SqlServer, "(CASE WHEN ([amount] > @p1) THEN 1 ELSE 0 END = 1)")]
    [TestCase(Engine.PostgreSql, "((\"amount\" > $1) IS TRUE)")]
    [TestCase(Engine.Sqlite, "((\"amount\" > @p1) IS TRUE)")]
    [TestCase(Engine.DuckDb, "((amount > ?) IS TRUE)")]
    [TestCase(Engine.MySql, "((`amount` > @p1) IS TRUE)")]
    [TestCase(Engine.Databricks, "((`amount` > ?) IS TRUE)")]
    [TestCase(Engine.Oracle, "(CASE WHEN (\"amount\" > :p1) THEN 1 ELSE 0 END = 1)")]
    public void RendersAnalyzedPlan(Engine engine, string expected)
    {
        var translated = Translate(Source, Declared);
        var renderer = CreateRenderer(engine);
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

    private static string ConnectionString(string variable)
    {
        var connectionString = Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrWhiteSpace(connectionString))
            Assert.Ignore($"Set {variable} for the live comparison.");
        return connectionString;
    }

    private static DbConnection CreateConnection(Engine engine) => engine switch
    {
        Engine.SqlServer => new SqlConnection(ConnectionString("QUERYMODEL_SQLSERVER")),
        Engine.PostgreSql => new NpgsqlConnection(ConnectionString("QUERYMODEL_POSTGRES")),
        Engine.Sqlite => new SqliteConnection("Data Source=:memory:"),
        Engine.DuckDb => new DuckDBConnection("DataSource=:memory:"),
        Engine.MySql => new MySqlConnection(ConnectionString("QUERYMODEL_MYSQL")),
        Engine.Databricks => new OdbcConnection(ConnectionString("QUERYMODEL_DATABRICKS")),
        Engine.Oracle => new OracleConnection(ConnectionString("QUERYMODEL_ORACLE")),
        _ => throw new ArgumentOutOfRangeException(nameof(engine))
    };

    [Test]
    public void ProjectionAndFilterAgreeWithEvaluation([Values] Engine engine)
    {
        using var connection = CreateConnection(engine);
        connection.Open();
        var renderer = CreateRenderer(engine);
        var sales = new NamedSource(new ObjectName("sales"), "s");
        var id = new Projection(new Column("id", "s"));
        foreach (var text in new[] { Source, Source + " | is-false", Source + " | is-false | is-false" })
        {
            var translated = Translate(text, Declared);
            var expected = Evaluate(text);
            var bindings = translated.Bindings.ToDictionary();
            var select = new SelectQuery(sales, [new(translated.Predicate, "matches")]);
            var filter = new SelectQuery(sales, [id], translated.Predicate);
            Assert.That(Execute(connection, renderer.Render(select, bindings), predicate: true), Is.EqualTo(expected));
            Assert.That(Execute(connection, renderer.Render(filter, bindings), predicate: false),
                Is.EqualTo(Enumerable.Range(0, 4).Where(i => expected[i])));
        }

        var raw = ((IsTrue)Translate(Source, Declared).Predicate).Operand;
        var values = new Dictionary<string, object?> { ["threshold"] = 100m };
        var nullable = new SelectQuery(sales, [new(raw)]);
        Assert.That(Execute(connection, renderer.Render(nullable, values), predicate: true), Is.EqualTo(new object?[] { false, false, true, null }));
        var negation = new SelectQuery(sales, [id], new Not(raw));
        Assert.That(Execute(connection, renderer.Render(negation, values), predicate: false), Is.EqualTo(new[] { 0, 1 }));
    }

    private static string WithSalesRows(DbConnection connection, string sql)
    {
        // A numeric column gives SQLite the affinity needed to compare a bound decimal.
        var fixture = connection switch
        {
            SqliteConnection => "WITH sales(id, amount) AS (SELECT 0, CAST(99 AS NUMERIC) UNION ALL SELECT 1, CAST(100 AS NUMERIC) " +
                "UNION ALL SELECT 2, CAST(101 AS NUMERIC) UNION ALL SELECT 3, CAST(NULL AS NUMERIC)) ",
            OracleConnection => "WITH \"sales\"(\"id\", \"amount\") AS (SELECT 0, 99 FROM dual UNION ALL SELECT 1, 100 FROM dual " +
                "UNION ALL SELECT 2, 101 FROM dual UNION ALL SELECT 3, NULL FROM dual) ",
            _ => "WITH sales(id, amount) AS (SELECT 0, 99 UNION ALL SELECT 1, 100 UNION ALL SELECT 2, 101 UNION ALL SELECT 3, NULL) "
        };
        return fixture + sql + (connection is OracleConnection ? " ORDER BY \"id\"" : " ORDER BY id");
    }

    private static void Bind(DbCommand command, IReadOnlyList<QueryBinding> bindings)
    {
        if (command is OracleCommand oracle)
            oracle.BindByName = true;

        foreach (var binding in bindings)
        {
            var parameter = command.CreateParameter();
            if (command is SqlCommand or SqliteCommand or MySqlCommand)
                parameter.ParameterName = $"@p{command.Parameters.Count + 1}";
            else if (command is OracleCommand)
                parameter.ParameterName = $"p{command.Parameters.Count + 1}";
            parameter.Value = binding.Value!;
            command.Parameters.Add(parameter);
        }
    }

    private static IEnumerable<object?> Execute(DbConnection connection, RenderedQuery query, bool predicate)
    {
        using var command = connection.CreateCommand();
        command.CommandText = WithSalesRows(connection, query.Sql);
        Bind(command, query.Bindings);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            if (reader.IsDBNull(0))
                yield return null;
            else if (!predicate)
                yield return Convert.ToInt32(reader.GetValue(0), CultureInfo.InvariantCulture);
            else
                yield return Convert.ToDecimal(reader.GetValue(0), CultureInfo.InvariantCulture) switch
                {
                    0 => false,
                    1 => true,
                    _ => throw new InvalidOperationException("Expected a Boolean or a numeric zero or one.")
                };
        }
    }
}
