/** Enlace saliente de una nota (espejo de NoteLinkDto). */
export interface NoteLink {
  toNoteId: string
  titulo: string
}

/** Espejo de NoteDto / CreateNoteDto del backend (desde Fase 2 con tags y enlaces). */
export interface Note {
  id: string
  topicId: string
  titulo: string
  cuerpo: string
  metafora: string | null
  dificultad: number | null
  createdAt: string
  updatedAt: string | null
  tags: string[]
  enlaces: NoteLink[]
  tarjetas: number
  videos: { id: string; titulo: string; url: string }[]
}

export interface UpdateNote {
  titulo: string
  cuerpo: string
  metafora?: string | null
  dificultad?: number | null
}

/** Markdown exportado: nombre de archivo sugerido + contenido (espejo de MarkdownExportDto). */
export interface MarkdownExport {
  fileName: string
  markdown: string
}

export interface CreateNote {
  topicId: string
  titulo: string
  cuerpo: string
  metafora?: string | null
  dificultad?: number | null
}
