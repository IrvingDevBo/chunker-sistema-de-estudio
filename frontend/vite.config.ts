import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  // PROXY de desarrollo (decisión de alcance D-31).
  // El axios usa ahora la ruta relativa "/api". En desarrollo la web la sirve
  // Vite en :5173, un origen distinto del backend (:5225). Este proxy hace que
  // Vite reenvíe del lado servidor toda petición a "/api" hacia el backend:
  // el navegador cree que habla con su propio origen, así que (a) no hay CORS
  // y (b) el mismo código relativo sirve también en el modo unificado de la
  // sub-fase 5.6, donde el backend sirve la web y "/api" ya es el mismo origen.
  server: {
    proxy: {
      '/api': 'http://localhost:5225',
      // /health y /admin viven en la RAÍZ (no bajo /api), igual que en el modo
      // unificado. Se proxyan también para que el indicador de estado y el
      // apagado funcionen en desarrollo (Fase 5.6d).
      '/health': 'http://localhost:5225',
      '/admin': 'http://localhost:5225',
    },
  },
})
