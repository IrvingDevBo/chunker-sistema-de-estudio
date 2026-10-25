namespace Chunker.Domain.Entities;

/// <summary>
/// Mapea los enums de dominio a su REPRESENTACIÓN PERSISTIDA en español, que es
/// la que vive en la BD y en el wire (contrato del puente, DTOs del frontend).
///
/// Los miembros de estos enums están en inglés (código), pero su forma
/// serializada quedó CONGELADA en español: renombrar un miembro NO debe cambiar
/// ni un byte de lo que se guarda en la base ni de lo que viaja por la API. Por
/// eso NO se usa <c>HasConversion&lt;string&gt;()</c> (que serializa por el
/// NOMBRE del miembro, en inglés), sino este mapeo explícito valor↔texto.
/// Misma idea que <see cref="EnumPersistence"/> hace para estos enums,
/// que Sm2Scheduler.Serialize hace para Grade y ContractNames para las
/// sugerencias del puente.
/// </summary>
public static class EnumPersistence
{
    // ---------------- SubjectType ("Estudio"/"Trabajo") ----------------
    public static string ToDb(this SubjectType v) => v switch
    {
        SubjectType.Study => "Estudio",
        SubjectType.Work => "Trabajo",
        _ => throw new ArgumentOutOfRangeException(nameof(v))
    };

    public static bool TryParseSubjectType(string? s, bool ignoreCase, out SubjectType v)
    {
        var t = (s ?? string.Empty).Trim();
        bool Eq(string x) => ignoreCase ? string.Equals(t, x, StringComparison.OrdinalIgnoreCase) : t == x;
        if (Eq("Estudio")) { v = SubjectType.Study; return true; }
        if (Eq("Trabajo")) { v = SubjectType.Work; return true; }
        v = default; return false;
    }

    public static SubjectType ParseSubjectType(string s) =>
        TryParseSubjectType(s, false, out var v) ? v : throw new ArgumentException($"SubjectType inválido: '{s}'");

    // ---------------- SessionMode ("Temporizador"/"Cronometro") ----------------
    public static string ToDb(this SessionMode v) => v switch
    {
        SessionMode.Timer => "Temporizador",
        SessionMode.Stopwatch => "Cronometro",
        _ => throw new ArgumentOutOfRangeException(nameof(v))
    };

    public static bool TryParseSessionMode(string? s, bool ignoreCase, out SessionMode v)
    {
        var t = (s ?? string.Empty).Trim();
        if (ignoreCase ? string.Equals(t, "Temporizador", StringComparison.OrdinalIgnoreCase) : t == "Temporizador")
        { v = SessionMode.Timer; return true; }
        if (ignoreCase ? string.Equals(t, "Cronometro", StringComparison.OrdinalIgnoreCase) : t == "Cronometro")
        { v = SessionMode.Stopwatch; return true; }
        v = default; return false;
    }

    /// <summary>Lectura desde BD: filas legacy sin valor caen en Timer (el default del enum).</summary>
    public static SessionMode ParseSessionModeOrDefault(string s) =>
        TryParseSessionMode(s, false, out var v) ? v : SessionMode.Timer;

    // ---------------- ReminderType ("RepasoNocturno"/"SesionDiaria") ----------------
    public static string ToDb(this ReminderType v) => v switch
    {
        ReminderType.NightReview => "RepasoNocturno",
        ReminderType.DailySession => "SesionDiaria",
        _ => throw new ArgumentOutOfRangeException(nameof(v))
    };

    public static bool TryParseReminderType(string? s, bool ignoreCase, out ReminderType v)
    {
        var t = (s ?? string.Empty).Trim();
        if (ignoreCase ? string.Equals(t, "RepasoNocturno", StringComparison.OrdinalIgnoreCase) : t == "RepasoNocturno")
        { v = ReminderType.NightReview; return true; }
        if (ignoreCase ? string.Equals(t, "SesionDiaria", StringComparison.OrdinalIgnoreCase) : t == "SesionDiaria")
        { v = ReminderType.DailySession; return true; }
        v = default; return false;
    }

    public static ReminderType ParseReminderType(string s) =>
        TryParseReminderType(s, false, out var v) ? v : throw new ArgumentException($"ReminderType inválido: '{s}'");

    // ---------------- RoundMode ("PorTema"/"Intercalada"/"Turbo"/"Seleccion") ----------------
    public static string ToDb(this RoundMode v) => v switch
    {
        RoundMode.ByTopic => "PorTema",
        RoundMode.Interleaved => "Intercalada",
        RoundMode.Turbo => "Turbo",
        RoundMode.Selection => "Seleccion",
        _ => throw new ArgumentOutOfRangeException(nameof(v))
    };

    public static bool TryParseRoundMode(string? s, bool ignoreCase, out RoundMode v)
    {
        var t = (s ?? string.Empty).Trim();
        bool Eq(string x) => ignoreCase ? string.Equals(t, x, StringComparison.OrdinalIgnoreCase) : t == x;
        if (Eq("PorTema")) { v = RoundMode.ByTopic; return true; }
        if (Eq("Intercalada")) { v = RoundMode.Interleaved; return true; }
        if (Eq("Turbo")) { v = RoundMode.Turbo; return true; }
        if (Eq("Seleccion")) { v = RoundMode.Selection; return true; }
        v = default; return false;
    }

    /// <summary>Lectura desde BD: filas legacy sin valor caen en ByTopic (el default del enum).</summary>
    public static RoundMode ParseRoundModeOrDefault(string s) =>
        TryParseRoundMode(s, false, out var v) ? v : RoundMode.ByTopic;

    // ---------------- RoundResult ("Saque"/"Falle") ----------------
    public static string ToDb(this RoundResult v) => v switch
    {
        RoundResult.Correct => "Saque",
        RoundResult.Missed => "Falle",
        _ => throw new ArgumentOutOfRangeException(nameof(v))
    };

    public static bool TryParseRoundResult(string? s, bool ignoreCase, out RoundResult v)
    {
        var t = (s ?? string.Empty).Trim();
        bool Eq(string x) => ignoreCase ? string.Equals(t, x, StringComparison.OrdinalIgnoreCase) : t == x;
        if (Eq("Saque")) { v = RoundResult.Correct; return true; }
        if (Eq("Falle")) { v = RoundResult.Missed; return true; }
        v = default; return false;
    }

    public static RoundResult ParseRoundResult(string s) =>
        TryParseRoundResult(s, false, out var v) ? v : throw new ArgumentException($"RoundResult inválido: '{s}'");

    // ---------------- PomodoroStatus ("EnCurso"/"Pausado"/"PendienteDeCierre"/"Completo"/"Incompleto"/"Cancelado") ----------------
    public static string ToDb(this PomodoroStatus v) => v switch
    {
        PomodoroStatus.InProgress => "EnCurso",
        PomodoroStatus.Paused => "Pausado",
        PomodoroStatus.PendingClosure => "PendienteDeCierre",
        PomodoroStatus.Complete => "Completo",
        PomodoroStatus.Incomplete => "Incompleto",
        PomodoroStatus.Cancelled => "Cancelado",
        _ => throw new ArgumentOutOfRangeException(nameof(v))
    };

    public static bool TryParsePomodoroStatus(string? s, bool ignoreCase, out PomodoroStatus v)
    {
        var t = (s ?? string.Empty).Trim();
        bool Eq(string x) => ignoreCase ? string.Equals(t, x, StringComparison.OrdinalIgnoreCase) : t == x;
        if (Eq("EnCurso")) { v = PomodoroStatus.InProgress; return true; }
        if (Eq("Pausado")) { v = PomodoroStatus.Paused; return true; }
        if (Eq("PendienteDeCierre")) { v = PomodoroStatus.PendingClosure; return true; }
        if (Eq("Completo")) { v = PomodoroStatus.Complete; return true; }
        if (Eq("Incompleto")) { v = PomodoroStatus.Incomplete; return true; }
        if (Eq("Cancelado")) { v = PomodoroStatus.Cancelled; return true; }
        v = default; return false;
    }

    /// <summary>
    /// Lectura desde BD: filas legacy backfilleadas por la migración (nunca
    /// deberían llegar vacías, pero si llegaran caen en Cancelled — nunca en
    /// PendingClosure, que exigiría una decisión del usuario que no puede dar
    /// una fila histórica).
    /// </summary>
    public static PomodoroStatus ParsePomodoroStatusOrDefault(string s) =>
        TryParsePomodoroStatus(s, false, out var v) ? v : PomodoroStatus.Cancelled;
}
