using AiPoker.Contracts.Accounts;
using AutoValidator.Impl;

namespace AiPoker.Application.Accounts.ChangePassword;

public sealed class ChangePasswordCommandProfile : ClassValidationProfile
{
    public ChangePasswordCommandProfile()
    {
        CreateMap<ChangePasswordCommand>()
            .ForMember(command => command.CurrentPassword, (password, validator) => validator.NotNullOrEmpty(password, null))
            .ForMember(command => command.NewPassword, password => PasswordRules.IsValid(password), PasswordRules.Description);
    }
}
