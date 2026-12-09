namespace Sakan.BLL.Service.Abstraction
{
    public interface IMaintenanceTask
    {
        string Name { get; }
        (bool Success, string Message) Run();
    }
}
