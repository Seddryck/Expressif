# Translating a numeric predicate

This non-packable example uses the official logical planner and schema analyzer. It translates a declared numeric field, a decimal greater-than threshold and optional Boolean is-false calls. Each is-false negates a result that is already two-valued. The logical parameter and its ordered binding stay separate.

Run `dotnet test Expressif.QueryModel.Testing` for the offline tests. To include the two engine tests, supply connection strings through QUERYMODEL_SQLSERVER and QUERYMODEL_POSTGRES in the environment. The tests issue read-only SELECT statements over four rows defined in a common table expression. They need no tables or persistent objects.

To run all tests with temporary SQL Server 2022 and PostgreSQL 14 containers, run `pwsh -NoProfile -File ./Expressif.QueryModel.Testing/Test-Databases.ps1` from the repository root with Docker running. The script starts SQL Server Developer Edition with the Microsoft license accepted, binds both engines to loopback ports and stops the containers after the tests.

Unknown fields, implicit conversions and unrelated operators fail before rendering. The translator rejects length because SQL Server LEN ignores trailing spaces. Lowering by function name could change the result.

The package versions can be overridden with QueryModelVersion and QueryProviderVersion to validate local candidates. Production Expressif projects remain independent of DubUrl.
