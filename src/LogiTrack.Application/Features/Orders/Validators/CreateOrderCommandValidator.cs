namespace LogiTrack.Application.Features.Orders.Validators;
using FluentValidation;
using LogiTrack.Application.Features.Orders.Commands;
public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Items).NotEmpty().Must(i => i.Count <= 100);
        RuleForEach(x => x.Items).ChildRules(i => { i.RuleFor(x => x.ProductId).NotEmpty(); i.RuleFor(x => x.Quantity).GreaterThan(0).LessThanOrEqualTo(10000); });
        RuleFor(x => x.Notes).MaximumLength(1000).When(x => x.Notes is not null);
    }
}
