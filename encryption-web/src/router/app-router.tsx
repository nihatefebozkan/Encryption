import { Suspense } from 'react'
import type { ReactNode } from 'react'
import { BrowserRouter, Navigate, Route, Routes, useLocation } from 'react-router'
import type { ThemePreference } from '../context/theme-mode'
import AppShell from '../components/app-shell/app-shell'
import AppSidebar from '../components/app-sidebar/app-sidebar'
import ErrorBoundary from '../components/error-boundary/error-boundary'
import { ClassicPage, KeyPairPage, NistPage, NotFoundPage, PasswordPage, RecipePage } from '../modules'

type Props = {
  loadingView: ReactNode
  themePreference: ThemePreference
  onThemeChange: (value: ThemePreference) => void
}

/** Sayfa çökerse yalnızca içerik alanı hata ekranı gösterir; adres değişince sıfırlanır. */
function PageBoundary({ children }: { children: ReactNode }) {
  const { pathname } = useLocation()
  return <ErrorBoundary resetKey={pathname}>{children}</ErrorBoundary>
}

export default function AppRouter({ loadingView, themePreference, onThemeChange }: Props) {
  function page(element: ReactNode) {
    return (
      <AppShell
        themePreference={themePreference}
        onThemeChange={onThemeChange}
        sidebar={<AppSidebar />}
      >
        <PageBoundary>
          <Suspense fallback={loadingView}>{element}</Suspense>
        </PageBoundary>
      </AppShell>
    )
  }

  return (
    <BrowserRouter>
      <Routes>
        <Route path="/password" element={page(<PasswordPage />)} />
        <Route path="/keypair" element={page(<KeyPairPage />)} />
        <Route path="/classic" element={page(<ClassicPage />)} />
        <Route path="/nist" element={page(<NistPage />)} />
        <Route path="/recipe" element={page(<RecipePage />)} />
        <Route path="/" element={<Navigate to="/password" replace />} />
        <Route path="*" element={page(<NotFoundPage />)} />
      </Routes>
    </BrowserRouter>
  )
}
