import { Segmented } from 'antd'
import { BulbOutlined, DesktopOutlined, MoonOutlined } from '@ant-design/icons'
import { useTranslation } from 'react-i18next'
import type { ThemePreference } from '../../context/theme-mode'
import './styles/index.css'

type Props = {
  value: ThemePreference
  onChange: (value: ThemePreference) => void
}

export default function ThemeSelect({ value, onChange }: Props) {
  const { t } = useTranslation()

  return (
    <Segmented<ThemePreference>
      className="theme-select"
      size="small"
      value={value}
      onChange={onChange}
      aria-label={t('theme.label')}
      options={[
        { value: 'light', icon: <BulbOutlined />, title: t('theme.light') },
        { value: 'dark', icon: <MoonOutlined />, title: t('theme.dark') },
        { value: 'system', icon: <DesktopOutlined />, title: t('theme.system') },
      ]}
    />
  )
}
