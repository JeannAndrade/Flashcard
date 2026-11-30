using Test.Suporte.Banco;

namespace Service.Test.Suporte;

[CollectionDefinition(ColecaoPostgreSql.Nome)]
public sealed class ColecaoPostgreSqlDefinition : ICollectionFixture<PostgreSqlFixture>;
