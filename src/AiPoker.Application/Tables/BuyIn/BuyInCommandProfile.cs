using AutoValidator.Impl;

namespace AiPoker.Application.Tables.BuyIn;

public sealed class BuyInCommandProfile : ClassValidationProfile
{
    public BuyInCommandProfile()
    {
        CreateMap<BuyInCommand>()
            .ForMember(command => command.TableId, (tableId, validator) => validator.IsNotEmpty(tableId, null))
            .ForMember(command => command.Amount, (amount, validator) => validator.MinValue(amount, 1L, null));
    }
}
