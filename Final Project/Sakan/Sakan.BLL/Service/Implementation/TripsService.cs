using Sakan.BLL.ModelVM.Properties;
using Sakan.BLL.ModelVM.Bookings;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Notifications;
using Sakan.DAL.Repositories.Abstraction;


namespace Sakan.BLL.Service.Implementation
{
    internal class TripsService : ITripsService
    {
        private readonly IBookingRepository _bookings;
        private readonly IRefundRuleService _refundRules;
        private readonly BookingStateMachine _stateMachine;
        private readonly IPaymentService _payments;
        private readonly ITransactionManager _transactions;
        private readonly IAddressService _addresses;
        private readonly INotificationService _notifications;
        private readonly ApplicationDbContext _db;

        public TripsService(
IBookingRepository bookings,
IRefundRuleService refundRules,
BookingStateMachine stateMachine,
IPaymentService payments,
ITransactionManager transactions,
IAddressService addresses,
INotificationService notifications,
ApplicationDbContext db)
        {
            _bookings = bookings;
            _refundRules = refundRules;
            _stateMachine = stateMachine;
            _payments = payments;
            _transactions = transactions;
            _addresses = addresses;
            _notifications = notifications;
            _db = db;
        }
        public (bool Success, string Message, List<BookingListItemVM> Data, int TotalCount) GetMyTrips(string guestId, int page, int pageSize)
        {
            if (string.IsNullOrWhiteSpace(guestId))
                return (false, "User not found.", new List<BookingListItemVM>(), 0);

            var result = _bookings.Search(null, guestId, null, null, page, pageSize);
            if (!result.Success)
                return (false, result.Message, new List<BookingListItemVM>(), 0);

            var list = result.Data.Select(b => new BookingListItemVM
            {
                Id = b.Id,
                ListingTitle = b.Listing.Title,
                Status = b.Status,
                CheckIn = b.CheckIn,
                CheckOut = b.CheckOut,
                TotalAmount = b.TotalAmount,
                Currency = b.Currency,
                CreatedAt = b.CreatedAt
            }).ToList();

            return (true, "", list, result.TotalCount);
        }

        public (bool Success, string Message, TripDetailsVM? Data) GetDetails(int bookingId, string guestId)
        {
            var result = _bookings.GetDetails(bookingId);
            if (!result.Success || result.Data == null || result.Data.GuestId != guestId)
                return (false, "Booking not found.", null);

            var b = result.Data;
            var canCancel = IsCancellable(b.Status, b.CheckIn);

            var vm = new TripDetailsVM
            {
                Booking = new BookingDetailsVM
                {
                    Id = b.Id,
                    ListingId = b.ListingId,
                    ListingTitle = b.Listing.Title,
                    GuestId = b.GuestId,
                    Status = b.Status,
                    HasReviewed = b.UserReviews.Any(r => r.ReviewerId == guestId),
                    CheckIn = b.CheckIn,
                    CheckOut = b.CheckOut,
                    NumberOfGuests = b.NumberOfGuests,
                    HostApprovalRequired = b.HostApprovalRequired,
                    Currency = b.Currency,
                    RentalAmount = b.RentalAmount,
                    SecurityDepositAmount = b.SecurityDepositAmount,
                    TotalAmount = b.TotalAmount,
                    CommissionRate = b.CommissionRate,
                    ExpiresAt = b.ExpiresAt,
                    IssueWindowEndsAt = b.IssueWindowEndsAt,
                    DamageWindowEndsAt = b.DamageWindowEndsAt,
                    CreatedAt = b.CreatedAt,
                    ConfirmedAt = b.ConfirmedAt,
                    CancelledAt = b.CancelledAt,
                    Installments = b.Installments.OrderBy(i => i.Number).Select(i => new BookingInstallmentVM
                    {
                        Number = i.Number,
                        Amount = i.Amount,
                        DueAt = i.DueAt,
                        GraceEndsAt = i.GraceEndsAt,
                        PaidAt = i.PaidAt,
                        Status = i.Status.ToString()
                    }).ToList(),
                    History = b.StatusHistory.Select(h => new BookingStatusHistoryVM
                    {
                        OldStatus = h.OldStatus,
                        NewStatus = h.NewStatus,
                        Reason = h.Reason,
                        ChangedAt = h.ChangedAt
                    }).ToList()
                },
                CanCancel = canCancel
            };

            // The cancel dialog is the last thing a guest reads before an irreversible action, so it
            // shows the refund the cancellation itself will apply (the same rule lookup Cancel uses).
            // No policy means no percentage: the view says so instead of showing a misleading 0%.
            if (canCancel)
            {
                var refund = GetRefundPercentage(b.CancellationPolicyId, b.CheckIn);
                if (refund.Success)
                    vm.RefundPercentage = refund.Percentage;
            }

            // Same gate as MessageService.CanSeeExactAddress: the host's street address and map pin
            // are only for a confirmed stay. Before that the guest sees the area only.
            var address = _addresses.GetExactAddress(b.Listing.RentalUnit.PropertyId);
            if (address.Success && address.Data != null)
            {
                vm.ShowExactAddress = CanSeeExactAddress(b.Status);
                vm.Address = vm.ShowExactAddress ? address.Data : AreaOnly(address.Data);
            }

            return (true, "", vm);
        }

        private static bool CanSeeExactAddress(BookingStatus status)
        {
            return status == BookingStatus.Confirmed
                || status == BookingStatus.CheckedIn
                || status == BookingStatus.Completed;
        }

        private static ExactAddressVM AreaOnly(ExactAddressVM address)
        {
            return new ExactAddressVM
            {
                PropertyId = address.PropertyId,
                Country = address.Country,
                City = address.City,
                Governorate = address.Governorate,
                District = address.District
            };
        }

        public (bool Success, string Message) Cancel(int bookingId, string guestId)
        {
            var result = _bookings.GetById(bookingId);
            if (!result.Success || result.Data == null || result.Data.GuestId != guestId)
                return (false, "Booking not found.");

            var booking = result.Data;

            if (!IsCancellable(booking.Status, booking.CheckIn))
                return (false, "This booking can no longer be cancelled.");

            var refund = GetRefundPercentage(booking.CancellationPolicyId, booking.CheckIn);
            if (!refund.Success)
                return (false, refund.Message);

            using var tx = _transactions.Begin();
            try
            {
                var transition = _stateMachine.Transition(bookingId, BookingStatus.Cancelled, guestId, "Cancelled by guest");
                if (!transition.Success)
                {
                    tx.Rollback();
                    return (false, transition.Message);
                }

                var payment = _payments.RefundForCancellation(bookingId, refund.Percentage);
                if (!payment.Success)
                {
                    tx.Rollback();
                    return (false, payment.Message);
                }

                tx.Commit();
                NotifyCancelledByGuest(bookingId, guestId, refund.Percentage);
                return (true, "Your booking was cancelled.");
            }
            catch (Exception ex)
            {
                tx.Rollback();
                return (false, "Could not cancel the booking: " + ex.Message);
            }
        }

        private void NotifyCancelledByGuest(int bookingId, string guestId, decimal refundPercentage)
        {
            try
            {
                var refundText = refundPercentage > 0
                    ? $"A {refundPercentage:0.##}% refund applies under the cancellation policy."
                    : "No refund applies under the cancellation policy.";

                _notifications.Notify(guestId, NotificationType.BookingCancelled,
                    "Booking cancelled",
                    $"You cancelled booking #{bookingId}. {refundText}",
                    $"/Trips/Details/{bookingId}").GetAwaiter().GetResult();

                var parties = BookingParties.FindAsync(_db, bookingId).GetAwaiter().GetResult();
                if (parties == null)
                    return;

                _notifications.Notify(parties.HostId, NotificationType.BookingCancelled,
                    "A guest cancelled",
                    $"Booking #{bookingId} for \"{parties.ListingTitle}\" was cancelled by the guest. The dates are open again.",
                    $"/HostBookings/Details/{bookingId}").GetAwaiter().GetResult();
            }
            catch (Exception)
            {
                // Notifications are best effort.
            }
        }

        private static bool IsCancellable(BookingStatus status, DateTime checkInUtc)
        {
            return status == BookingStatus.Confirmed && checkInUtc > DateTime.UtcNow;
        }

        private (bool Success, string Message, decimal Percentage) GetRefundPercentage(int policyId, DateTime checkInUtc)
        {
            var hours = (checkInUtc - DateTime.UtcNow).TotalHours;
            return _refundRules.GetRefundPercentage(policyId, hours);
        }
    }
}