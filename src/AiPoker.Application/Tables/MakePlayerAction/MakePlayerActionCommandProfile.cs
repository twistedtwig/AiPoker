using AutoValidator.Impl;

namespace AiPoker.Application.Tables.MakePlayerAction;

public sealed class MakePlayerActionCommandProfile : ClassValidationProfile
{
    public MakePlayerActionCommandProfile()
    {
        CreateMap<MakePlayerActionCommand>()
            .ForMember(command => command.TableId, (tableId, validator) => validator.IsNotEmpty(tableId, null))
            .ForMember(command => command.Amount, (amount, validator) => validator.MinValue(amount, 0L, null));
    }
}
