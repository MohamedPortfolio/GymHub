using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Linq.Expressions;

namespace GymHub.Repositories
{
    public interface IRepository<T> where T : class
    {
        Task<EntityEntry<T>> AddAsync(T entity);

        Task<IEnumerable<T>> GetListAsync(
       Expression<Func<T, bool>>? filter = null,
       Expression<Func<T, object>>[]? includes = null,
       bool isTracked = true
       );

        Task<T?> GetOneAsync(
       Expression<Func<T, bool>>? filter = null,
       Expression<Func<T, object>>[]? includes = null,
       bool isTracked = true
       );

        IQueryable<T> Query(
       Expression<Func<T, bool>>? filter = null,
       Expression<Func<T, object>>[]? includes = null,
       bool isTracked = true
       );

        void Update(T entity);

        void Remove(T entity);

        void RemoveRange(IEnumerable<T> entities);

        Task<int> CommitAsync();

        // إضافة قائمة عناصر مرة واحدة في قاعدة البيانات (مثل: صور الجيم، مقاسات المنتج، أو عناصر الطلب)
        Task AddRangeAsync(IEnumerable<T> entities);

        // فحص سريع (true/false) لوجود عنصر يطابق شرط معين بدون سحب بيانات الصف من قاعدة البيانات
        Task<bool> AnyAsync(Expression<Func<T, bool>> filter);

        // حساب عدد الصفوف في الجدول (أو عدد الصفوف المطابقة لشرط معين) مباشرة من SQL لإحصائيات الداشبورد
        Task<int> CountAsync(Expression<Func<T, bool>>? filter = null);

    }
}
