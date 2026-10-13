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
}

export interface UpdateNote {
  title: string
  body: string
  metaphor?: string | null
  difficulty?: number | null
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
}
