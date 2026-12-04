
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
    base: '/SchoolManagement-DBFirst/',

    plugins: [react()],

    server: {
        proxy: {
            '/api': {
                target: 'https://localhost:44360',
                changeOrigin: true,
                secure: false,
            },
        },

        watch: {
            ignored: [
                '**/.vs/**',
                '**/bin/**',
                '**/obj/**',
                '**/node_modules/**',
            ],
        },
    },
})
