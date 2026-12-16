namespace Sakan.DAL.Enums.Property;

// NEW: admin approval state of a property
public enum PropertyApprovalStatus
{
    Pending,   // just created by the host, waiting for the admin
    Approved,  // visible in Explore (if its listing is published)
    Rejected   // refused by the admin
}