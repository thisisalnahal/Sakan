using Sakan.BLL.ModelVM.Profiles;




namespace Sakan.BLL.Service.Abstraction  
{
    
    public interface IAddressService
    {
        
      
        (bool Success, string Message, ExactAddressVM? Data) GetExactAddress(int propertyId); 
    }
}

