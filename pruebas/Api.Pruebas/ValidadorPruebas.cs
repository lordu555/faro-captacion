using Aplicacion;

namespace Api.Pruebas;

/// <summary>Los mismos casos se prueban en el cliente, en validacion.test.ts.</summary>
public class ValidadorPruebas
{
    [Theory]
    [InlineData("3156789012", true)]
    [InlineData("315 678 9012", true)]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData("315-678-9012", false)]
    [InlineData("+57 315 678 9012", false)]
    [InlineData("6014567890", false)]
    [InlineData("315678901", false)]
    public void Celular(string celular, bool valido) => Assert.Equal(valido, !Errores(celular: celular).ContainsKey("celular"));

    [Theory]
    [InlineData(" Laura.Restrepo@Correo.co ", true)]
    [InlineData("laura", false)]
    [InlineData("laura@correo", false)]
    [InlineData("laura restrepo@correo.co", false)]
    [InlineData("", false)]
    [InlineData("laura@correo.co,", false)]
    [InlineData("laura@correo.co.", false)]
    [InlineData("laura@correo..co", false)]
    [InlineData("laura,@correo.co", false)]
    [InlineData("\u200Blaura@correo.co", false)]
    [InlineData("laura+faro@ventas.mi-correo.com.co", true)]
    public void Correo(string correo, bool valido) => Assert.Equal(valido, !Errores(correo: correo).ContainsKey("correo"));

    [Theory]
    [InlineData(120, true)]
    [InlineData(121, false)]
    public void Correo_maximo_120(int largo, bool valido) =>
        Assert.Equal(valido, !Errores(correo: new string('a', largo - 10) + "@correo.co").ContainsKey("correo"));

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(80, true)]
    [InlineData(81, false)]
    public void Nombre(int largo, bool valido) => Assert.Equal(valido, !Errores(nombre: $" {new string('a', largo)} ").ContainsKey("nombre"));

    private static Dictionary<string, string[]> Errores(
        string nombre = "Laura", string correo = "laura@correo.co", string celular = "") =>
        ValidadorRegistro.Validar(new SolicitudRegistro(nombre, correo, celular, true, "PTD-2026-11"), ["PTD-2026-11"]).Errores;
}
