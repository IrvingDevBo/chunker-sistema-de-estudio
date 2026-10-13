/** Espejo de VideoDto (PRD §5.5). */
export interface Video {
  id: string
  url: string
  title: string
  platform: string | null
  transcript: string | null
  createdAt: string
  linkedNotes: number
}

export interface CreateVideo {
  url: string
  title: string
  platform?: string | null
  transcript?: string | null
}
