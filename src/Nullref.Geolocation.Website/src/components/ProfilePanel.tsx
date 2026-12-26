import type { AreaProfile } from '../lib/api'
import { acsPeriod, formatMoney, isImprecise, surveyYear } from '../lib/geo'
import { PROFILE_METRICS, show } from '../lib/profileMetrics'

/**
 * ACS demographic profile next to the state and national figures. Small areas have wide margins of error: the
 * income margin is shown, and a value whose margin is large is flagged as imprecise.
 */
export function ProfilePanel({ profile }: { profile: AreaProfile }) {
  const p = profile.profile
  if (!p) return null
  const year = surveyYear(p.survey)
  const stateLabel = profile.state ?? 'State'
  return (
    <section className="card result" aria-labelledby="profile-title">
      <h2 id="profile-title">Demographics</h2>
      <table className="profile-table">
        <thead>
          <tr>
            <th scope="col">
              <span className="sr-only">Measure</span>
            </th>
            <th scope="col">{profile.name ?? 'This area'}</th>
            <th scope="col">{stateLabel}</th>
            <th scope="col">U.S.</th>
          </tr>
        </thead>
        <tbody>
          {PROFILE_METRICS.map((m) => {
            const imprecise =
              m.label === 'Median household income' &&
              isImprecise(p.medianHouseholdIncome, p.medianHouseholdIncomeMoe)
            return (
              <tr key={m.label}>
                <th scope="row">{m.label}</th>
                <td>
                  {show(m, p)}
                  {m.label === 'Median household income' &&
                  typeof p.medianHouseholdIncomeMoe === 'number' &&
                  typeof p.medianHouseholdIncome === 'number' ? (
                    <span className="fact-note">
                      {' '}
                      ± {formatMoney(p.medianHouseholdIncomeMoe)}
                      {imprecise ? ' (imprecise)' : ''}
                    </span>
                  ) : null}
                </td>
                <td>{show(m, profile.stateProfile)}</td>
                <td>{show(m, profile.national)}</td>
              </tr>
            )
          })}
        </tbody>
      </table>
      <p className="fact-note">
        U.S. Census Bureau, American Community Survey 5-year estimates
        {year ? ` ${acsPeriod(year)}` : ''}. Estimates for small areas carry large margins of error;
        a dash means the Census Bureau did not publish a value.
      </p>
    </section>
  )
}
