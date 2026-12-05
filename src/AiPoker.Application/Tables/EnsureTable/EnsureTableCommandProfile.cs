using AutoValidator.Impl;

namespace AiPoker.Application.Tables.EnsureTable;

public sealed class EnsureTableCommandProfile : ClassValidationProfile
{
    public EnsureTableCommandProfile()
    {
        CreateMap<EnsureTableCommand>()
            .ForMember(command => command.TableId, (tableId, validator) => validator.IsNotEmpty(tableId, null))
            .ForMember(command => command.GameTypeId, (gameTypeId, validator) => validator.IsNotEmpty(gameTypeId, null))
            .ForMember(command => command.Name, (name, validator) => validator.LengthBetween(name, 3, 50, null))
            .ForMember(command => command.MaximumSeats, (seats, validator) => validator.MinValue(seats, 2, null))
            .ForMember(command => command.MaximumSeats, (seats, validator) => validator.MaxValue(seats, 10, null));
    }
}
