import { Spin } from 'antd'
import './styles/index.css'

export default function PageLoader() {
  return (
    <div className="page-loader">
      <Spin size="large" />
    </div>
  )
}
