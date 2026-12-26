import { Notice } from '../components/Notice'
import { ExternalLink } from '../components/ExternalLink'
import { SkeletonRows } from '../components/Skeleton'
import { useSources } from '../lib/queries'
import { useDocumentMeta } from '../lib/useDocumentMeta'

export default function SourcesPage() {
  const sources = useSources()
  useDocumentMeta(
    'Data sources | GeoLocation Lookup',
    'Where the GeoLocation data comes from: sources, licences, vintages and required attributions.',
  )
  return (
    <div>
      <div className="page-head">
        <h1>Data sources</h1>
        <p>
          Every figure comes from a public source. This list is read from the API (
          <code>/api/v1/location/sources</code>) and shows the vintage that is loaded now.
        </p>
      </div>

      {sources.isPending ? <SkeletonRows rows={6} label="Loading the sources" /> : null}
      {sources.isError ? (
        <Notice
          tone="error"
          title="Could not load the sources"
          action={
            <button
              type="button"
              className="btn btn-quiet btn-small"
              onClick={() => sources.refetch()}
            >
              Try again
            </button>
          }
        >
          {sources.error.message}
        </Notice>
      ) : null}
      {sources.isSuccess && sources.data.length === 0 ? (
        <Notice title="No sources recorded">
          The database has not recorded any loaded datasets yet.
        </Notice>
      ) : null}

      {sources.isSuccess && sources.data.length > 0 ? (
        <ul className="source-list">
          {sources.data.map((s) => (
            <li key={s.id} className="card">
              <h2>
                {s.url ? <ExternalLink href={s.url}>{s.name}</ExternalLink> : s.name}
              </h2>
              <p className="muted">
                {[s.vintage ? `Vintage ${s.vintage}` : null, s.license]
                  .filter(Boolean)
                  .join(' · ')}
              </p>
              {s.attribution ? <p>{s.attribution}</p> : null}
              <p className="fact-note">
                Used for: {s.datasets?.join(', ')}
                {s.loadedAt ? ` · loaded ${new Date(s.loadedAt).toLocaleDateString('en-US')}` : ''}
              </p>
            </li>
          ))}
        </ul>
      ) : null}
    </div>
  )
}
