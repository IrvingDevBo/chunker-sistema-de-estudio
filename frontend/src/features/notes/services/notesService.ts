import { axiosClient } from '../../../shared/api/axiosClient'
import type { CreateNote, MarkdownExport, Note, UpdateNote } from '../types'

export const notesService = {
  create: async (data: CreateNote): Promise<Note> => {
    const res = await axiosClient.post<Note>('/notes', data)
    return res.data
  },

  getByTopic: async (topicId: string): Promise<Note[]> => {
    const res = await axiosClient.get<Note[]>(`/topics/${topicId}/notes`)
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
}
