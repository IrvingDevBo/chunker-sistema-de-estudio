import { axiosClient } from '../../../shared/api/axiosClient'
import type { CreateVideo, Video } from '../types'

export const videosService = {
  /**
   * Lista de videos. Sin `subjectId` trae todos (vista global, `/videos`).
   * Con `subjectId` (change ui-hub-repaso-y-mezclas, D6) acota a los videos
   * de notas de esa materia — misma query que ya acepta el backend.
   */
  getAll: async (subjectId?: string): Promise<Video[]> => {
    const res = await axiosClient.get<Video[]>('/videos', { params: { subjectId } })
    return res.data
  },

  create: async (data: CreateVideo): Promise<Video> => {
    const res = await axiosClient.post<Video>('/videos', data)
    return res.data
  },

  update: async (id: string, data: CreateVideo): Promise<Video> => {
    const res = await axiosClient.put<Video>(`/videos/${id}`, data)
    return res.data
  },

  remove: async (id: string): Promise<void> => {
    await axiosClient.delete(`/videos/${id}`)
  },

  linkToNote: async (noteId: string, videoId: string): Promise<void> => {
    await axiosClient.post(`/notes/${noteId}/videos/${videoId}`)
  },

  unlinkFromNote: async (noteId: string, videoId: string): Promise<void> => {
    await axiosClient.delete(`/notes/${noteId}/videos/${videoId}`)
  },
}
