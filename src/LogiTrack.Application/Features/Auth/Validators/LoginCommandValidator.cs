namespace LogiTrack.Application.Features.Auth.Validators;
using FluentValidation;
using LogiTrack.Application.Features.Auth.Commands;
public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
    }
}
