using Microsoft.EntityFrameworkCore.Storage;
using Sakan.DAL.DataBase;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    internal class TransactionManager : ITransactionManager
    {
        private readonly ApplicationDbContext _db;

        public TransactionManager(ApplicationDbContext db)
        {
            _db = db;
        }

        public IDbTransactionHandle Begin()
        {
            var transaction = _db.Database.BeginTransaction();
            return new DbTransactionHandle(transaction);
        }
    }

    internal sealed class DbTransactionHandle : IDbTransactionHandle
    {
        private readonly IDbContextTransaction _transaction;
        private bool _completed;

        public DbTransactionHandle(IDbContextTransaction transaction)
        {
            _transaction = transaction;
        }

        public void Commit()
        {
            if (_completed)
                throw new InvalidOperationException("The transaction has already been completed.");

            _transaction.Commit();
            _completed = true;
        }

        public void Rollback()
        {
            if (_completed)
                return;

            _transaction.Rollback();
            _completed = true;
        }

        public void Dispose()
        {
            if (!_completed)
            {
                try
                {
                    _transaction.Rollback();
                }
                finally
                {
                    _completed = true;
                }
            }

            _transaction.Dispose();
        }
    }
}
