using System.Globalization;
using System.Text.Json;
using Sistema_De_Gestion_Sereci_Cbba.Models;
using Sistema_De_Gestion_Sereci_Cbba.Services;

if (args.Length != 4 ||
    !int.TryParse(args[2], out var replicas) || replicas is < 1 or > 1_000_000 ||
    !int.TryParse(args[3], out var semillaBase) || semillaBase < 0)
{
    Console.Error.WriteLine("Uso: SGAFU.Experimento <perfil.json> <directorio> <réplicas> <semilla base>");
    return 1;
}

var perfil = JsonSerializer.Deserialize<PerfilExperimento>(File.ReadAllText(args[0]),
    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
    ?? throw new InvalidDataException("El perfil está vacío.");
if (perfil.Version != 1 || perfil.HoraInicio >= perfil.HoraFin ||
    perfil.Ventanillas.Count(punto => punto.Estado == "Activa") != 4 ||
    perfil.Demanda.Sum(fila => fila.Usuarios) != perfil.TotalReferencia)
{
    throw new InvalidDataException("Versión, jornada, cantidad de ventanillas activas o total de referencia inválidos.");
}

var tramites = perfil.Tramites.OrderBy(item => item.Id)
    .Select(item => new EntradaTramite(item.Id, item.Minutos, item.NivelDemanda)).ToArray();
var ventanillas = perfil.Ventanillas.Where(item => item.Estado == "Activa").OrderBy(item => item.Id)
    .Select(item => new EntradaVentanilla(item.Id, item.Nombre, item.TramitesCompatibles.ToHashSet())).ToArray();
var porHora = perfil.Demanda.GroupBy(item => item.Hora)
    .ToDictionary(grupo => grupo.Key, grupo => grupo.Sum(item => (double)item.Usuarios));
var porTramite = perfil.Demanda.GroupBy(item => item.TramiteId)
    .ToDictionary(grupo => grupo.Key, grupo => grupo.Sum(item => (double)item.Usuarios));

var salida = Directory.CreateDirectory(args[1]).FullName;
using var principal = AbrirCsv("resultados.csv",
    "perfil,nivel_demanda,usuarios,replica,semilla,estrategia,espera_promedio_min,espera_maxima_min,p90_min,extra_cierre_min,dispersion_carga_pp,carga_global_pct,atendidos,sin_ventanilla_compatible");
using var horas = AbrirCsv("espera_por_hora.csv",
    "nivel_demanda,usuarios,replica,semilla,estrategia,hora_llegada,atendidos,suma_espera_min,espera_promedio_min");
using var carga = AbrirCsv("carga_por_ventanilla.csv",
    "nivel_demanda,usuarios,replica,semilla,estrategia,ventanilla_id,ventanilla,atenciones,minutos_ocupada,carga_pct");
using var tramos = AbrirCsv("distribucion_espera.csv",
    "nivel_demanda,usuarios,replica,semilla,estrategia,tramo,atendidos");
using var matriz = AbrirCsv("compatibilidad.csv", "ventanilla_id,ventanilla,estado,tramite_id,tramite,compatible");
using var demanda = AbrirCsv("perfil_demanda.csv", "perfil,fecha,hora,tramite_id,tramite,usuarios");

foreach (var punto in perfil.Ventanillas.OrderBy(item => item.Id))
{
    foreach (var tramite in perfil.Tramites.OrderBy(item => item.Id))
    {
        Escribir(matriz, punto.Id, punto.Nombre, punto.Estado, tramite.Id, tramite.Nombre,
            punto.TramitesCompatibles.Contains(tramite.Id) ? 1 : 0);
    }
}

var nombresTramites = perfil.Tramites.ToDictionary(item => item.Id, item => item.Nombre);
foreach (var fila in perfil.Demanda.OrderBy(item => item.Hora).ThenBy(item => item.TramiteId))
{
    Escribir(demanda, perfil.Nombre, perfil.FechaReferencia.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        FormatoHora(fila.Hora), fila.TramiteId, nombresTramites[fila.TramiteId], fila.Usuarios);
}

var generadorSemillas = new Random(semillaBase);
var semillasUsadas = new HashSet<int>();
string[] etiquetasTramos = ["<=5", "(5,15]", "(15,30]", ">30"];
foreach (var (nivel, usuarios) in new[] { ("baja", 30), ("media", 60), ("alta", 90) })
{
    var escenario = new EscenarioSimulacion
    {
        Nombre = nivel,
        CantidadUsuariosEstimados = usuarios,
        PuntosActivos = ventanillas.Length,
        HoraInicio = perfil.HoraInicio,
        HoraFin = perfil.HoraFin
    };

    for (var replica = 1; replica <= replicas; replica++)
    {
        int semilla;
        do
        {
            semilla = generadorSemillas.Next();
        } while (!semillasUsadas.Add(semilla));

        var par = MotorSimulacion.EjecutarDetallado(
            escenario, tramites, ventanillas, porHora, porTramite, semilla);
        foreach (var metodo in new[] { par.Convencional, par.Dinamica })
        {
            Escribir(principal, perfil.Nombre, nivel, usuarios, replica, semilla, metodo.Metodo,
                metodo.EsperaPromedioMinutos, metodo.EsperaMaximaMinutos, metodo.EsperaP90Minutos,
                metodo.MinutosExtraTrasCierre, metodo.DispersionCarga, metodo.CargaGlobalPorcentaje,
                metodo.Atendidos, metodo.SinVentanillaCompatible);

            var resumenPorHora = metodo.PorHora.ToDictionary(item => item.Hora);
            for (var hora = perfil.HoraInicio.Hour; new TimeOnly(hora, 0) < perfil.HoraFin; hora++)
            {
                resumenPorHora.TryGetValue(hora, out var resumen);
                Escribir(horas, nivel, usuarios, replica, semilla, metodo.Metodo, FormatoHora(hora),
                    resumen?.Atendidos ?? 0, resumen?.SumaEsperaMinutos ?? 0,
                    resumen is null ? null : resumen.SumaEsperaMinutos / resumen.Atendidos);
            }

            foreach (var punto in metodo.Ventanillas)
            {
                Escribir(carga, nivel, usuarios, replica, semilla, metodo.Metodo, punto.Id, punto.Nombre,
                    punto.Atenciones, punto.MinutosOcupada, punto.OcupacionPorcentaje);
            }

            for (var tramo = 0; tramo < etiquetasTramos.Length; tramo++)
            {
                Escribir(tramos, nivel, usuarios, replica, semilla, metodo.Metodo,
                    etiquetasTramos[tramo], metodo.DistribucionEspera[tramo]);
            }
        }
    }
}

Console.WriteLine($"{replicas * 3} pares, perfil {perfil.Nombre} ({perfil.TotalReferencia} usuarios de referencia).");
Console.WriteLine(salida);
return 0;

StreamWriter AbrirCsv(string nombre, string encabezado)
{
    var archivo = new StreamWriter(Path.Combine(salida, nombre));
    archivo.WriteLine(encabezado);
    return archivo;
}

static string FormatoHora(int hora) => new TimeOnly(hora, 0).ToString("HH:mm", CultureInfo.InvariantCulture);

static void Escribir(StreamWriter archivo, params object?[] valores)
{
    var celdas = valores.Select(valor => valor is string texto
        ? "\"" + texto.Replace("\"", "\"\"") + "\""
        : Convert.ToString(valor, CultureInfo.InvariantCulture));
    archivo.WriteLine(string.Join(",", celdas));
}

internal sealed record PerfilExperimento(
    int Version, string Nombre, DateOnly FechaReferencia, int TotalReferencia, TimeOnly HoraInicio, TimeOnly HoraFin,
    TramitePerfil[] Tramites, VentanillaPerfil[] Ventanillas, DemandaPerfil[] Demanda);

internal sealed record TramitePerfil(int Id, string Nombre, int Minutos, string NivelDemanda);
internal sealed record VentanillaPerfil(int Id, string Nombre, string Estado, int[] TramitesCompatibles);
internal sealed record DemandaPerfil(int Hora, int TramiteId, int Usuarios);
