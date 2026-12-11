import { useEffect } from 'react'
import type { ThemeMode } from './theme-mode'

/** Kök elemanın data-theme ve color-scheme değerlerini seçili temayla eşler. */
export function useThemeSync(mode: ThemeMode) {
  useEffect(() => {
    document.documentElement.dataset.theme = mode
    document.documentElement.style.colorScheme = mode
    document.documentElement.style.background = mode === 'dark' ? '#0F1115' : '#F7F8FA'
  }, [mode])
}
