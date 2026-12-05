using AiPoker.Contracts.Accounts;
using AutoValidator.Impl;

namespace AiPoker.Application.Accounts.RegisterAccount;

public sealed class RegisterAccountCommandProfile : ClassValidationProfile
{
    public RegisterAccountCommandProfile()
    {
        CreateMap<RegisterAccountCommand>()
            .ForMember(command => command.AccountId, (accountId, validator) => validator.IsNotEmpty(accountId, null))
            .ForMember(command => command.Email, (email, validator) => validator.IsEmailAddress(email, null))
            .ForMember(command => command.DisplayName, (name, validator) => validator.LengthBetween(name, 3, 30, null))
            .ForMember(command => command.Password, password => PasswordRules.IsValid(password), PasswordRules.Description);
    }
}
