import { Menu } from 'antd'
import { AppstoreAddOutlined, FieldTimeOutlined, KeyOutlined, LockOutlined, SafetyCertificateOutlined } from '@ant-design/icons'
import { useTranslation } from 'react-i18next'
import { useLocation, useNavigate } from 'react-router'
import './styles/index.css'

export default function AppSidebar() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { pathname } = useLocation()

  const items = [
    { key: '/password', icon: <LockOutlined />, label: t('nav.password') },
    { key: '/keypair', icon: <KeyOutlined />, label: t('nav.keypair') },
    { key: '/classic', icon: <FieldTimeOutlined />, label: t('nav.classic') },
    { key: '/nist', icon: <SafetyCertificateOutlined />, label: t('nav.nist') },
    { key: '/recipe', icon: <AppstoreAddOutlined />, label: t('nav.recipe') },
  ]

  const selected = items.find(item => pathname.startsWith(item.key))?.key ?? '/password'

  return (
    <nav className="app-sidebar">
      <Menu
        mode="inline"
        selectedKeys={[selected]}
        items={items}
        onClick={({ key }) => void navigate(key)}
      />
    </nav>
  )
}
