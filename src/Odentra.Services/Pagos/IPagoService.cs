using Odentra.Services.Pagos.DTOs;

namespace Odentra.Services.Pagos;

public interface IPagoService
{
    /// <summary>
    /// Totales del módulo de pagos: total facturado, total cobrado, saldo pendiente y
    /// cuántos tratamientos siguen con saldo.
    /// </summary>
    Task<PagosResumenDto> GetResumenAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Ficha de un tratamiento con su historial de cuotas. Devuelve <c>null</c> si el
    /// tratamiento no existe.
    /// </summary>
    Task<PagoDetalleDto?> GetDetalleAsync(
        int tratamientoRealizadoId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tratamientos realizados de un paciente con su estado financiero, para las
    /// pestañas de Tratamientos y Pagos de la ficha del paciente.
    /// </summary>
    Task<IReadOnlyList<PagoDetalleDto>> GetByPacienteAsync(
        int pacienteId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tratamientos que pueden generar pagos, filtrando por texto (nombre del paciente o
    /// del tratamiento), por estado de pago y por rango de fechas del tratamiento. Los que
    /// tienen saldo pendiente salen primero.
    /// </summary>
    Task<IReadOnlyList<TratamientoPagoListItemDto>> SearchTratamientosAsync(
        string? searchTerm,
        EstadoFinanciero? estado,
        DateOnly? desde = null,
        DateOnly? hasta = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Últimos pagos registrados en el sistema (por defecto 10), del más reciente al más antiguo.
    /// Si se indica un rango de fechas, solo incluye los pagos registrados dentro de ese rango.
    /// Alimenta la tabla "Historial de pagos".
    /// </summary>
    Task<IReadOnlyList<PagoHistorialDto>> GetHistorialAsync(
        int cantidad = 10,
        DateOnly? desde = null,
        DateOnly? hasta = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Registra un pago nuevo sobre un tratamiento y devuelve el id del pago creado.
    /// Valida que el monto no pase del saldo pendiente.
    /// </summary>
    Task<int> RegistrarAsync(RegistrarPagoDto model, CancellationToken cancellationToken = default);
}
