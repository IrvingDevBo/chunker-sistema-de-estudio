import { axiosClient } from '../../../shared/api/axiosClient'
import type { CreateVideo, Video } from '../types'

export const videosService = {
  getAll: async (): Promise<Video[]> => {
    const res = await axiosClient.get<Video[]>('/videos')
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
