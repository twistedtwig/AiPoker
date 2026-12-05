using AutoValidator.Impl;

namespace AiPoker.Application.Tables.TakeSeat;

public sealed class TakeSeatCommandProfile : ClassValidationProfile
{
    public TakeSeatCommandProfile()
    {
        CreateMap<TakeSeatCommand>()
            .ForMember(command => command.TableId, (tableId, validator) => validator.IsNotEmpty(tableId, null))
            .ForMember(command => command.SeatNumber, (seatNumber, validator) => validator.MinValue(seatNumber, 1, null));
    }
}
