namespace Dumbo.Api.Helpers;

public static class Politicas
{
    /// <summary>Claim que se agrega al token si el usuario debe cambiar su contraseña.</summary>
    public const string ClaimCambioPendiente = "cambio_contrasena_pendiente";

    /// <summary>Política que permite el acceso aunque el cambio de contraseña esté pendiente.</summary>
    public const string PermiteCambioPendiente = "PermiteCambioPendiente";
}
