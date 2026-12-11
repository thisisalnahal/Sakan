

namespace Sakan.DAL.Repositories.Abstraction
{
    public interface IExploreRepository
    {
        
        (List<ExploreRow> Rows, int TotalCount) Search(ExploreFilter filter, int skip, int take);

       
        List<ExploreRow> SearchTop(ExploreFilter filter, int take);

        List<ExploreRow> GetFeatured(int count);

        ImageAccessRow? GetImageAccess(int imageId);
    }
} 


