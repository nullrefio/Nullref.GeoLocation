import { useId, useState } from 'react'
import type { FormEvent } from 'react'
import { LOOKUP_MODES, isLookupReady, validateLookup } from '../lib/lookupParams'
import type { LookupMode, LookupState } from '../lib/lookupParams'
import { useStates } from '../lib/queries'
import { SuggestBox } from './SuggestBox'

interface LookupFormProps {
  /** The lookup the URL currently describes. A new object resets the draft. */
  value: LookupState
  onSubmit: (next: LookupState) => void
}

export function LookupForm({ value, onSubmit }: LookupFormProps) {
  const uid = useId()
  const states = useStates()
  const [seen, setSeen] = useState(value)
  const [draft, setDraft] = useState(value)
  const [showErrors, setShowErrors] = useState(false)

  // The URL changed (a nearby ZIP was clicked, back/forward): restart from it.
  if (value !== seen) {
    setSeen(value)
    setDraft(value)
    setShowErrors(false)
  }

  const errors = showErrors ? validateLookup(draft) : {}
  const set = (patch: Partial<LookupState>) => setDraft((d) => ({ ...d, ...patch }))
  const fieldId = (name: string) => `${uid}-${name}`
  const errorId = (name: string) => `${uid}-${name}-error`
  const errorFor = (name: keyof typeof errors) =>
    errors[name] ? (
      <p id={errorId(name)} className="field-error" role="alert">
        {errors[name]}
      </p>
    ) : null
  const aria = (name: keyof typeof errors) => ({
    'aria-invalid': errors[name] ? true : undefined,
    'aria-describedby': errors[name] ? errorId(name) : undefined,
  })

  const submit = (e: FormEvent) => {
    e.preventDefault()
    if (!isLookupReady(draft)) {
      setShowErrors(true)
      return
    }
    setShowErrors(false)
    onSubmit(draft)
  }

  const stateOptions = states.data ?? []
  const stateKnown = stateOptions.some((s) => s.abbr === draft.state)

  return (
    <form className="card lookup-card" onSubmit={submit} noValidate aria-label="Location lookup">
      <fieldset className="mode-picker">
        <legend className="sr-only">Look up by</legend>
        {LOOKUP_MODES.map((m) => (
          <label key={m.value} className="mode-option">
            <input
              type="radio"
              name={`${uid}-mode`}
              value={m.value}
              checked={draft.mode === m.value}
              onChange={() => {
                set({ mode: m.value as LookupMode })
                setShowErrors(false)
              }}
            />
            <span>{m.label}</span>
          </label>
        ))}
      </fieldset>

      <div className="form-grid">
        {draft.mode === 'city' ? (
          <>
            <div className="field">
              <label htmlFor={fieldId('city')}>City</label>
              <input
                id={fieldId('city')}
                value={draft.city}
                onChange={(e) => set({ city: e.target.value })}
                autoComplete="address-level2"
                placeholder="Atlanta"
                {...aria('city')}
              />
              {errorFor('city')}
            </div>
            <div className="field">
              <label htmlFor={fieldId('state')}>State</label>
              {states.isError ? (
                <input
                  id={fieldId('state')}
                  value={draft.state}
                  onChange={(e) => set({ state: e.target.value })}
                  autoComplete="address-level1"
                  placeholder="GA"
                  {...aria('state')}
                />
              ) : (
                <select
                  id={fieldId('state')}
                  value={draft.state}
                  onChange={(e) => set({ state: e.target.value })}
                  disabled={states.isPending}
                  autoComplete="address-level1"
                  {...aria('state')}
                >
                  <option value="">
                    {states.isPending ? 'Loading states…' : 'Select a state'}
                  </option>
                  {draft.state && !stateKnown && !states.isPending ? (
                    <option value={draft.state}>{draft.state}</option>
                  ) : null}
                  {stateOptions.map((s) => (
                    <option key={s.id} value={s.abbr ?? ''}>
                      {s.name} ({s.abbr})
                    </option>
                  ))}
                </select>
              )}
              {errorFor('state')}
            </div>
          </>
        ) : null}

        {draft.mode === 'zip' ? (
          <div className="field">
            <label htmlFor={fieldId('zip')}>ZIP code</label>
            <input
              id={fieldId('zip')}
              value={draft.zip}
              onChange={(e) => set({ zip: e.target.value })}
              inputMode="numeric"
              maxLength={5}
              autoComplete="postal-code"
              placeholder="30301"
              {...aria('zip')}
            />
            {errorFor('zip')}
          </div>
        ) : null}

        {draft.mode === 'search' ? (
          <div className="field">
            <SuggestBox
              id={fieldId('term')}
              label="City, state or ZIP"
              value={draft.term}
              onChange={(term) => set({ term })}
              onPick={(term) => {
                const next = { ...draft, term }
                setDraft(next)
                onSubmit(next)
              }}
              placeholder="Start typing a city or ZIP"
              invalid={Boolean(errors.term)}
              describedBy={errors.term ? errorId('term') : undefined}
            />
            {errorFor('term')}
          </div>
        ) : null}

        {draft.mode === 'coords' ? (
          <>
            <div className="field">
              <label htmlFor={fieldId('lat')}>Latitude</label>
              <input
                id={fieldId('lat')}
                value={draft.lat}
                onChange={(e) => set({ lat: e.target.value })}
                inputMode="decimal"
                placeholder="33.7490"
                {...aria('lat')}
              />
              {errorFor('lat')}
            </div>
            <div className="field">
              <label htmlFor={fieldId('lng')}>Longitude</label>
              <input
                id={fieldId('lng')}
                value={draft.lng}
                onChange={(e) => set({ lng: e.target.value })}
                inputMode="decimal"
                placeholder="-84.3880"
                {...aria('lng')}
              />
              {errorFor('lng')}
            </div>
          </>
        ) : null}
      </div>

      <div className="form-actions">
        <button type="submit" className="btn">
          Look up
        </button>
        <p className="hint">
          {draft.mode === 'coords'
            ? 'Finds the ZIP code nearest to the point.'
            : draft.mode === 'search'
              ? 'Try a ZIP, “Atlanta, GA” or just “atl”.'
              : 'Results come live from the GeoLocation API.'}
        </p>
      </div>
    </form>
  )
}
