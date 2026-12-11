import { useCallback, useState } from 'react'
import { getErrorKey } from '../utils/errors'

type State<T> = {
  data: T | null
  loading: boolean
  /** Hata varsa çeviri anahtarı; yoksa null. */
  errorKey: string | null
  error: unknown
}

/**
 * Bir sunucu çağrısını çalıştırır ve yükleniyor / sonuç / hata durumlarını tutar.
 * Hata, ekranın doğrudan gösterebileceği bir çeviri anahtarına çevrilir.
 */
export function useAsyncAction<T>() {
  const [state, setState] = useState<State<T>>({ data: null, loading: false, errorKey: null, error: null })

  const run = useCallback(async (operation: () => Promise<T>) => {
    setState(current => ({ ...current, loading: true, errorKey: null, error: null }))

    try {
      const data = await operation()
      setState({ data, loading: false, errorKey: null, error: null })
      return data
    } catch (error) {
      setState({ data: null, loading: false, errorKey: getErrorKey(error), error })
      return null
    }
  }, [])

  const reset = useCallback(() => {
    setState({ data: null, loading: false, errorKey: null, error: null })
  }, [])

  return { ...state, run, reset }
}
