/** Espejo de VideoDto (PRD §5.5). */
export interface Video {
  id: string
  url: string
  titulo: string
  plataforma: string | null
  transcripcion: string | null
  createdAt: string
  notasAsociadas: number
}

export interface CreateVideo {
  url: string
  titulo: string
  plataforma?: string | null
  transcripcion?: string | null
}
