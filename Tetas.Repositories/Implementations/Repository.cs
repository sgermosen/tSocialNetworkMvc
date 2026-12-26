namespace Tetas.Repositories.Implementations
{
    using Contracts;
    using Domain.Helpers;
    using Infraestructure;
    using Microsoft.EntityFrameworkCore;
    using System.Linq;
    using System.Threading.Tasks;

    public class Repository<TEntity> : IRepository<TEntity>
        where TEntity : class, IBaseEntity
    {
        private readonly ApplicationDbContext _context;

        public Repository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<TEntity> AddAsync(TEntity entity)
        {
            //Mapper.Initialize(cfg => cfg.CreateMap<TEntity, TEntity>());
            ////or
            //var config = new MapperConfiguration(cfg => cfg.CreateMap<TEntity, TEntity>());
            //var mapper = config.CreateMapper();
            // or


            _context.Add(entity);
            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task DeleteAsync(TEntity entity)
        {
            entity.Deleted = true;
            //_context.Set<TEntity>().Remove(entity);
            //int result = await _context.SaveChangesAsync();
            //return result > 0;
            _context.Update(entity);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(TEntity entity)
        {
            _context.Update(entity);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> ExistAsync(long id)
        {
            return await _context.Set<TEntity>().AnyAsync(e => e.Id == id);
        }

        public IQueryable<TEntity> GetAll()
        {
            // return this.context.Set<T>().AsNoTracking();
            return _context.Set<TEntity>().AsNoTracking();
        }

        public async Task<TEntity> GetByIdAsync(long id)
        {
            return await _context.Set<TEntity>().FirstOrDefaultAsync(e => e.Id == id);
        }
    }
}
