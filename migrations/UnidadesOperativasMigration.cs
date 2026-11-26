using MigradorSqlServerOracle.Models.Oracle;
using Serilog;

using MigradorSqlServerOracle.Database.SqlServer;

using OracleDb =
    MigradorSqlServerOracle.Database.Oracle.OracleDatabase;

using Oracle.ManagedDataAccess.Client;

namespace MigradorSqlServerOracle.Migrations;

public class UnidadesOperativasMigration
{
    /*
    private readonly OracleDb _oracleDatabase;

    public UnidadesOperativasMigration(
        OracleDb oracleDatabase)
    {
        _oracleDatabase = oracleDatabase;
    }
    */

    private readonly SqlServerDatabase _sqlServerDatabase;
    private readonly OracleDb _oracleOrigen;
    private readonly OracleDb _oracleDestino;

    public UnidadesOperativasMigration(
        SqlServerDatabase sqlServerDatabase,
        OracleDb oracleOrigen,
        OracleDb oracleDestino)
    {
        _sqlServerDatabase = sqlServerDatabase;
        _oracleOrigen = oracleOrigen;
        _oracleDestino = oracleDestino;
    }

    public async Task EjecutarAsync()
    {
        Log.Information(
            "Iniciando migración MANTENIMIENTO.M_CENTROCOSTO -> UNIDADESOPERATIVAS.");

        var UnidadesOperativasOrigen =
            await LeerOracleOrigenAsync();

        Log.Information(
            "Se leyeron {Cantidad} registros desde MANTENIMIENTO.M_CENTROCOSTO.",
            UnidadesOperativasOrigen.Count);

        await InsertarOracleAsync(UnidadesOperativasOrigen);

        Log.Information(
            "Migración MANTENIMIENTO.M_CENTROCOSTO -> UNIDADESOPERATIVAS finalizada correctamente.");
    }

    private async Task<List<UnidadesOperativasOracle>> LeerOracleOrigenAsync()
    {
        var resultado =
            new List<UnidadesOperativasOracle>();

        /*
        await using var connection =
            _oracleDatabase.CrearConexion();
        **/
        await using var connection =
            _oracleOrigen.CrearConexion();

        await connection.OpenAsync();

        const string sql = """
            SELECT 
                CODIGO_AM, 
                DESC_UOP
            FROM GESTION.UNIDADOPERATIVA
            WHERE ID_UOP <= 51
        """;

        await using var command =
            new OracleCommand(sql, connection);

        command.BindByName = true;

        await using var reader =
            await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var UnidadesOperativas =
                new UnidadesOperativasOracle
                {
                    CODIGO_AM =
                        reader["CODIGO_AM"] == DBNull.Value
                            ? string.Empty
                            : reader["CODIGO_AM"]
                                .ToString()!
                                .Trim(),

                    DESC_UOP =
                        reader["DESC_UOP"] == DBNull.Value
                            ? string.Empty
                            : reader["DESC_UOP"]
                                .ToString()!
                                .Trim()                                                                
                };

            resultado.Add(UnidadesOperativas);
        }

        return resultado;
    }

    private async Task InsertarOracleAsync(
        List<UnidadesOperativasOracle> UnidadesOperativas)
    {
        await using var connection =
            _oracleDestino.CrearConexion();

        /*
        await using var connection =
            _oracleDatabase.CrearConexion();
        */
        await connection.OpenAsync();

        using var transaction =
            connection.BeginTransaction();

        try
        {
            const string sql = """
                INSERT INTO UNIDADESOPERATIVAS
                (
                    UNIDADESOPERATIVASDESCRIP,
                    UNIDADESOPERATIVASCODIGO,
                    UNIDADESOPERATIVASFCHALTA,
                    UNIDADESOPERATIVASFCHBAJA,
                    UNIDADESOPERATIVASUSUALTA,
                    UNIDADESOPERATIVASUSUBAJA
                )
                VALUES
                (
                    :DESC_UOP,
                    :CODIGO_AM,
                    SYSDATE,
                    NULL,
                    'fc7cc0b4-6bdc-4cd9-ac20-b34a78d1491a',
                    NULL
                )
            """;

            foreach (var unidadoperativa in UnidadesOperativas)
            {
                await using var command =
                    new OracleCommand(
                        sql,
                        connection);

                command.Transaction =
                    transaction;

                command.BindByName = true;

                command.Parameters.Add(
                    "DESC_UOP",
                    OracleDbType.NVarchar2
                ).Value =
                    string.IsNullOrWhiteSpace(
                        unidadoperativa.DESC_UOP)
                        ? DBNull.Value
                        : unidadoperativa.DESC_UOP;

                command.Parameters.Add(
                    "CODIGO_AM",
                    OracleDbType.NVarchar2
                ).Value =
                    string.IsNullOrWhiteSpace(
                        unidadoperativa.CODIGO_AM)
                        ? DBNull.Value
                        : unidadoperativa.CODIGO_AM;

                await command.ExecuteNonQueryAsync();

                Log.Information(
                    "Unidad Operativa {DESC_UOP} - {Descripcion} insertada.",
                    unidadoperativa.DESC_UOP,
                    unidadoperativa.CODIGO_AM);
            }

            transaction.Commit();

            Log.Information(
                "{Cantidad} registros insertados en UNIDADESOPERATIVAS.",
                UnidadesOperativas.Count);
        }
        catch
        {
            transaction.Rollback();

            Log.Error(
                "Se realizó ROLLBACK de UNIDADESOPERATIVAS.");
            throw;
        }
    }
}