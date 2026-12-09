namespace Sakan.DAL.Repositories.Abstraction
{
    public interface ITransactionManager
    {
        IDbTransactionHandle Begin();
    }

    public interface IDbTransactionHandle : IDisposable
    {
        void Commit();
        void Rollback();
    }
}
