import { useCallback, useEffect, useState } from 'react'

export type ThemePreference = 'light' | 'dark' | 'system'
export type ThemeMode = 'light' | 'dark'

const storageKey = 'theme'

export function readPreference(): ThemePreference {
  try {
    const stored = localStorage.getItem(storageKey)
    return stored === 'light' || stored === 'dark' ? stored : 'system'
  } catch {
    return 'system'
  }
}

export function resolveMode(preference: ThemePreference): ThemeMode {
  if (preference !== 'system') return preference
  return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light'
}

/** Zemin rengini çizimden önce yazar; sayfa yanlış temada yanıp sönmez. */
export function applyTheme() {
  const mode = resolveMode(readPreference())
  document.documentElement.dataset.theme = mode
  document.documentElement.style.colorScheme = mode
  document.documentElement.style.background = mode === 'dark' ? '#0F1115' : '#F7F8FA'
}

export function useThemeMode() {
  const [preference, setPreferenceState] = useState<ThemePreference>(readPreference)
  const [mode, setMode] = useState<ThemeMode>(() => resolveMode(readPreference()))

  // "Sistem" seçiliyken işletim sisteminin teması değişirse ekran da değişsin.
  useEffect(() => {
    if (preference !== 'system') return

    const media = window.matchMedia('(prefers-color-scheme: dark)')
    const listener = () => setMode(media.matches ? 'dark' : 'light')
    media.addEventListener('change', listener)

    return () => media.removeEventListener('change', listener)
  }, [preference])

  const setPreference = useCallback((next: ThemePreference) => {
    setPreferenceState(next)
    setMode(resolveMode(next))

    try {
      if (next === 'system') localStorage.removeItem(storageKey)
      else localStorage.setItem(storageKey, next)
    } catch {
      // Depolama engellenmişse tercih yalnız bu oturumda geçerli olur.
    }
  }, [])

  return { preference, mode, setPreference }
}
