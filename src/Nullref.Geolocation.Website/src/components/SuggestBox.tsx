import { useId, useState } from 'react'
import type { KeyboardEvent } from 'react'
import { useSuggestions } from '../lib/queries'
import { useDebouncedValue } from '../lib/useDebouncedValue'

interface SuggestBoxProps {
  id: string
  label: string
  value: string
  onChange: (value: string) => void
  /** Called with the suggestion text when one is chosen (click, or Enter on a highlighted one). */
  onPick: (value: string) => void
  placeholder?: string
  invalid?: boolean
  describedBy?: string
  labelHidden?: boolean
}

const MAX_OPTIONS = 8

/** A text box with type-ahead from the API's /lookup endpoint ("City, ST ZIP" strings). */
export function SuggestBox({
  id,
  label,
  value,
  onChange,
  onPick,
  placeholder,
  invalid,
  describedBy,
  labelHidden,
}: SuggestBoxProps) {
  const listId = useId()
  const [open, setOpen] = useState(false)
  const [active, setActive] = useState(-1)
  const term = useDebouncedValue(value.trim(), 250)
  const suggestions = useSuggestions(term)
  // A failed or empty suggestion call just means no list: the text box still works on its own.
  const options = open ? Array.from(new Set(suggestions.data ?? [])).slice(0, MAX_OPTIONS) : []
  const expanded = options.length > 0

  const pick = (option: string) => {
    setOpen(false)
    setActive(-1)
    onPick(option)
  }

  const onKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
    if (event.key === 'ArrowDown') {
      event.preventDefault()
      setOpen(true)
      setActive((i) => Math.min(i + 1, options.length - 1))
    } else if (event.key === 'ArrowUp') {
      event.preventDefault()
      setActive((i) => Math.max(i - 1, -1))
    } else if (event.key === 'Enter' && expanded && active >= 0) {
      event.preventDefault()
      pick(options[active])
    } else if (event.key === 'Escape') {
      setOpen(false)
      setActive(-1)
    }
  }

  return (
    <div className="suggest">
      <label htmlFor={id} className={labelHidden ? 'sr-only' : undefined}>
        {label}
      </label>
      <input
        id={id}
        type="search"
        role="combobox"
        aria-expanded={expanded}
        aria-controls={listId}
        aria-autocomplete="list"
        aria-activedescendant={expanded && active >= 0 ? `${listId}-${active}` : undefined}
        aria-invalid={invalid || undefined}
        aria-describedby={describedBy}
        autoComplete="off"
        placeholder={placeholder}
        value={value}
        onChange={(e) => {
          onChange(e.target.value)
          setOpen(true)
          setActive(-1)
        }}
        onKeyDown={onKeyDown}
        onBlur={() => setOpen(false)}
      />
      <ul
        id={listId}
        role="listbox"
        aria-label={`${label} suggestions`}
        className="suggest-list"
        hidden={!expanded}
      >
        {options.map((option, index) => (
          <li
            key={option}
            id={`${listId}-${index}`}
            role="option"
            aria-selected={index === active}
            className="suggest-option"
            // mouse down, not click: it fires before the input's blur closes the list
            onMouseDown={(e) => {
              e.preventDefault()
              pick(option)
            }}
          >
            {option}
          </li>
        ))}
      </ul>
    </div>
  )
}
