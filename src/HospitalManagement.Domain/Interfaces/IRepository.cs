using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace HospitalManagement.Domain.Interfaces
{
    /// <summary>
    /// Generic repository interface for CRUD operations
    /// </summary>
    /// <typeparam name="T">Entity type</typeparam>
    public interface IRepository<T> where T : class
    {
        /// <summary>
        /// Gets all entities
        /// </summary>
        /// <returns>IQueryable of entities</returns>
        IQueryable<T> GetAll();

        /// <summary>
        /// Gets entities based on filter
        /// </summary>
        /// <param name="filter">Filter expression</param>
        /// <returns>IQueryable of filtered entities</returns>
        IQueryable<T> Find(Expression<Func<T, bool>> filter);

        /// <summary>
        /// Gets a single entity by ID
        /// </summary>
        /// <param name="id">Entity ID</param>
        /// <returns>Entity or null</returns>
        Task<T?> GetByIdAsync(object id);

        /// <summary>
        /// Gets the first entity that matches the filter
        /// </summary>
        /// <param name="filter">Filter expression</param>
        /// <returns>Entity or null</returns>
        Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> filter);

        /// <summary>
        /// Adds a new entity
        /// </summary>
        /// <param name="entity">Entity to add</param>
        Task AddAsync(T entity, CancellationToken cancellationToken = default);

        /// <summary>
        /// Adds multiple new entities
        /// </summary>
        /// <param name="entities">Entities to add</param>
        Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates an existing entity
        /// </summary>
        /// <param name="entity">Entity to update</param>
        void Update(T entity);

        /// <summary>
        /// Removes an entity
        /// </summary>
        /// <param name="entity">Entity to remove</param>
        void Delete(T entity);

        /// <summary>
        /// Removes multiple entities
        /// </summary>
        /// <param name="entities">Entities to remove</param>
        void DeleteRange(IEnumerable<T> entities);
    }
}