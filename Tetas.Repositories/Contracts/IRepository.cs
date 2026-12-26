namespace Tetas.Repositories.Contracts
{
    using Domain.Helpers;
    using System.Linq;
    using System.Threading.Tasks;

    public interface IRepository<TEntity>
        where TEntity : class, IBaseEntity
    {
        IQueryable<TEntity> GetAll();

        Task<TEntity> GetByIdAsync(long id);

        Task<bool> ExistAsync(long id);
        Task<TEntity> AddAsync(TEntity entity);
        Task DeleteAsync(TEntity entity);
        Task UpdateAsync(TEntity entity);
        //IQueryable<TEntity> GetAll();
        //Task<TEntity> GetById(int id);
        //Task Create(TEntity entity);
        //Task Update(int id, TEntity entity);
        //Task Delete(int id);
    }
}
