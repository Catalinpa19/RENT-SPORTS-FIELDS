namespace SportBook.Api.Models;

public enum UserRole
{
    Customer,
    Owner,
    Admin
}

public enum SportType
{
    Football,
    Tennis,
    Basketball,
    Volleyball,
    Padel
}

public enum BookingStatus
{
    Pending,
    Confirmed,
    Cancelled
}