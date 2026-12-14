using Domain.Models;
using FluentValidation;
using Utilities.Shared;

namespace Infrastructure.Services.Validators
{
    public class ClienteValidator : AbstractValidator<Cliente>
    {
        public ClienteValidator()
        {
            // Obligatorios: los datos que identifican al comprador en la factura
            RuleFor(c => c.Codigo).NotEmpty().WithMessage(Mensajes.MESSAGE_EMPTY).When(c => c.Id_Cliente == 0);
            RuleFor(c => c.Nombres).NotEmpty().WithMessage(Mensajes.MESSAGE_EMPTY).Matches("^[a-zA-ZáéíóúÁÉÍÓÚñÑ ]+$").WithMessage(Mensajes.MESSAGE_ONLY_LETTERS);
            RuleFor(c => c.Apellidos).NotEmpty().WithMessage(Mensajes.MESSAGE_EMPTY).Matches("^[a-zA-ZáéíóúÁÉÍÓÚñÑ ]+$").WithMessage(Mensajes.MESSAGE_ONLY_LETTERS);
            RuleFor(c => c.Cedula).NotEmpty().WithMessage(Mensajes.MESSAGE_EMPTY).Matches(@"^\d{10}$").WithMessage(Mensajes.MESSAGE_CEDULA);
            RuleFor(c => c.Nombres).MinimumLength(3).WithMessage(Mensajes.MESSAGE_MIN_LENGTH);
            RuleFor(c => c.Apellidos).MinimumLength(3).WithMessage(Mensajes.MESSAGE_MIN_LENGTH);

            // Opcionales: si vienen, se valida el formato
            RuleFor(c => c.Correo_Electronico).EmailAddress().WithMessage(Mensajes.MESSAGE_EMAIL)
                .When(c => !string.IsNullOrWhiteSpace(c.Correo_Electronico));
            RuleFor(c => c.Telefono).Matches(@"^\d{10}$").WithMessage(Mensajes.MESSAGE_PHONE)
                .When(c => !string.IsNullOrWhiteSpace(c.Telefono));
            RuleFor(c => c.Direccion).MaximumLength(100).WithMessage(Mensajes.MESSAGE_MAX_LENGTH_DIRECCION)
                .When(c => !string.IsNullOrWhiteSpace(c.Direccion));
        }
    }
}
