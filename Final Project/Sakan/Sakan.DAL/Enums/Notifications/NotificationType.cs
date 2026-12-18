namespace Sakan.DAL.Enums.Notifications
{
    public enum NotificationType
    {
        General = 0,

        // Bookings
        BookingRequested = 1,
        BookingConfirmed = 2,
        BookingRejected = 3,
        BookingCancelled = 4,
        BookingExpired = 5,
        StayStarted = 6,
        StayCompleted = 7,

        // Money
        PaymentCaptured = 20,
        InstallmentDue = 21,
        InstallmentPaid = 22,
        PaymentFailed = 23,
        RefundIssued = 24,
        PayoutReleased = 25,
        DepositReleased = 26,
        PenaltyIssued = 27,

        // Trust & safety
        DisputeOpened = 40,
        DisputeResolved = 41,
        VerificationApproved = 42,
        VerificationRejected = 43,
        ReviewReceived = 44,

        // Chat
        NewMessage = 60
    }
}
