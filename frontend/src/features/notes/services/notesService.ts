import { axiosClient } from '../../../shared/api/axiosClient'
import type { CreateNote, MarkdownExport, Note, ResourcesMarkdown, UpdateNote, VaultExportResult } from '../types'

export const notesService = {
  create: async (data: CreateNote): Promise<Note> => {
    const res = await axiosClient.post<Note>('/notes', data)
    return res.data
  },

  getByTopic: async (topicId: string): Promise<Note[]> => {
    const res = await axiosClient.get<Note[]>(`/topics/${topicId}/notes`)
    return res.data
  },

  /** change polish-ui-and-ux (D6): notas de TODOS los temas de la materia, cada una con su topicName. */
  getBySubject: async (subjectId: string): Promise<Note[]> => {
    const res = await axiosClient.get<Note[]>(`/subjects/${subjectId}/notes`)
    return res.data
  },

  getById: async (id: string): Promise<Note> => {
    const res = await axiosClient.get<Note>(`/notes/${id}`)
    return res.data
  },

  update: async (id: string, data: UpdateNote): Promise<Note> => {
    const res = await axiosClient.put<Note>(`/notes/${id}`, data)
    return res.data
  },

  remove: async (id: string): Promise<void> => {
    await axiosClient.delete(`/notes/${id}`)
  },

  // --- Fase 2: chunking + exportación ---

  setTags: async (id: string, tags: string[]): Promise<Note> => {
    const res = await axiosClient.put<Note>(`/notes/${id}/tags`, { tags })
    return res.data
  },

  addLink: async (id: string, toNoteId: string): Promise<Note> => {
    const res = await axiosClient.post<Note>(`/notes/${id}/links`, { toNoteId })
    return res.data
  },

  removeLink: async (id: string, toNoteId: string): Promise<Note> => {
    const res = await axiosClient.delete<Note>(`/notes/${id}/links/${toNoteId}`)
    return res.data
  },

  getMarkdown: async (id: string): Promise<MarkdownExport> => {
    const res = await axiosClient.get<MarkdownExport>(`/notes/${id}/markdown`)
    return res.data
  },

  getTopicMarkdown: async (topicId: string): Promise<MarkdownExport[]> => {
    const res = await axiosClient.get<MarkdownExport[]>(`/topics/${topicId}/markdown`)
    return res.data
  },

  /** Fase 12.2: un .md por nota, de TODOS los temas de la materia. */
  getSubjectMarkdown: async (subjectId: string): Promise<MarkdownExport[]> => {
    const res = await axiosClient.get<MarkdownExport[]>(`/subjects/${subjectId}/notes/markdown`)
    return res.data
  },

  /** A2b: los Recursos de las notas del tema, como Markdown para copiar (y cuántos son). */
  getResourcesByTopic: async (topicId: string): Promise<ResourcesMarkdown> => {
    const res = await axiosClient.get<ResourcesMarkdown>(`/topics/${topicId}/resources`)
    return res.data
  },

  /** A2b: los Recursos de las notas de todos los temas de la materia. */
  getResourcesBySubject: async (subjectId: string): Promise<ResourcesMarkdown> => {
    const res = await axiosClient.get<ResourcesMarkdown>(`/subjects/${subjectId}/resources`)
    return res.data
  },

  /**
   * Puente al vault (change add-vault-export): deposita la nota en la carpeta de entrada del vault.
   * Disparo MANUAL y unidireccional. Errores: 409 si hay tarjetas sin aprobar; 422 si falta configurar
   * la carpeta del vault (ambos llegan con { mensaje }, que muestra getApiErrorMessage).
   */
  exportToVault: async (id: string): Promise<{ resultado: VaultExportResult }> => {
    const res = await axiosClient.post<{ resultado: VaultExportResult }>(`/notes/${id}/vault-export`)
    return res.data
  },
}
