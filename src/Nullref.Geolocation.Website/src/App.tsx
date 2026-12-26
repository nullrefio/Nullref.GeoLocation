import { lazy, Suspense } from 'react'
import { Route, Routes } from 'react-router-dom'
import { Footer } from './components/Footer'
import { Header } from './components/Header'

const HomePage = lazy(() => import('./pages/HomePage'))
const LookupPage = lazy(() => import('./pages/LookupPage'))
const StatesPage = lazy(() => import('./pages/StatesPage'))
const CountyPage = lazy(() => import('./pages/CountyPage'))
const ZipProfilePage = lazy(() =>
  import('./pages/ProfilePage').then((m) => ({ default: m.ZipProfilePage })),
)
const CityProfilePage = lazy(() =>
  import('./pages/ProfilePage').then((m) => ({ default: m.CityProfilePage })),
)
const ExplorePage = lazy(() => import('./pages/ExplorePage'))
const MetroPage = lazy(() => import('./pages/MetroPage'))
const ComparePage = lazy(() => import('./pages/ComparePage'))
const SourcesPage = lazy(() => import('./pages/SourcesPage'))
const NotFoundPage = lazy(() => import('./pages/NotFoundPage'))

export function App() {
  return (
    <div className="app">
      <a className="skip-link" href="#main">
        Skip to content
      </a>
      <Header />
      <main id="main" className="main">
        <Suspense
          fallback={
            <p className="muted" role="status">
              Loading…
            </p>
          }
        >
          <Routes>
            <Route path="/" element={<HomePage />} />
            <Route path="/lookup" element={<LookupPage />} />
            <Route path="/states" element={<StatesPage />} />
            <Route path="/county/:fips" element={<CountyPage />} />
            <Route path="/zip/:zip" element={<ZipProfilePage />} />
            <Route path="/city/:state/:city" element={<CityProfilePage />} />
            <Route path="/explore" element={<ExplorePage />} />
            <Route path="/metro/:cbsa" element={<MetroPage />} />
            <Route path="/compare" element={<ComparePage />} />
            <Route path="/sources" element={<SourcesPage />} />
            <Route path="*" element={<NotFoundPage />} />
          </Routes>
        </Suspense>
      </main>
      <Footer />
    </div>
  )
}
