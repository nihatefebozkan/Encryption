import { useState } from 'react'
import type { ReactNode } from 'react'
import { Drawer } from 'antd'
import type { ThemePreference } from '../../context/theme-mode'
import AppHeader from '../app-header/app-header'
import AppSidebar from '../app-sidebar/app-sidebar'
import './styles/index.css'

type Props = {
  themePreference: ThemePreference
  onThemeChange: (value: ThemePreference) => void
  sidebar?: ReactNode
  children: ReactNode
}

/**
 * Üstte başlık, solda gezinme, ortada içerik.
 * Dar ekranda yan menü çekmeceye taşınır.
 */
export default function AppShell({ themePreference, onThemeChange, sidebar, children }: Props) {
  const [drawerOpen, setDrawerOpen] = useState(false)

  return (
    <div className="app-shell">
      <AppHeader
        themePreference={themePreference}
        onThemeChange={onThemeChange}
        onMenuClick={sidebar ? () => setDrawerOpen(true) : undefined}
      />

      <div className="app-shell__body">
        {sidebar && <aside className="app-shell__sidebar">{sidebar}</aside>}
        <main className="app-shell__content">{children}</main>
      </div>

      {sidebar && (
        <Drawer
          className="app-shell__drawer"
          placement="left"
          width={260}
          open={drawerOpen}
          onClose={() => setDrawerOpen(false)}
        >
          <div onClick={() => setDrawerOpen(false)}>
            <AppSidebar />
          </div>
        </Drawer>
      )}
    </div>
  )
}
