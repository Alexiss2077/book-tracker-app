namespace BookTracker.Web.Models;

// Valores por omisión de las columnas con DEFAULT en el DDL (FBD/scripts/*/01_ddl_*.sql).
// Se asignan al crear el objeto para que:
//  - los formularios de "Crear" del panel los muestren ya llenos;
//  - EF Core guarde exactamente lo que se eligió. Con un DEFAULT de la BD, EF Core no distingue entre
//    "no asignado" y false/0, y guardaba el valor por omisión aunque el usuario hubiera elegido false
//    (por ejemplo, una nota marcada como pública se guardaba como privada).
// BookTrackerContext.Partial.cs marca estas columnas como ValueGeneratedNever.

public partial class Adquisicion
{
    public Adquisicion()
    {
        Moneda = "MXN";
    }
}

public partial class CicloLectura
{
    public CicloLectura()
    {
        NumeroLectura = 1;
    }
}

public partial class ClubLectura
{
    public ClubLectura()
    {
        Privacidad = "PUBLICO";
    }
}

public partial class CredencialUsuario
{
    public CredencialUsuario()
    {
        CostoHash = 12;
        AlgoritmoHash = "argon2id";
    }
}

public partial class EstanteEjemplar
{
    public EstanteEjemplar()
    {
        OrdenEstante = 1;
    }
}

public partial class Etiqueta
{
    public Etiqueta()
    {
        ColorHex = "#3B82F6";
    }
}

public partial class HabitoLectura
{
    public HabitoLectura()
    {
        ActivoHabito = true;
    }
}

public partial class HistorialCredencial
{
    public HistorialCredencial()
    {
        AlgoritmoHash = "argon2id";
    }
}

public partial class LibroAutor
{
    public LibroAutor()
    {
        OrdenCredito = 1;
    }
}

public partial class Nota
{
    public Nota()
    {
        EsPrivada = true;
    }
}

public partial class PoliticaContrasena
{
    public PoliticaContrasena()
    {
        DiasVigencia = 90;
        LongitudMinima = 12;
        MaxIntentosFallidos = 5;
        RequiereMayuscula = true;
        RequiereNumero = true;
        RequiereSimbolo = true;
    }
}

public partial class PreferenciaNotificacion
{
    public PreferenciaNotificacion()
    {
        Habilitado = true;
    }
}

public partial class PreferenciaUsuario
{
    public PreferenciaUsuario()
    {
        VisibilidadPerfil = "PUBLICO";
    }
}

public partial class Recordatorio
{
    public Recordatorio()
    {
        ActivoRecordatorio = true;
    }
}

public partial class Resena
{
    public Resena()
    {
        Visibilidad = "PUBLICO";
    }
}

public partial class SolicitudArco
{
    public SolicitudArco()
    {
        EstadoSolicitud = "RECIBIDA";
    }
}

public partial class TipoSolicitudArco
{
    public TipoSolicitudArco()
    {
        PlazoDiasHabiles = 20;
    }
}

public partial class VersionAvisoPrivacidad
{
    public VersionAvisoPrivacidad()
    {
        EsVigente = true;
    }
}

public partial class WishlistItem
{
    public WishlistItem()
    {
        Prioridad = 3;
    }
}
