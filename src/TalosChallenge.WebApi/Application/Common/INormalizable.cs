namespace TalosChallenge.WebApi.Application.Common;

/// <summary>
/// Contrato para comandos/queries que normalizan sus campos antes de ser validados y procesados.
/// </summary>
public interface INormalizable<out T>
{
    T Normalize();
}
