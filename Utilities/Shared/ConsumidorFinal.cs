namespace Utilities.Shared
{
    // Cliente fijo para las ventas en las que el comprador no da sus datos.
    public static class ConsumidorFinal
    {
        public const string Cedula = "9999999999";

        public static bool Es(string? cedula) => cedula == Cedula;
    }
}
