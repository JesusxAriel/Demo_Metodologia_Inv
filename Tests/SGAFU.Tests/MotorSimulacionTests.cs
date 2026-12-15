using System.Text.Json;
using Sistema_De_Gestion_Sereci_Cbba.Models;
using Sistema_De_Gestion_Sereci_Cbba.Services;
using Xunit;

namespace SGAFU.Tests;

public class MotorSimulacionTests
{
    private static readonly EscenarioSimulacion Escenario = new()
    {
        Id = 19,
        CantidadUsuariosEstimados = 60,
        HoraInicio = new TimeOnly(8, 0),
        HoraFin = new TimeOnly(12, 0),
        PuntosActivos = 2
    };

    private static readonly EntradaTramite[] Tramites = [new(1, 10, "Alta"), new(2, 25, "Media")];
    private static readonly EntradaVentanilla[] Ventanillas =
    [
        new(1, "Ventanilla 01", new HashSet<int> { 1, 2 }),
        new(2, "Ventanilla 02", new HashSet<int> { 1 })
    ];
    private static readonly Dictionary<int, double> PesosHora = new() { [8] = 10, [9] = 30, [10] = 20 };
    private static readonly Dictionary<int, double> PesosTramite = new() { [1] = 3, [2] = 2 };

    [Fact]
    public void LaSemillaFijaRepiteEntradasYResultados()
    {
        var primera = Ejecutar(150);
        var repeticion = Ejecutar(150);
        var otraSemilla = Ejecutar(151);

        Assert.Equal(JsonSerializer.Serialize(primera), JsonSerializer.Serialize(repeticion));
        Assert.NotEqual(primera.Convencional.Turnos[0].Llegada, otraSemilla.Convencional.Turnos[0].Llegada);
    }

    [Fact]
    public void CadaEstrategiaProcesaLasMismasLlegadasTramitesYServiciosEnOrden()
    {
        var par = Ejecutar(150);
        var convencional = par.Convencional.Turnos;
        var dinamica = par.Dinamica.Turnos;

        Assert.Equal(Escenario.CantidadUsuariosEstimados, convencional.Count);
        Assert.Equal(convencional.Select(turno => turno.Llegada), dinamica.Select(turno => turno.Llegada));
        Assert.False(convencional.Select(turno => turno.EsperaMinutos)
            .SequenceEqual(dinamica.Select(turno => turno.EsperaMinutos)));
    }

    [Fact]
    public void LaSemillaImplicitaConservaLaFormulaDeLaWeb()
    {
        var implicita = Ejecutar(null);
        var explicita = Ejecutar(Escenario.Id * 7919 + 17);
        var web = MotorSimulacion.Ejecutar(Escenario, Tramites, Ventanillas, PesosHora, PesosTramite);

        Assert.Equal(JsonSerializer.Serialize(explicita), JsonSerializer.Serialize(implicita));
        Assert.Equal(Math.Round(explicita.Convencional.EsperaPromedioMinutos, 1), web.Convencional.EsperaPromedioMinutos);
        Assert.Equal((int)Math.Ceiling(explicita.Dinamica.EsperaP90Minutos), web.Dinamica.EsperaP90Minutos);
    }

    private static ComparativaSimulacionDetallada Ejecutar(int? semilla) =>
        MotorSimulacion.EjecutarDetallado(Escenario, Tramites, Ventanillas, PesosHora, PesosTramite, semilla);
}
