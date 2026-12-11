import { theme as antTheme } from 'antd'
import type { ThemeConfig } from 'antd'
import type { ThemeMode } from '../context/theme-mode'

const brandBlue = '#5B6CFF'

/** Zarf parçalarının renkleri; şerit, etiketler ve tablolar aynı rengi kullanır. */
export const partColors: Record<string, string> = {
  hdr: '#8C8C8C',
  salt: '#13C2C2',
  nonce: '#FAAD14',
  wrap: '#722ED1',
  body: brandBlue,
  tag: '#52C41A',
}

export function antThemeFor(mode: ThemeMode): ThemeConfig {
  const dark = mode === 'dark'

  return {
    algorithm: dark ? antTheme.darkAlgorithm : antTheme.defaultAlgorithm,
    token: {
      colorPrimary: brandBlue,
      colorBgLayout: dark ? '#0F1115' : '#F7F8FA',
      borderRadius: 8,
      fontFamily: "'Inter Variable', system-ui, -apple-system, 'Segoe UI', sans-serif",
    },
  }
}
