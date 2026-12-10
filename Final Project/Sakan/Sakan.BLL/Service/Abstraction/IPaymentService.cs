namespace Sakan.BLL.Service.Abstraction
{
    // Never opens a transaction and never swallows exceptions: the caller (M3) owns the transaction.
    public interface IPaymentService
    {
        (bool Success, string Message) Authorize(int bookingId, int paymentMethodId);
        (bool Success, string Message) CaptureRental(int bookingId);
        (bool Success, string Message) ReleaseAuthorization(int bookingId);
        // refundPercentage is 0..100 (e.g. 50 = 50%)
        (bool Success, string Message) RefundForCancellation(int bookingId, decimal refundPercentage);
    }
}