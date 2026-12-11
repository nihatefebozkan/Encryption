import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { defineConfig } from 'vite'

const sep = '[\\\\/]'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  build: {
    rolldownOptions: {
      output: {
        // Büyük kütüphaneler ayrı dosyalarda: uygulama kodu değişince tarayıcı önbelleği korunur.
        advancedChunks: {
          groups: [
            {
              name: 'react-vendor',
              test: new RegExp(`node_modules${sep}(react|react-dom|react-router|scheduler)${sep}`),
              priority: 30,
            },
            {
              name: 'antd-icons',
              test: new RegExp(`node_modules${sep}@ant-design${sep}icons`),
              priority: 15,
            },
            {
              name: 'antd',
              test: new RegExp(`node_modules${sep}(antd|@ant-design|@rc-component|rc-[^\\\\/]+|dayjs)${sep}`),
              priority: 10,
            },
          ],
        },
      },
    },
  },
})
