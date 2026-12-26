import { Link } from 'react-router-dom'
import { useDocumentMeta } from '../lib/useDocumentMeta'

export default function NotFoundPage() {
  useDocumentMeta('Page not found | GeoLocation Lookup')
  return (
    <div className="page-head">
      <h1>Page not found</h1>
      <p>
        There is nothing at this address. <Link to="/">Go home</Link> or{' '}
        <Link to="/lookup">look up a place</Link>.
      </p>
    </div>
  )
}
