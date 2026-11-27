using System.ComponentModel.DataAnnotations;

namespace BookTracker.Web.Models.Security;

public sealed class RegisterViewModel
{
    [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
    [StringLength(80, MinimumLength = 3)]
    [Display(Name = "Nombre de usuario")]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "Formato de correo inválido.")]
    [StringLength(150)]
    [Display(Name = "Correo electrónico")]
    public string Correo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido paterno es obligatorio.")]
    [StringLength(100)]
    [Display(Name = "Apellido paterno")]
    public string ApellidoPaterno { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Apellido materno")]
    public string? ApellidoMaterno { get; set; }

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Contrasena { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma tu contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Contrasena), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar contraseña")]
    public string ConfirmarContrasena { get; set; } = string.Empty;

    [Display(Name = "Acepto el Aviso de Privacidad Integral (LFPDPPP)")]
    public bool AceptaAvisoPrivacidad { get; set; }

    [Display(Name = "Acepto los Términos de Uso y EULA")]
    public bool AceptaEula { get; set; }

    public string? VersionAvisoVigente { get; set; }
    public string? ContenidoAvisoVigente { get; set; }
}

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "Ingresa tu correo o nombre de usuario.")]
    [Display(Name = "Correo o usuario")]
    public string CorreoOUsuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa tu contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Contrasena { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public sealed class Verify2faViewModel
{
    [Required(ErrorMessage = "Ingresa el código de 6 dígitos o código de respaldo.")]
    [StringLength(32)]
    [Display(Name = "Código TOTP o de respaldo")]
    public string Codigo { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public sealed class Enable2faViewModel
{
    public string SecretBase32 { get; set; } = string.Empty;
    public string OtpAuthUri { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa el código TOTP generado por tu app autenticadora.")]
    [StringLength(12)]
    [Display(Name = "Código de verificación")]
    public string CodigoVerificacion { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }
    public IReadOnlyList<string> BackupCodes { get; set; } = [];
}

public sealed class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Ingresa tu correo electrónico.")]
    [EmailAddress]
    [Display(Name = "Correo electrónico")]
    public string Correo { get; set; } = string.Empty;
}

public sealed class ResetPasswordViewModel
{
    [Required]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa la nueva contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string NuevaContrasena { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(NuevaContrasena), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar nueva contraseña")]
    public string ConfirmarContrasena { get; set; } = string.Empty;
}
