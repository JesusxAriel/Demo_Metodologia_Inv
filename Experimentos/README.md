# Experimento de asignación de turnos

Desde la raíz del repositorio, con PowerShell y el SDK de .NET 10, ejecutar el lote de 50 réplicas por nivel:

```powershell
.\Experimentos\Ejecutar.ps1 -Replicas 50 -SemillaBase 20261027 -Salida .\Experimentos\salida\lote
```

Prueba rápida con dos réplicas por nivel:

```powershell
.\Experimentos\Ejecutar.ps1 -Replicas 2 -SemillaBase 20261027 -Salida .\Experimentos\salida\prueba
```

El ejecutor lee el [JSON versionado](perfil-demostracion-327.json) y escribe seis CSV en el directorio de salida. Se puede indicar otro JSON del mismo esquema con `-Perfil`. Las salidas homónimas se reemplazan. El lote funciona en memoria, sin iniciar la web ni conectarse a MySQL. Los archivos de compilación del lote tienen un directorio propio para que la aplicación web pueda seguir ejecutándose.

## Perfil de referencia

El perfil reproduce las 16 filas de `RegistrosDemanda` del [SQL de demostración](../Database/bdAutoGestionSereci.sql) para el 27 de octubre de 2026, con los cuatro trámites y las franjas que empiezan entre las 08:00 inclusive y las 12:00 exclusive.

| Franja | Certificado | Rectificación | Registro | Legalización | Total |
| --- | ---: | ---: | ---: | ---: | ---: |
| 08:00–09:00 | 35 | 12 | 28 | 10 | 85 |
| 09:00–10:00 | 48 | 18 | 40 | 16 | 122 |
| 10:00–11:00 | 30 | 10 | 22 | 8 | 70 |
| 11:00–12:00 | 20 | 8 | 16 | 6 | 50 |
| Total | 133 | 48 | 106 | 40 | **327** |

El valor **346** figura como cantidad estimada predeterminada en el [formulario web](../Sistema_De_Gestion_Sereci_Cbba/Pages/Simulacion/Index.cshtml.cs). No corresponde a la suma de ningún subconjunto de esas 16 filas, cuyas frecuencias son positivas. El repositorio permite verificar el perfil SQL de 327. Para afirmar que esas mismas frecuencias se usaron en el artículo original, hace falta cotejarlas con su tabla de demanda o el extracto que usaron sus autores.

Se simulan 30, 60 y 90 usuarios por réplica, de 08:00 a 12:00. En la demostración, la ventanilla 04 se configuró como inactiva para ilustrar que el sistema permite activar y desactivar ventanillas según su disponibilidad. Una pausa, un cambio de turno o la falta de personal son ejemplos de uso. En el lote, la 04 permaneció inactiva durante toda la jornada y las ventanillas 01, 02, 03 y 05 permanecieron activas. La matriz exportada incluye las compatibilidades registradas de las cinco ventanillas.

En la [página de puntos de atención](../Sistema_De_Gestion_Sereci_Cbba/Pages/PuntosAtencion/Index.cshtml#L222), «Nueva ventanilla» permite indicar el nombre, elegir el estado inicial y seleccionar opcionalmente los trámites compatibles. El formulario de edición permite actualizar esa selección. El [manejador de guardado](../Sistema_De_Gestion_Sereci_Cbba/Pages/PuntosAtencion/Index.cshtml.cs#L36) valida que los trámites elegidos estén activos y guarda sus relaciones en `TramitePuntoAtencion`.

El motor genera las horas de llegada y los trámites a partir de **dos distribuciones marginales**, una por hora y otra por trámite. El cruce del perfil se exporta para documentar la fuente. Las duraciones de servicio se generan uniformemente entre el 80 % y el 120 % del tiempo nominal de cada trámite.

## Asignación y réplicas

Cada réplica llama una vez al motor. La convencional rota entre ventanillas compatibles. La dinámica elige la menor espera proyectada con las **duraciones generadas para los turnos previamente asignados**, incluido el servicio restante cuando corresponde. En un empate elige la primera compatible en orden de ID. La duración del usuario entrante se aplica después de asignarlo y afecta las decisiones posteriores.

La [regla operativa](../Sistema_De_Gestion_Sereci_Cbba/Services/DynamicAssignmentServicio.cs) suma tiempos nominales de los turnos pendientes, omite el turno en atención y desempata por tamaño de cola e ID. El lote mantiene la regla simulada como base del experimento.

Las dos estrategias de cada par comparten los instantes de llegada, trámites y duraciones de servicio. El generador de semillas parte de `-SemillaBase` y vuelve a sortear si aparece un valor ya usado en el lote, incluso entre niveles. Una ejecución con el mismo perfil, cantidad de réplicas, semilla base y versión de .NET reproduce las salidas. La web conserva la semilla `Id * 7919 + 17` y sus redondeos de presentación.

## CSV

| Archivo | Contenido |
| --- | --- |
| `resultados.csv` | Una fila por estrategia y réplica. Incluye semilla, volumen, esperas media y máxima, P90, minutos extra, dispersión, carga global y conteos de atención. |
| `perfil_demanda.csv` | Frecuencias de referencia por franja y trámite. |
| `espera_por_hora.csv` | Atendidos, suma y media de espera por hora de llegada. La media queda vacía cuando la hora tiene cero atendidos. |
| `carga_por_ventanilla.csv` | Atenciones, minutos asignados y carga porcentual por ventanilla activa. |
| `distribucion_espera.csv` | Conteos por tramo de espera y estrategia. |
| `compatibilidad.csv` | Todas las combinaciones de ventanilla y trámite, con estado de la ventanilla e indicador de compatibilidad. |

Los CSV usan punto decimal y guardan las métricas sin el redondeo de la web. P90 usa el rango `ceil(0,90 × atendidos)` sobre las esperas ordenadas. El tiempo extra mide el intervalo entre el cierre y el último fin de servicio, con mínimo cero. Atendidos incluye servicios que terminan después del cierre. La carga global divide los minutos asignados por la capacidad nominal de toda la jornada. La dispersión es la desviación estándar poblacional de los porcentajes de carga de las ventanillas activas, sin tope de 100 %.
