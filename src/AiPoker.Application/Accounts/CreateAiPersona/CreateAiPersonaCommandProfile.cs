using AutoValidator.Impl;

namespace AiPoker.Application.Accounts.CreateAiPersona;

public sealed class CreateAiPersonaCommandProfile : ClassValidationProfile
{
    public CreateAiPersonaCommandProfile()
    {
        CreateMap<CreateAiPersonaCommand>()
            .ForMember(command => command.PersonaId, (personaId, validator) => validator.IsNotEmpty(personaId, null))
            .ForMember(command => command.Name, (name, validator) => validator.LengthBetween(name, 3, 30, null));
    }
}
