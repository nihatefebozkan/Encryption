import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import tr from './tr'
import en from './en'

export const languages = [
  { value: 'tr', label: 'Türkçe' },
  { value: 'en', label: 'English' },
] as const

const languageKey = 'language'

// Seçilen dil tarayıcıda saklanır; sayfa yenilense de korunur.
function readLanguage() {
  try {
    return localStorage.getItem(languageKey) === 'en' ? 'en' : 'tr'
  } catch {
    return 'tr'
  }
}

void i18n.use(initReactI18next).init({
  lng: readLanguage(),
  fallbackLng: 'tr',
  supportedLngs: ['tr', 'en'],

  interpolation: {
    escapeValue: false,
  },

  resources: {
    tr: { translation: tr },
    en: { translation: en },
  },
})

i18n.on('languageChanged', language => {
  try {
    localStorage.setItem(languageKey, language)
  } catch {
    // Depolama engellenmişse dil yalnız bu oturumda geçerli olur.
  }
})

export default i18n
