using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace HospitalManagement.Infrastructure.Services
{
    /// <summary>
    /// Service for executing raw SQL queries using Dapper
    /// </summary>
    public class DapperService : IDapperService
    {
        private readonly string _connectionString;

        public DapperService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<T>> QueryAsync<T>(string sql, object parameters = null, CommandType commandType = CommandType.Text)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);
            connection.Open();
            return await connection.QueryAsync<T>(sql, parameters, commandType: commandType);
        }

        /// <inheritdoc/>
        public async Task<T> QueryFirstOrDefaultAsync<T>(string sql, object parameters = null, CommandType commandType = CommandType.Text)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);
            connection.Open();
            return await connection.QueryFirstOrDefaultAsync<T>(sql, parameters, commandType: commandType);
        }

        /// <inheritdoc/>
        public async Task<T> QuerySingleAsync<T>(string sql, object parameters = null, CommandType commandType = CommandType.Text)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);
            connection.Open();
            return await connection.QuerySingleAsync<T>(sql, parameters, commandType: commandType);
        }

        /// <inheritdoc/>
        public async Task<int> ExecuteAsync(string sql, object parameters = null, CommandType commandType = CommandType.Text)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);
            connection.Open();
            return await connection.ExecuteAsync(sql, parameters, commandType: commandType);
        }

        /// <inheritdoc/>
        public async Task<T> ExecuteScalarAsync<T>(string sql, object parameters = null, CommandType commandType = CommandType.Text)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);
            connection.Open();
            return await connection.ExecuteScalarAsync<T>(sql, parameters, commandType: commandType);
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<TReturn>> QueryMultipleAsync<T1, T2, TReturn>(
            string sql,
            Func<IEnumerable<T1>, IEnumerable<T2>, IEnumerable<TReturn>> map,
            object parameters = null,
            CommandType commandType = CommandType.Text)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            var multi = await connection.QueryMultipleAsync(sql, parameters, commandType: commandType);
            var result1 = await multi.ReadAsync<T1>();
            var result2 = await multi.ReadAsync<T2>();

            return map(result1, result2);
        }

        /// <inheritdoc/>
        public async Task<(IEnumerable<T1> Result1, IEnumerable<T2> Result2)> QueryMultipleAsync<T1, T2>(
            string sql,
            object parameters = null,
            CommandType commandType = CommandType.Text)
        {
            using IDbConnection connection = new SqlConnection(_connectionString);
            connection.Open();

            using var multi = await connection.QueryMultipleAsync(sql, parameters, commandType: commandType);
            var result1 = await multi.ReadAsync<T1>();
            var result2 = await multi.ReadAsync<T2>();

            return (result1, result2);
        }
    }
}