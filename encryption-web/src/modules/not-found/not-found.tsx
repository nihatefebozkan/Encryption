import { Button, Result } from 'antd'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router'
import { useDocumentTitle } from '../../common/document-title'
import './styles/index.css'

export default function NotFoundPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  useDocumentTitle(t('notFound.title'))

  return (
    <div className="not-found">
      <Result
        status="404"
        title={t('notFound.title')}
        subTitle={t('notFound.description')}
        extra={<Button type="primary" onClick={() => void navigate('/password')}>{t('notFound.back')}</Button>}
      />
    </div>
  )
}
