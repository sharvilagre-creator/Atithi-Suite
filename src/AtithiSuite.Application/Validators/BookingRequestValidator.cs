using AtithiSuite.Application.DTOs.Booking;
using FluentValidation;

namespace AtithiSuite.Application.Validators;

public class BookingRequestValidator : AbstractValidator<CreateBookingRequest>
{
    public BookingRequestValidator()
    {
        RuleFor(x => x.HotelId).NotEmpty();
        RuleFor(x => x.RoomTypeId).NotEmpty();

        RuleFor(x => x.CheckInDate)
            .NotEmpty()
            .GreaterThanOrEqualTo(DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("Check-in date must be today or in the future.");

        RuleFor(x => x.CheckOutDate)
            .NotEmpty()
            .GreaterThan(x => x.CheckInDate)
            .WithMessage("Check-out date must be after check-in date.");

        RuleFor(x => x.Adults)
            .GreaterThan(0).WithMessage("At least 1 adult is required.");
    }
}
