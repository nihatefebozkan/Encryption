import { Select } from 'antd'
import { GlobalOutlined } from '@ant-design/icons'
import { useTranslation } from 'react-i18next'
import { languages } from '../../locales/i18n'
import './styles/index.css'

export default function LanguageSelect() {
  const { i18n, t } = useTranslation()
  const current = i18n.resolvedLanguage === 'en' ? 'en' : 'tr'

  return (
    <Select
      className="language-select"
      size="small"
      value={current}
      onChange={language => void i18n.changeLanguage(language)}
      aria-label={t('language.label')}
      prefix={<GlobalOutlined />}
      options={languages.map(language => ({ value: language.value, label: language.label }))}
    />
  )
}
