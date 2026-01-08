using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using HospitalManagement.Domain.Interfaces;
using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories
{
    /// <summary>
    /// Generic repository implementation for CRUD operations.
    /// 
    /// WHY CHANGED: The original repository worked directly with Domain entities against ApplicationDbContext.
    /// Since the database schema differs from Domain entities, we now use the scaffolded HospitalDbContext
    /// with DbModels and AutoMapper to translate between Domain entities and DbModels.
    /// 
    /// WHAT CHANGED:
    /// - Uses HospitalDbContext instead of ApplicationDbContext
    /// - Uses AutoMapper to project DbModels to Domain entities for read operations
    /// - Uses AutoMapper to map Domain entities to DbModels for write operations
    /// - Added TDbModel generic parameter to specify the corresponding DbModel type
    /// 
    /// HOW IT WORKS:
    /// - Read operations: Query DbModels from database, project/map to Domain entities
    /// - Write operations: Map Domain entities to DbModels, persist DbModels to database
    /// </summary>
    /// <typeparam name="TEntity">Domain entity type (used by Application layer)</typeparam>
    /// <typeparam name="TDbModel">Scaffolded DbModel type (used by Infrastructure/Database)</typeparam>
    public class Repository<TEntity, TDbModel> : IRepository<TEntity> 
        where TEntity : class 
        where TDbModel : class
    {
        protected readonly HospitalDbContext _context;
        protected readonly DbSet<TDbModel> _dbSet;
        protected readonly IMapper _mapper;

        public Repository(HospitalDbContext context, IMapper mapper)
        {
            _context = context;
            _dbSet = context.Set<TDbModel>();
            _mapper = mapper;
        }

        /// <inheritdoc/>
        /// <summary>
        /// Gets all entities, projecting from DbModels to Domain entities
        /// </summary>
        public IQueryable<TEntity> GetAll()
        {
            return _dbSet.AsNoTracking().ProjectTo<TEntity>(_mapper.ConfigurationProvider);
        }

        /// <inheritdoc/>
        /// <summary>
        /// Finds entities matching a filter.
        /// Note: The filter is applied on Domain entity properties, 
        /// so we project first then apply the filter in memory.
        /// For performance-critical queries, consider using Dapper or direct DbModel queries.
        /// </summary>
        public IQueryable<TEntity> Find(Expression<Func<TEntity, bool>> filter)
        {
            // Project to Domain entities first, then apply filter
            // This may not be as efficient for large datasets
            return _dbSet.AsNoTracking()
                .ProjectTo<TEntity>(_mapper.ConfigurationProvider)
                .Where(filter);
        }

        /// <inheritdoc/>
        /// <summary>
        /// Gets an entity by its primary key ID.
        /// Fetches DbModel, then maps to Domain entity.
        /// </summary>
        public async Task<TEntity?> GetByIdAsync(object id)
        {
            var dbModel = await _dbSet.FindAsync(id);
            return dbModel != null ? _mapper.Map<TEntity>(dbModel) : null;
        }

        /// <inheritdoc/>
        /// <summary>
        /// Gets first entity matching a filter or null.
        /// </summary>
        public async Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> filter)
        {
            return await _dbSet.AsNoTracking()
                .ProjectTo<TEntity>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync(filter);
        }

        /// <inheritdoc/>
        /// <summary>
        /// Adds a Domain entity by mapping it to DbModel and persisting.
        /// </summary>
        public async Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            var dbModel = _mapper.Map<TDbModel>(entity);
            await _dbSet.AddAsync(dbModel, cancellationToken);
        }

        /// <inheritdoc/>
        /// <summary>
        /// Adds multiple Domain entities by mapping them to DbModels.
        /// </summary>
        public async Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
        {
            var dbModels = entities.Select(e => _mapper.Map<TDbModel>(e));
            await _dbSet.AddRangeAsync(dbModels, cancellationToken);
        }

        /// <inheritdoc/>
        /// <summary>
        /// Updates a Domain entity by mapping to DbModel and marking as modified.
        /// </summary>
        public void Update(TEntity entity)
        {
            var dbModel = _mapper.Map<TDbModel>(entity);
            _dbSet.Attach(dbModel);
            _context.Entry(dbModel).State = EntityState.Modified;
        }

        /// <inheritdoc/>
        /// <summary>
        /// Deletes a Domain entity by mapping to DbModel and removing.
        /// </summary>
        public void Delete(TEntity entity)
        {
            var dbModel = _mapper.Map<TDbModel>(entity);
            if (_context.Entry(dbModel).State == EntityState.Detached)
            {
                _dbSet.Attach(dbModel);
            }
            _dbSet.Remove(dbModel);
        }

        /// <inheritdoc/>
        /// <summary>
        /// Deletes multiple Domain entities.
        /// </summary>
        public void DeleteRange(IEnumerable<TEntity> entities)
        {
            var dbModels = entities.Select(e => _mapper.Map<TDbModel>(e));
            _dbSet.RemoveRange(dbModels);
        }
    }
}
