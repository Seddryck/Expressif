# Translating a numeric predicate

This non-packable example uses the Expressif logical planner and schema analyzer. It translates a declared numeric field, a decimal greater-than threshold and optional Boolean `is-false` calls. Each negation acts on a two-valued result. The logical parameter and its ordered bindings stay separate.

For each engine the same test compares `.amount | greater-than(100)` with the Expressif runtime for 99, 100, 101 and null. It checks projections and filters with zero, one and two negations. It also checks that a raw SQL comparison preserves unknown for null and that negating the raw comparison still excludes null. The fixtures use read-only common table expressions and need no persistent tables.

Unknown fields, implicit conversions and unrelated operators fail before rendering. For example, SQL Server LEN ignores trailing spaces, so translating length by function name could change the result.

## Running the tests

Run `dotnet test Expressif.QueryModel.Testing` for the rendering, translation and in-memory database tests. Supply the connection strings below via the environment to enable external engine tests. Each missing connection string skips only its own live case.

| Database | Connector | Connection |
| --- | --- | --- |
| SQLite | Microsoft.Data.Sqlite | In memory |
| DuckDB | DuckDB.NET.Data | In memory |
| SQL Server | Microsoft.Data.SqlClient | `QUERYMODEL_SQLSERVER` |
| PostgreSQL | Npgsql | `QUERYMODEL_POSTGRES` |
| MySQL | MySqlConnector | `QUERYMODEL_MYSQL` |
| Oracle | Oracle.ManagedDataAccess.Core | `QUERYMODEL_ORACLE` |
| Databricks SQL | System.Data.Odbc | `QUERYMODEL_DATABRICKS` |

With Docker running, `pwsh -NoProfile -File ./Expressif.QueryModel.Testing/Test-Databases.ps1` starts temporary SQL Server 2022 Developer Edition, PostgreSQL 14, MySQL 8.4 and Oracle Database Free containers. The script accepts the Microsoft license for SQL Server, binds loopback ports and stops the containers when finished. CI runs this script on .NET 8, 9 and 10.

For Databricks, install the Databricks ODBC driver and supply a warehouse ODBC connection string from your secret store. The driver needs positional parameter support and the identity needs permission to use the warehouse. The script preserves this setting and runs the same test against the remote warehouse when supplied. Pull request runners have no warehouse credentials. The Providers repository also runs its own read-only QueryModel checks in the protected Databricks QA suite.

The package versions can be overridden with `QueryModelVersion` and `QueryProviderVersion` to validate local candidates. Production Expressif projects remain independent of DubUrl.
