using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace HospitalManagement.Infrastructure.Services
{
    /// <summary>
    /// Interface for Dapper service for executing raw SQL queries
    /// </summary>
    public interface IDapperService
    {
        /// <summary>
        /// Executes a query and returns an enumerable of results
        /// </summary>
        /// <typeparam name="T">Result type</typeparam>
        /// <param name="sql">SQL query</param>
        /// <param name="parameters">Query parameters</param>
        /// <param name="commandType">Command type</param>
        /// <returns>Enumerable of results</returns>
        Task<IEnumerable<T>> QueryAsync<T>(string sql, object parameters = null, CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes a query and returns the first result or default
        /// </summary>
        /// <typeparam name="T">Result type</typeparam>
        /// <param name="sql">SQL query</param>
        /// <param name="parameters">Query parameters</param>
        /// <param name="commandType">Command type</param>
        /// <returns>First result or default</returns>
        Task<T> QueryFirstOrDefaultAsync<T>(string sql, object parameters = null, CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes a query and returns a single result
        /// </summary>
        /// <typeparam name="T">Result type</typeparam>
        /// <param name="sql">SQL query</param>
        /// <param name="parameters">Query parameters</param>
        /// <param name="commandType">Command type</param>
        /// <returns>Single result</returns>
        Task<T> QuerySingleAsync<T>(string sql, object parameters = null, CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes a command and returns the number of affected rows
        /// </summary>
        /// <param name="sql">SQL command</param>
        /// <param name="parameters">Command parameters</param>
        /// <param name="commandType">Command type</param>
        /// <returns>Number of affected rows</returns>
        Task<int> ExecuteAsync(string sql, object parameters = null, CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes a scalar command and returns a value of type T
        /// </summary>
        /// <typeparam name="T">Result type</typeparam>
        /// <param name="sql">SQL command</param>
        /// <param name="parameters">Command parameters</param>
        /// <param name="commandType">Command type</param>
        /// <returns>Scalar value</returns>
        Task<T> ExecuteScalarAsync<T>(string sql, object parameters = null, CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes a query that returns multiple result sets and maps them to a single return type
        /// </summary>
        /// <typeparam name="T1">First result set type</typeparam>
        /// <typeparam name="T2">Second result set type</typeparam>
        /// <typeparam name="TReturn">Return type</typeparam>
        /// <param name="sql">SQL query</param>
        /// <param name="map">Mapping function</param>
        /// <param name="parameters">Query parameters</param>
        /// <param name="commandType">Command type</param>
        /// <returns>Mapped results</returns>
        Task<IEnumerable<TReturn>> QueryMultipleAsync<T1, T2, TReturn>(
            string sql,
            Func<IEnumerable<T1>, IEnumerable<T2>, IEnumerable<TReturn>> map,
            object parameters = null,
            CommandType commandType = CommandType.Text);

        /// <summary>
        /// Executes a query that returns multiple result sets
        /// </summary>
        /// <typeparam name="T1">First result set type</typeparam>
        /// <typeparam name="T2">Second result set type</typeparam>
        /// <param name="sql">SQL query</param>
        /// <param name="parameters">Query parameters</param>
        /// <param name="commandType">Command type</param>
        /// <returns>Tuple containing the result sets</returns>
        Task<(IEnumerable<T1> Result1, IEnumerable<T2> Result2)> QueryMultipleAsync<T1, T2>(
            string sql,
            object parameters = null,
            CommandType commandType = CommandType.Text);
    }
}