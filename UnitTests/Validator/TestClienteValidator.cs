using Domain.Models;
using Infrastructure.Services.Validators;
using Utilities.Shared;

namespace UnitTests.Validator;

[TestClass]
public class TestClienteValidator
{
    private readonly ClienteValidator _validator = new();

    private static Cliente ClienteMinimo() => new()
    {
        Codigo = "12345",
        Nombres = "Ana",
        Apellidos = "Lopez",
        Cedula = "0102030405"
    };

    [TestMethod]
    public void SoloDatosObligatorios_NoDebeTenerErrores()
    {
        // Teléfono, correo y dirección son opcionales
        var result = _validator.Validate(ClienteMinimo());

        Assert.IsTrue(result.IsValid);
    }

    [TestMethod]
    public void SinCedula_DebeFallar()
    {
        var cliente = ClienteMinimo();
        cliente.Cedula = "";

        var result = _validator.Validate(cliente);

        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == nameof(Cliente.Cedula)));
    }

    [TestMethod]
    public void TelefonoConFormatoInvalido_DebeFallar()
    {
        var cliente = ClienteMinimo();
        cliente.Telefono = "098";

        var result = _validator.Validate(cliente);

        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.ErrorMessage == Mensajes.MESSAGE_PHONE));
    }

    [TestMethod]
    public void CorreoConFormatoInvalido_DebeFallar()
    {
        var cliente = ClienteMinimo();
        cliente.Correo_Electronico = "correo_invalido";

        var result = _validator.Validate(cliente);

        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.ErrorMessage == Mensajes.MESSAGE_EMAIL));
    }

    [TestMethod]
    public void DireccionDemasiadoLarga_DebeFallar()
    {
        var cliente = ClienteMinimo();
        cliente.Direccion = new string('a', 101);

        var result = _validator.Validate(cliente);

        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(e => e.ErrorMessage == Mensajes.MESSAGE_MAX_LENGTH_DIRECCION));
    }
}
