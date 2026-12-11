using Domain.Models;
using Infrastructure.Services.Validators;
using Utilities.Shared;

namespace UnitTests.Validator;

[TestClass]
public class TestProductoValidator
{
    private readonly ProductoValidator _validator = new();

    private static Producto ProductoCon(string? pais) => new()
    {
        Codigo = "P001",
        Nombre_Producto = "Cafe Supremo",
        Id_Categoria = 1,
        Pais_Origen = pais
    };

    // Nombres reales que devuelve la API de países
    [DataTestMethod]
    [DataRow("Ecuador")]
    [DataRow("Guinea-Bisáu")]
    [DataRow("Curaçao")]
    [DataRow("Congo (Rep. Dem.)")]
    [DataRow("Bonaire, Sint Eustatius and Saba")]
    [DataRow("Islas Georgias del Sur y Sandwich del Sur")]
    public void PaisDeLaApi_DebeSerValido(string pais)
    {
        var result = _validator.Validate(ProductoCon(pais));

        Assert.IsTrue(result.IsValid, string.Join(", ", result.Errors.Select(e => e.ErrorMessage)));
    }

    [DataTestMethod]
    [DataRow("")]
    [DataRow(null)]
    public void PaisVacio_DebeSerInvalido(string? pais)
    {
        var result = _validator.Validate(ProductoCon(pais));

        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == nameof(Producto.Pais_Origen) && e.ErrorMessage == Mensajes.MESSAGE_EMPTY));
    }

    [TestMethod]
    public void PaisConCaracteresNoValidos_DebeSerInvalido()
    {
        var result = _validator.Validate(ProductoCon("Ecuador<script>"));

        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == nameof(Producto.Pais_Origen) && e.ErrorMessage == Mensajes.MESSAGE_PAIS));
    }

    [TestMethod]
    public void PaisDeMasDe70Caracteres_DebeSerInvalido()
    {
        var result = _validator.Validate(ProductoCon(new string('a', 71)));

        Assert.IsTrue(result.Errors.Any(e => e.PropertyName == nameof(Producto.Pais_Origen) && e.ErrorMessage == Mensajes.MESSAGE_MAX_LENGTH));
    }
}
