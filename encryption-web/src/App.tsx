import { useEffect, useMemo } from 'react'
import { App as AntApp, ConfigProvider } from 'antd'
import enUS from 'antd/locale/en_US'
import trTR from 'antd/locale/tr_TR'
import { useTranslation } from 'react-i18next'
import { antThemeFor } from './common/theme'
import { useThemeMode } from './context/theme-mode'
import { useThemeSync } from './context/theme-sync'
import ErrorBoundary from './components/error-boundary/error-boundary'
import PageLoader from './components/page-loader/page-loader'
import AppRouter from './router/app-router'

export default function App() {
  const { i18n } = useTranslation()
  const { preference, mode, setPreference } = useThemeMode()

  useThemeSync(mode)
  const antTheme = useMemo(() => antThemeFor(mode), [mode])

  const language = i18n.resolvedLanguage === 'en' ? 'en' : 'tr'

  useEffect(() => {
    document.documentElement.lang = language
  }, [language])

  return (
    <ConfigProvider locale={language === 'tr' ? trTR : enUS} theme={antTheme}>
      {/* AntD App: kısa süreli bildirimlerin (message) temayı ve dili alması için. */}
      <AntApp>
        <ErrorBoundary>
          <AppRouter
            loadingView={<PageLoader />}
            themePreference={preference}
            onThemeChange={setPreference}
          />
        </ErrorBoundary>
      </AntApp>
    </ConfigProvider>
  )
}
