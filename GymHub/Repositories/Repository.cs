using GymHub.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Linq.Expressions;

namespace GymHub.Repositories
{
    public class Repository<T> : IRepository<T> where T : class
    {
        private readonly ApplicationDbContext _context;
        private readonly DbSet<T> _dbSet;

        public Repository(ApplicationDbContext context)
        {
            _context = context;
            _dbSet = _context.Set<T>();
        }

        public async Task<EntityEntry<T>> AddAsync(T entity)
        {
            return await _dbSet.AddAsync(entity);
        }

        public async Task<IEnumerable<T>> GetListAsync(
        Expression<Func<T, bool>>? filter = null,
        Expression<Func<T, object>>[]? includes = null,
        bool isTracked = true
        )
        {
            var entities = Query(filter, includes, isTracked);
            return await entities.ToListAsync();
        }

        public async Task<T?> GetOneAsync(
        Expression<Func<T, bool>>? filter = null,
        Expression<Func<T, object>>[]? includes = null,
        bool isTracked = true
        )
        {
            var entities = Query(filter, includes, isTracked);
            return await entities.FirstOrDefaultAsync();
        }

        public IQueryable<T> Query(
        Expression<Func<T, bool>>? filter = null,
        Expression<Func<T, object>>[]? includes = null,
        bool isTracked = true
        )
        {
            var entities = _dbSet.AsQueryable();

            if (filter != null)
            {
                entities = entities.Where(filter);
            }

            if (includes != null)
            {
                foreach (var include in includes)
                {
                    entities = entities.Include(include);
                }
            }
            if (!isTracked)
            {
                entities = entities.AsNoTracking();
            }
            return entities;
        }

        public void Update(T entity)
        {
            _dbSet.Update(entity);
        }

        public void Remove(T entity)
        {
            _dbSet.Remove(entity);
        }

        public void RemoveRange(IEnumerable<T> entities)
        {
            _dbSet.RemoveRange(entities);
        }

        public async Task<int> CommitAsync()
        {
                return await _context.SaveChangesAsync();
        }

        // إضافة قائمة عناصر مرة واحدة في قاعدة البيانات (مثل: صور الجيم، مقاسات المنتج، أو عناصر الطلب)
        public async Task AddRangeAsync(IEnumerable<T> entities)
        {
            await _dbSet.AddRangeAsync(entities);
        }

        // فحص سريع (true/false) لوجود عنصر يطابق شرط معين بدون سحب بيانات الصف من قاعدة البيانات
        public async Task<bool> AnyAsync(Expression<Func<T, bool>> filter)
        {
            return await _dbSet.AnyAsync(filter);
        }
        // حساب عدد الصفوف في الجدول (أو عدد الصفوف المطابقة لشرط معين) مباشرة من SQL لإحصائيات الداشبورد
        public async Task<int> CountAsync(Expression<Func<T, bool>>? filter = null)
        {
            if (filter != null)
                return await _dbSet.CountAsync(filter);

            return await _dbSet.CountAsync();
        }

    }
}
