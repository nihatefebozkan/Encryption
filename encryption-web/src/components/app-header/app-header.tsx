import { Button } from 'antd'
import { MenuOutlined } from '@ant-design/icons'
import type { ThemePreference } from '../../context/theme-mode'
import BrandLogo from '../brand-logo/brand-logo'
import LanguageSelect from '../language-select/language-select'
import ThemeSelect from '../theme-select/theme-select'
import './styles/index.css'

type Props = {
  themePreference: ThemePreference
  onThemeChange: (value: ThemePreference) => void
  /** Dar ekranda yan menüyü açar; verilmezse düğme çizilmez. */
  onMenuClick?: () => void
}

export default function AppHeader({ themePreference, onThemeChange, onMenuClick }: Props) {
  return (
    <header className="app-header">
      <div className="app-header__left">
        {onMenuClick && (
          <Button
            className="app-header__menu"
            type="text"
            icon={<MenuOutlined />}
            onClick={onMenuClick}
          />
        )}
        <BrandLogo />
      </div>

      <div className="app-header__right">
        <LanguageSelect />
        <ThemeSelect value={themePreference} onChange={onThemeChange} />
      </div>
    </header>
  )
}
