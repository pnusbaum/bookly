import { useState, type ReactNode } from 'react'
import { ApiError, booksApi } from './api'
import {
  toBookInput,
  toFieldErrors,
  toFormValues,
  type BookFormValues,
  type FieldErrors,
} from './bookFormValues'
import { statusLabels, type Book, type ReadingStatus } from './types'

interface Props {
  book?: Book
  locations: string[]
  onSaved: () => void
  onCancel: () => void
}

export function BookForm({ book, locations, onSaved, onCancel }: Props) {
  const [values, setValues] = useState(() => toFormValues(book))
  const [errors, setErrors] = useState<FieldErrors>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)

  function setField<K extends keyof BookFormValues>(field: K, value: BookFormValues[K]) {
    setValues((current) => ({ ...current, [field]: value }))
  }

  async function save() {
    setSaving(true)
    setErrors({})
    setFormError(null)
    try {
      const input = toBookInput(values)
      if (book) {
        await booksApi.update(book.id, input)
      } else {
        await booksApi.create(input)
      }
      onSaved()
    } catch (err) {
      if (err instanceof ApiError && err.status === 400 && err.problem?.errors) {
        setErrors(toFieldErrors(err.problem.errors))
      } else if (err instanceof ApiError && err.status === 409) {
        setErrors({ isbn13: err.problem?.detail ?? 'Ten ISBN jest już w katalogu.' })
      } else {
        setFormError('Nie udało się zapisać książki. Spróbuj ponownie.')
      }
    } finally {
      setSaving(false)
    }
  }

  return (
    <form
      className="book-form"
      onSubmit={(e) => {
        e.preventDefault()
        void save()
      }}
    >
      <h2>{book ? 'Edycja książki' : 'Nowa książka'}</h2>

      <div className="grid">
        <Field label="Tytuł *" error={errors.title}>
          <input value={values.title} onChange={(e) => setField('title', e.target.value)} required maxLength={500} autoFocus />
        </Field>
        <Field label="Podtytuł" error={errors.subtitle}>
          <input value={values.subtitle} onChange={(e) => setField('subtitle', e.target.value)} maxLength={500} />
        </Field>
        <Field label="Autorzy *" error={errors.authors}>
          <input value={values.authors} onChange={(e) => setField('authors', e.target.value)} required maxLength={500} />
        </Field>
        <Field label="ISBN" error={errors.isbn13}>
          <input value={values.isbn13} onChange={(e) => setField('isbn13', e.target.value)} inputMode="numeric" placeholder="978-83-…" />
        </Field>
        <Field label="Wydawnictwo" error={errors.publisher}>
          <input value={values.publisher} onChange={(e) => setField('publisher', e.target.value)} maxLength={200} />
        </Field>
        <Field label="Rok wydania" error={errors.publishedYear}>
          <input type="number" value={values.publishedYear} onChange={(e) => setField('publishedYear', e.target.value)} min={1} max={2100} />
        </Field>
        <Field label="Liczba stron" error={errors.pageCount}>
          <input type="number" value={values.pageCount} onChange={(e) => setField('pageCount', e.target.value)} min={1} max={20000} />
        </Field>
        <Field label="Język" error={errors.language}>
          <input value={values.language} onChange={(e) => setField('language', e.target.value)} maxLength={10} placeholder="pl" />
        </Field>
        <Field label="Status" error={errors.status}>
          <select value={values.status} onChange={(e) => setField('status', e.target.value as ReadingStatus)}>
            {Object.entries(statusLabels).map(([value, label]) => (
              <option key={value} value={value}>{label}</option>
            ))}
          </select>
        </Field>
        <Field label="Ocena" error={errors.rating}>
          <select value={values.rating} onChange={(e) => setField('rating', e.target.value)}>
            <option value="">–</option>
            {[1, 2, 3, 4, 5].map((n) => (
              <option key={n} value={n}>{'★'.repeat(n)}</option>
            ))}
          </select>
        </Field>
        <Field label="Lokalizacja" error={errors.location}>
          <input list="locations" value={values.location} onChange={(e) => setField('location', e.target.value)} maxLength={100} />
          <datalist id="locations">
            {locations.map((location) => (
              <option key={location} value={location} />
            ))}
          </datalist>
        </Field>
        <Field label="Wypożyczona komu" error={errors.borrower}>
          <input value={values.borrower} onChange={(e) => setField('borrower', e.target.value)} maxLength={200} />
        </Field>
        <Field label="Data wypożyczenia" error={errors.borrowedAt}>
          <input type="date" value={values.borrowedAt} onChange={(e) => setField('borrowedAt', e.target.value)} />
        </Field>
        <Field label="Okładka (URL)" error={errors.coverUrl}>
          <input type="url" value={values.coverUrl} onChange={(e) => setField('coverUrl', e.target.value)} maxLength={2000} />
        </Field>
      </div>

      <Field label="Notatki" error={errors.notes}>
        <textarea rows={3} value={values.notes} onChange={(e) => setField('notes', e.target.value)} maxLength={4000} />
      </Field>

      {formError && <p className="error">{formError}</p>}

      <div className="actions">
        <button type="submit" disabled={saving}>{saving ? 'Zapisywanie…' : 'Zapisz'}</button>
        <button type="button" onClick={onCancel} disabled={saving}>Anuluj</button>
      </div>
    </form>
  )
}

function Field({ label, error, children }: { label: string; error?: string; children: ReactNode }) {
  return (
    <label className="field">
      <span>{label}</span>
      {children}
      {error && <small className="error">{error}</small>}
    </label>
  )
}
