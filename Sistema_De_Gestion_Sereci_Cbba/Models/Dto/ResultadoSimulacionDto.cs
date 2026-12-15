namespace Sistema_De_Gestion_Sereci_Cbba.Models;

public sealed record MetricaVentanilla(
    string Nombre,
    int Atenciones,
    int MinutosOcupada,
    int OcupacionPorcentaje);

public sealed record MetricaHora(string Etiqueta, double EsperaPromedioMinutos);

public sealed record ResultadoMetodo(
    string Metodo,
    int Atendidos,
    int SinVentanillaCompatible,
    double EsperaPromedioMinutos,
    int EsperaMaximaMinutos,
    int EsperaP90Minutos,
    int MinutosExtraTrasCierre,
    double DispersionCarga,
    IReadOnlyList<int> DistribucionEspera,
    IReadOnlyList<MetricaVentanilla> Ventanillas,
    IReadOnlyList<MetricaHora> PorHora);

public sealed record ComparativaSimulacion(
    ResultadoMetodo Convencional,
    ResultadoMetodo Dinamica);

public readonly record struct LlegadaSimulada(double Minuto, int TramiteId, double Servicio, int Hora);

public readonly record struct TurnoEvaluado(LlegadaSimulada Llegada, double? EsperaMinutos);

public sealed record MetricaHoraDetallada(int Hora, int Atendidos, double SumaEsperaMinutos);

public sealed record MetricaVentanillaDetallada(
    int Id, string Nombre, int Atenciones, double MinutosOcupada, double OcupacionPorcentaje);

public sealed record ResultadoMetodoDetallado(
    string Metodo,
    int Atendidos,
    int SinVentanillaCompatible,
    double EsperaPromedioMinutos,
    double EsperaMaximaMinutos,
    double EsperaP90Minutos,
    double MinutosExtraTrasCierre,
    double DispersionCarga,
    double CargaGlobalPorcentaje,
    IReadOnlyList<int> DistribucionEspera,
    IReadOnlyList<MetricaVentanillaDetallada> Ventanillas,
    IReadOnlyList<MetricaHoraDetallada> PorHora,
    IReadOnlyList<TurnoEvaluado> Turnos);

public sealed record ComparativaSimulacionDetallada(
    ResultadoMetodoDetallado Convencional,
    ResultadoMetodoDetallado Dinamica);
