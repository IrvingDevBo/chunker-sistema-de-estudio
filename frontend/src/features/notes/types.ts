/** Enlace saliente de una nota (espejo de NoteLinkDto). */
export interface NoteLink {
  toNoteId: string
  title: string
}

/** Espejo de NoteDto / CreateNoteDto del backend (desde Fase 2 con tags y enlaces). */
export interface Note {
  id: string
  topicId: string
  title: string
  body: string
  metaphor: string | null
  difficulty: number | null
  createdAt: string
  updatedAt: string | null
  tags: string[]
  links: NoteLink[]
  cards: number
  videos: { id: string; title: string; url: string }[]
  /**
   * Puente al vault (change add-vault-export): material de referencia (source_kind reference).
   * Opcional en el tipo porque las respuestas de algunos endpoints no lo traen en los fixtures viejos.
   */
  isReference?: boolean
  /** Recurso (A2a): la fuente de ESTA nota, texto libre. null/omitido = sin Recurso. */
  resource?: string | null
  /**
   * Estado de exportación al vault. Solo lo calcula la LISTA por tema (GET topics/{id}/notes);
   * en GET notes/{id} y en PUT viene null, que significa "no calculado aquí", no "nunca exportada".
   */
  vaultStatus?: VaultStatus | null
  vaultExportedAt?: string | null
  /** Nombre del tema de la nota. Solo lo trae GET subjects/{id}/notes (lista mezclada de temas). */
  topicName?: string | null
  /**
   * Origen de pomodoro (change note-pomodoro-origin, espejo de NoteDto.PomodoroStartedAt/PomodoroTopicName):
   * fecha de inicio de la sesión en que nació la nota y tema ESTUDIADO en esa sesión (no confundir con
   * topicName, que es el tema de la nota misma). Ambos null/omitidos si la nota no nació en un pomodoro.
   * Nunca trae minutos ni duración (LHTL: eso mediría "tiempo estudiado", no aprendizaje).
   */
  pomodoroStartedAt?: string | null
  pomodoroTopicName?: string | null
}

/**
 * Estado de exportación de una nota al vault (valores congelados del backend, GLOSARIO.md sección B:
 * NO se traducen). NuncaExportada = sin envío; AlDia = el último envío coincide con el contenido;
 * ConCambios = la nota cambió desde el último envío.
 */
export type VaultStatus = 'NuncaExportada' | 'AlDia' | 'ConCambios'

/** Resultado de POST notes/{id}/vault-export (valores congelados: "Escrito" | "SinCambios"). */
export type VaultExportResult = 'Escrito' | 'SinCambios'

export interface UpdateNote {
  title: string
  body: string
  metaphor?: string | null
  difficulty?: number | null
  /** Puente al vault: omitido = no tocar la marca de referencia. */
  isReference?: boolean
  /** Recurso (A2a): omitido = no tocarlo; texto vacío = quitarlo. */
  resource?: string | null
}

/** Recursos juntados para copiar (espejo de ResourcesMarkdownDto): el Markdown y cuántas notas entraron. */
export interface ResourcesMarkdown {
  markdown: string
  cantidad: number
}

/** Markdown exportado: nombre de archivo sugerido + contenido (espejo de MarkdownExportDto). */
export interface MarkdownExport {
  fileName: string
  markdown: string
}

export interface CreateNote {
  topicId: string
  title: string
  body: string
  metaphor?: string | null
  difficulty?: number | null
  /**
   * Origen de pomodoro (change note-pomodoro-origin): opcional. SOLO la fase de notas del
   * pomodoro (NotesPhase) lo manda, con el sessionId de la sesión en curso. Las demás vías
   * de creación (Biblioteca, importación) lo omiten y la nota queda sin asociación.
   */
  pomodoroSessionId?: string | null
}
