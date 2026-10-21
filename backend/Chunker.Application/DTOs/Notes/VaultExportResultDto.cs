namespace Chunker.Application.DTOs.Notes;

/// <summary>
/// Resultado de disparar la exportación de una nota al vault (puente al vault, Fase 1).
/// <c>Resultado</c> toma los valores congelados <c>"Escrito"</c> (se depositó un archivo nuevo o
/// actualizado) o <c>"SinCambios"</c> (el hash coincide con el último envío y no se tocó el vault).
///
/// CONCEPTO: DTO de salida mínimo. POR QUÉ no devuelve el estado de la nota: la UI relee la lista
/// (la nota ya trae su estado de exportación), así que la respuesta del POST solo confirma qué pasó.
/// </summary>
public record VaultExportResultDto(string Resultado);
