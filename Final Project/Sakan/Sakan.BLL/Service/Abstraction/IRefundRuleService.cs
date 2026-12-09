using static System.Net.Mime.MediaTypeNames;
using Sakan.BLL.ModelVM.Profiles;
namespace Sakan.BLL.Service.Abstraction
{ } 

public interface IRefundRuleService 
{
    (bool Success, string Message, decimal RefundPercentage)
        GetRefundPercentage(int cancellationId, double hoursBeforeCheckIn); 
} 



