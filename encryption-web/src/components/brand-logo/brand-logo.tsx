import { LockOutlined } from '@ant-design/icons'
import { brandName } from '../../common/brand'
import './styles/index.css'

type Props = { compact?: boolean }

export default function BrandLogo({ compact = false }: Props) {
  return (
    <span className="brand-logo">
      <span className="brand-logo__mark"><LockOutlined /></span>
      {!compact && <span className="brand-logo__name">{brandName}</span>}
    </span>
  )
}
